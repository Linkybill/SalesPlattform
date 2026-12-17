using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;

namespace SalesPlattform.Backend.Services;

internal static class TaskRuleGraphEngine
{
    internal static TaskRuleRow Describe(TaskRuleGraph.Row row, int[]? groups = null) => new() {
        Id = row.Id, Name = row.Name, OwnerId = row.Source == "owner" ? row.Id : row.GuidValue("ownerId"),
        CustomerId = row.Source == "customer" ? row.Id : row.GuidValue("customerId"),
        Status = row.Values.GetValueOrDefault("status") as string ?? "",
        LastContactAt = row.Values.GetValueOrDefault("lastContact") as DateTimeOffset?,
        Phone = row.Values.GetValueOrDefault("phone") as string,
        PipelineId = row.GuidValue("pipelineId"), StageId = row.GuidValue("pipelineStageId"),
        EndAt = row.Values.GetValueOrDefault("endAt") as DateTimeOffset?, TargetType = row.Source,
        Industry = row.Values.GetValueOrDefault("industry") as string, MatchingGroups = groups ?? []
    };
    internal static string Key(Guid tenant, Guid filter, TaskRuleConfiguration config, TaskRuleGraph.Row row, TaskRuleGraph? graph = null, DateTimeOffset now = default) =>
        config.SchemaVersion == 1 ? TaskRuleEngine.GenerationKey(tenant, filter, config, Describe(row)) : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new {
            tenant, filter, config.Source, row.Id, values = config.DeduplicationFields.Order(StringComparer.Ordinal)
                .Select(field => new { field, value = field.Contains('.')
                    ? (object)(graph ?? throw new InvalidOperationException("Verknüpfte Fallfelder benötigen den Abfragegraphen.")).CaseValues(config, row, field, now)
                    : row.Values.GetValueOrDefault(field) }) }))));

    internal static TaskRuleGraph.Row[] Available(SalesRuleDefinition rule, TaskRuleConfiguration config,
        TaskRuleGraph.Row[] matches, SalesWorkItem[] existing, TaskRuleGraph? graph = null, DateTimeOffset now = default)
        => matches.Where(row => !existing.Any(w => w.Origin != "crm" && w.Relations.Any(r => r.RelationRole == "primary" && r.TargetType == config.Source && r.TargetId == row.Id)
            && w.SourceRuleCode == rule.Code && (!w.HasGenerationSnapshot || w.GenerationKey == Key(w.TenantId, rule.Id, config, row, graph, now)))).ToArray();

    internal static async Task<int> MaterializeAsync(SalesPlattformDbContext db, DateTimeOffset now, CancellationToken ct,
        IReadOnlySet<string>? applicableRules = null)
    {
        await using var transaction = db.Database.IsRelational() && db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(ct) : null;
        var rules = (await db.SalesRuleDefinitions.Where(r => r.AutomationMode == TaskRuleEngine.Mode || r.AutomationMode == "deleted-task-filter").ToArrayAsync(ct))
            .Where(r => TaskRuleEngine.Read(r).Source != "work-item").ToArray();
        if (rules.Length == 0) return 0;
        var graph = await TaskRuleGraph.LoadAsync(db, now, ct);
        var existing = (await db.SalesWorkItems.Include(w => w.Relations).ToArrayAsync(ct)).ToList();
        var ruleWorkIds = existing.Where(w => w.Origin == "rule").Select(w => w.Id).ToArray();
        var assignments = await db.SalesTaskAssignments.Where(a => ruleWorkIds.Contains(a.WorkItemId)).ToArrayAsync(ct);
        var run = new SalesRuleRun { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, TriggerType = "stored-task-filters",
            Status = "running", StartedAt = now, RuleSetVersion = rules.Max(r => r.Version) };
        db.SalesRuleRuns.Add(run);
        // Evaluate all filters before mutating any task. An invalid/incomplete evaluation cannot close tasks.
        var evaluated = new Dictionary<Guid, TaskRuleGraph.Row[]>();
        foreach (var rule in rules)
        {
            var config = TaskRuleEngine.Read(rule);
            TaskRuleGraph.Row[] matches = [];
            if (rule.IsEnabled && rule.AutomationMode == TaskRuleEngine.Mode)
            {
                if (config.SchemaVersion == 2) matches = graph.Match(config, now, ct);
                else
                {
                    var ids = await TaskRuleEngine.Query(db, config, now).Select(r => r.Id).ToHashSetAsync(ct);
                    matches = graph.Rows[config.Source].Where(r => ids.Contains(r.Id)).ToArray();
                }
            }
            evaluated[rule.Id] = matches;
        }
        // Previous CRM completion flags must not hide rule-owned tasks after adopting Sales ownership.
        foreach (var assignment in assignments) assignment.CrmCompletedAt = null;
        var count = 0;
        foreach (var rule in rules.OrderByDescending(r => TaskRuleEngine.Read(r).Priority).ThenBy(r => r.Id))
        {
            var config = TaskRuleEngine.Read(rule);
            var matches = evaluated[rule.Id];
            var liveIds = graph.Rows[config.Source].Select(r => r.Id).ToHashSet();
            run.EvaluatedCount += matches.Length;
            foreach (var item in existing.Where(w => w.Origin == "rule" && w.SourceRuleCode == rule.Code && w.Status is "open" or "scheduled" or "snoozed"))
            {
                var primary = item.Relations.FirstOrDefault(r => r.RelationRole == "primary");
                var stillExists = primary is not null && primary.TargetType == config.Source && liveIds.Contains(primary.TargetId);
                var current = primary is null || primary.TargetType != config.Source ? null : matches.FirstOrDefault(r => r.Id == primary.TargetId);
                var currentKey = current is null ? null : Key(db.CurrentTenantId, rule.Id, config, current, graph, now);
                if (current is not null && (!item.HasGenerationSnapshot || item.GenerationKey == currentKey)) {
                    ApplyEffects(item, config, current, graph, now);
                    continue;
                }
                var reason = rule.AutomationMode != TaskRuleEngine.Mode ? "Filter entfernt"
                    : !rule.IsEnabled ? "Filter deaktiviert"
                    : !stillExists ? "Zieldatensatz fehlt oder ist nicht mehr aktiv"
                    : currentKey is not null ? "Schlüsselfelder des Aufgabenfalls haben sich geändert"
                    : "Filterbedingungen sind nicht mehr erfüllt";
                var row = primary is null ? null : graph.Rows[config.Source].FirstOrDefault(r => r.Id == primary.TargetId);
                var evidence = config.SchemaVersion == 2 && row is not null
                    ? graph.Explain(config, row, now) : null;
                if (config.SchemaVersion == 1 && row is not null)
                {
                    var groups = new List<string>();
                    for (var i = 0; i < config.Groups.Length; i++)
                    {
                        var group = config.Groups[i];
                        var matched = await TaskRuleEngine.Query(db, config with { Groups = [group] }, now).AnyAsync(r => r.Id == row.Id, ct);
                        groups.Add($"Bedingungsgruppe {i + 1} einschließlich Kundenbedingung: {(matched ? "erfüllt" : "nicht erfüllt")}: "
                            + string.Join(" UND ", group.Select(c => $"{c.Entity}.{c.Field} {c.Operator} {c.Value}")));
                    }
                    evidence = string.Join("; ", groups);
                }
                var note = $"Automatisch geschlossen: {reason}. Filter „{rule.Name}“, Version {rule.Version}. Aufgabenfall: {item.GenerationKey}."
                    + (evidence is null ? "" : " " + evidence);
                item.Status = "resolved"; item.ClosureReason = "task-rule-case-ended";
                item.CompletedAt = now; item.CompletedBy = "system:task-rules"; item.UpdatedAt = now;
                item.Reason = (item.Reason ?? "") + "\n\n" + note;
                db.SalesWorkItemEvents.Add(new SalesWorkItemEvent { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
                    WorkItemId = item.Id, EventType = "resolved", OccurredAt = now, ActorSubject = "system:task-rules",
                    DetailsJson = JsonSerializer.Serialize(new { reason, note, rule.Id, rule.Code, rule.Version,
                        item.SourceRuleVersion, item.GenerationKey, currentKey, Configuration = config,
                        CurrentValues = row?.Values, evidence }) });
            }
        }
        // Close all ended cases before creating successors, regardless of rule priority/order.
        await db.SaveChangesAsync(ct);
        foreach (var rule in rules.OrderByDescending(r => TaskRuleEngine.Read(r).Priority).ThenBy(r => r.Id))
        {
            var config = TaskRuleEngine.Read(rule);
            var matches = evaluated[rule.Id];
            if (!rule.IsEnabled || rule.AutomationMode != TaskRuleEngine.Mode || applicableRules is not null && !applicableRules.Contains(rule.Code)) continue;
            var availableMatches = matches;
            if (config.SchemaVersion == 1) {
                var nativeAvailable = await TaskRuleEngine.Available(db, rule, config, now).Select(r => r.Id).ToHashSetAsync(ct);
                availableMatches = availableMatches.Where(r => nativeAvailable.Contains(r.Id)).ToArray();
            }
            foreach (var row in Available(rule, config, availableMatches, existing.ToArray(), graph, now).OrderBy(r => r.Id).Take(500))
            {
                var key = Key(db.CurrentTenantId, rule.Id, config, row, graph, now);
                var id = new Guid(Convert.FromHexString(key)[..16]);
                // Identity remains stable even if an old task was resolved after a rule edit.
                if (existing.Any(w => w.Id == id)) continue;
                var item = new SalesWorkItem { Id = id, TenantId = db.CurrentTenantId,
                    Origin = "rule", SourceRuleDefinitionId = rule.Id, SourceRuleVersion = rule.Version,
                    WorkItemType = TaskRuleEngine.WorkTypePrefix + rule.Code, SourceRuleCode = rule.Code, SourceRuleRunId = run.Id,
                    GenerationKey = key, HasGenerationSnapshot = true, WorkItemChainId = id,
                    GenerationLastContactAt = row.Values.GetValueOrDefault("lastContact") as DateTimeOffset?,
                    GenerationContractEndAt = row.Values.GetValueOrDefault("endAt") as DateTimeOffset?,
                    GenerationStatus = row.Values.GetValueOrDefault("status") as string,
                    GenerationPipelineId = row.GuidValue("pipelineId"), GenerationStageId = row.GuidValue("pipelineStageId"),
                    Status = "open", Title = ($"{rule.Name} · {row.Name}") is var title && title.Length > 500 ? title[..500] : title,
                    Reason = $"Aufgabenfilter „{rule.Name}“ (Version {rule.Version}). {rule.Description}",
                    DueAt = config.DueField is not null && row.Values.GetValueOrDefault(config.DueField) is DateTimeOffset due
                        ? due.AddDays(config.DueOffsetDays) : now,
                    PriorityScore = config.Priority, RequiresApproval = config.RequiresApproval, CreatedAt = now, UpdatedAt = now,
                    Relations = [new SalesWorkItemRelation { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
                        WorkItemId = id, TargetType = config.Source, TargetId = row.Id, RelationRole = "primary" }] };
                ApplyEffects(item, config, row, graph, now);
                item.Events.Add(new SalesWorkItemEvent { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, WorkItemId = id,
                    EventType = "custom-rule-created", OccurredAt = now,
                    DetailsJson = JsonSerializer.Serialize(new { rule.Id, rule.Version, Configuration = config, row.Source, TargetId = row.Id }) });
                db.SalesWorkItems.Add(item); existing.Add(item); count++;
            }
            await db.SaveChangesAsync(ct);
        }
        run.CreatedCount = count; run.Status = "completed"; run.FinishedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return count;
    }

    internal static bool IsEscalated(TaskRuleConfiguration config, TaskRuleGraph.Row row, DateTimeOffset now)
        => config.Escalation is { } escalation && escalation.Conditions.All(c => TaskRuleGraph.Compare(row.Values.GetValueOrDefault(c.Field), c, now));

    private static void ApplyEffects(SalesWorkItem item, TaskRuleConfiguration config, TaskRuleGraph.Row row, TaskRuleGraph graph, DateTimeOffset now)
    {
        var escalation = IsEscalated(config, row, now) ? config.Escalation : null;
        item.PriorityScore = escalation?.Priority ?? config.Priority;
        item.RequiresApproval = escalation?.RequiresApproval ?? config.RequiresApproval;
        // Acquisition ownership is determined later by task distribution, never by the CRM target.
        if (!TaskRuleEngine.UsesAcquisitionPool(config))
            item.OwnerId = graph.WorkItemOwnerId(row);
        item.UpdatedAt = now;
    }
}

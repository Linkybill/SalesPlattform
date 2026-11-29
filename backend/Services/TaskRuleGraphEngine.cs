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
    internal static string Key(Guid tenant, Guid filter, TaskRuleConfiguration config, TaskRuleGraph.Row row) =>
        config.SchemaVersion == 1 ? TaskRuleEngine.GenerationKey(tenant, filter, config, Describe(row)) : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new {
            tenant, filter, config.Source, row.Id, values = config.DeduplicationFields.Order(StringComparer.Ordinal)
                .Select(field => new { field, value = row.Values.GetValueOrDefault(field) }) }))));

    internal static TaskRuleGraph.Row[] Available(SalesRuleDefinition rule, TaskRuleConfiguration config,
        TaskRuleGraph.Row[] matches, SalesWorkItem[] existing)
        => matches.Where(row => !existing.Any(w => w.Origin != "crm" && w.Relations.Any(r => r.RelationRole == "primary" && r.TargetType == config.Source && r.TargetId == row.Id)
            && (w.Status is "open" or "scheduled" or "snoozed"
                || w.SourceRuleCode == rule.Code && (!w.HasGenerationSnapshot || w.GenerationKey == Key(w.TenantId, rule.Id, config, row))))).ToArray();

    internal static async Task<int> MaterializeAsync(SalesPlattformDbContext db, DateTimeOffset now, CancellationToken ct,
        IReadOnlySet<string>? applicableRules = null)
    {
        var rules = (await db.SalesRuleDefinitions.Where(r => r.AutomationMode == TaskRuleEngine.Mode).ToArrayAsync(ct))
            .Where(r => TaskRuleEngine.Read(r).Source != "work-item").ToArray();
        if (rules.Length == 0) return 0;
        var graph = await TaskRuleGraph.LoadAsync(db, now, ct);
        var existing = (await db.SalesWorkItems.Include(w => w.Relations).ToArrayAsync(ct)).ToList();
        var assigned = await db.SalesTaskAssignments.Select(a => a.WorkItemId).ToHashSetAsync(ct);
        var run = new SalesRuleRun { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, TriggerType = "stored-task-filters",
            Status = "running", StartedAt = now, RuleSetVersion = rules.Max(r => r.Version) };
        db.SalesRuleRuns.Add(run);
        var count = 0;
        var claimedTargets = new HashSet<(string Source, Guid Id)>();
        foreach (var rule in rules.OrderByDescending(r => TaskRuleEngine.Read(r).Priority).ThenBy(r => r.Id))
        {
            var config = TaskRuleEngine.Read(rule);
            TaskRuleGraph.Row[] matches = [];
            if (rule.IsEnabled) {
                if (config.SchemaVersion == 2) matches = graph.Match(config, now, ct);
                else {
                    var nativeIds = await TaskRuleEngine.Query(db, config, now).Select(r => r.Id).ToHashSetAsync(ct);
                    matches = graph.Rows[config.Source].Where(r => nativeIds.Contains(r.Id)).ToArray();
                }
            }
            var ids = matches.Select(r => r.Id).ToHashSet();
            var liveIds = graph.Rows[config.Source].Select(r => r.Id).ToHashSet();
            run.EvaluatedCount += matches.Length;
            foreach (var item in existing.Where(w => w.SourceRuleCode == rule.Code && w.Status is "open" or "scheduled" or "snoozed"))
            {
                var primary = item.Relations.FirstOrDefault(r => r.RelationRole == "primary");
                var stillExists = primary is not null && liveIds.Contains(primary.TargetId);
                if (rule.IsEnabled && primary is not null && matches.FirstOrDefault(r => r.Id == primary.TargetId) is { } current) {
                    if (item.PreviousWorkItemId is null) ApplyEffects(item, config, current, now);
                    continue;
                }
                if (assigned.Contains(item.Id) && stillExists) continue;
                item.Status = "resolved"; item.ClosureReason = stillExists ? "custom-rule-no-longer-matches" : "custom-rule-target-unavailable"; item.UpdatedAt = now;
                db.SalesWorkItemEvents.Add(new SalesWorkItemEvent { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
                    WorkItemId = item.Id, EventType = "resolved", OccurredAt = now, DetailsJson = JsonSerializer.Serialize(new { item.ClosureReason }) });
            }
            if (!rule.IsEnabled || applicableRules is not null && !applicableRules.Contains(rule.Code)) continue;
            var availableMatches = matches.Where(r => !claimedTargets.Contains((config.Source, r.Id))).ToArray();
            foreach (var match in matches) claimedTargets.Add((config.Source, match.Id));
            if (config.SchemaVersion == 1) {
                var nativeAvailable = await TaskRuleEngine.Available(db, rule, config, now).Select(r => r.Id).ToHashSetAsync(ct);
                availableMatches = availableMatches.Where(r => nativeAvailable.Contains(r.Id)).ToArray();
            }
            foreach (var row in Available(rule, config, availableMatches, existing.ToArray()).OrderBy(r => r.Id).Take(500))
            {
                var key = Key(db.CurrentTenantId, rule.Id, config, row);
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
                    OwnerId = row.Source == "owner" ? row.Id : row.GuidValue("ownerId"),
                    DueAt = config.DueField is not null && row.Values.GetValueOrDefault(config.DueField) is DateTimeOffset due
                        ? due.AddDays(config.DueOffsetDays) : now,
                    PriorityScore = config.Priority, RequiresApproval = config.RequiresApproval, CreatedAt = now, UpdatedAt = now,
                    Relations = [new SalesWorkItemRelation { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
                        WorkItemId = id, TargetType = config.Source, TargetId = row.Id, RelationRole = "primary" }] };
                ApplyEffects(item, config, row, now);
                item.Events.Add(new SalesWorkItemEvent { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, WorkItemId = id,
                    EventType = "custom-rule-created", OccurredAt = now,
                    DetailsJson = JsonSerializer.Serialize(new { rule.Id, rule.Version, Configuration = config, row.Source, TargetId = row.Id }) });
                db.SalesWorkItems.Add(item); existing.Add(item); count++;
            }
            await db.SaveChangesAsync(ct);
        }
        run.CreatedCount = count; run.Status = "completed"; run.FinishedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return count;
    }

    internal static bool IsEscalated(TaskRuleConfiguration config, TaskRuleGraph.Row row, DateTimeOffset now)
        => config.Escalation is { } escalation && escalation.Conditions.All(c => TaskRuleGraph.Compare(row.Values.GetValueOrDefault(c.Field), c, now));

    private static void ApplyEffects(SalesWorkItem item, TaskRuleConfiguration config, TaskRuleGraph.Row row, DateTimeOffset now)
    {
        var escalation = IsEscalated(config, row, now) ? config.Escalation : null;
        item.PriorityScore = escalation?.Priority ?? config.Priority;
        item.RequiresApproval = escalation?.RequiresApproval ?? config.RequiresApproval;
        item.OwnerId = row.Source == "owner" ? row.Id : row.GuidValue("ownerId");
        item.UpdatedAt = now;
    }
}

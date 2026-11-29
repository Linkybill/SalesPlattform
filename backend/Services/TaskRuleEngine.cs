using System.Linq.Expressions;
using System.ComponentModel;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;

namespace SalesPlattform.Backend.Services;

public sealed record TaskRuleCondition(
    [property: Description("Exakter Feldkey aus sales_rule_options, z. B. lastContact. Keine CRM-Feldnamen erfinden; nicht beim Benutzer abfragen.")] string Field,
    [property: Description("Zum Feld passender Operator aus sales_rule_options; aus der fachlichen Bedingung ableiten.")] string Operator,
    [property: Description("Bedingungswert; Kontaktalter als Tage, Pipeline/Stufen-IDs aus dem Werkzeugkatalog.")] string Value,
    [property: Description("Filterquelle: target (ausgewählter CRM-Datensatz), customer (zugehöriger Kunde), deal oder lead (verknüpft über denselben Kunden). Bedingungen derselben Quelle in einer UND-Gruppe treffen denselben Datensatz.")] string Entity = "target");
[method: JsonConstructor]
public sealed record TaskRuleConfiguration(
    [property: Description("Aufgabenquelle aus sales_rule_options.sourceCatalog. Schema 2 kombiniert beliebige registrierte Quellen über bindings; schemaVersion=2 setzen.")] string Source,
    [property: Description("Kundenbedingung: customer = Bestandskunden mit gewonnenem Deal; acquisition = Nichtbestandskunden ohne gewonnenen Deal. Nur diese zwei Werte, keine zusätzliche Kategorie.")] string Scope,
    [property: Description("Technische Priorität als Ganzzahl von 0 bis 100, nicht 1 bis 5.")] int Priority,
    [property: Description("Fachliche Bedingungen selbst in ODER-Gruppen aus UND-Bedingungen übersetzen; Benutzer nicht nach groups oder JSON fragen.")] TaskRuleCondition[][] Groups)
{
    [Description("2 für neue Filter mit allen fachlichen Quellen und expliziten bindings; 1 ist das historische Format.")]
    public int SchemaVersion { get; init; } = 1;
    public TaskRuleBinding[] Bindings { get; init; } = [];
    public string? DueField { get; init; }
    public int DueOffsetDays { get; init; }
    public bool RequiresApproval { get; init; }
    public string NotificationAudience { get; init; } = "none";
    public TaskRuleEscalation? Escalation { get; init; }
    [Description("Zusätzliche Felder für eine einmalige Aufgabe je Wertekombination: lastContact, status, bei deal auch pipeline/stage, bei contract auch contractEnd. Tenant, Filter, Quelle und Datensatz-ID sind immer enthalten. Leer = einmal je Datensatz. Kein Zeitplan; Werte werden bei Erzeugung eingefroren.")]
    public string[] DeduplicationFields { get; init; } = [];
    [JsonIgnore] public string Category { get; init; } = "";
    [JsonIgnore] public string TaskTitle { get; init; } = "";
    public TaskRuleConfiguration(string source, string category, string taskTitle, int priority, TaskRuleCondition[][] groups)
        : this(source, category == "renewal-conversation" ? "customer" : "acquisition", priority, groups)
    { Category = category; TaskTitle = taskTitle; }
}
public sealed record TaskRuleInput([property: JsonPropertyName("displayName")] string Name, int Version, TaskRuleConfiguration Configuration, string? Description = null);
public sealed record TaskRuleDto(Guid Id, [property: JsonPropertyName("displayName")] string Name, int Version, bool Enabled, TaskRuleConfiguration Configuration,
    DateTimeOffset UpdatedAt, string? UpdatedBy, string? Description, string Code);
public sealed class TaskRuleConflictException(string message) : Exception(message);

public sealed class TaskRuleRow
{
    public Guid Id { get; init; }
    public string Name { get; init; } = "";
    public Guid? OwnerId { get; init; }
    public Guid? CustomerId { get; init; }
    public bool IsCustomer { get; init; }
    public Guid? PipelineId { get; init; }
    public Guid? StageId { get; init; }
    public string? Pipeline { get; init; }
    public string? Stage { get; init; }
    public string? Industry { get; init; }
    public string Status { get; init; } = "";
    public DateTimeOffset? LastContactAt { get; init; }
    public DateTimeOffset? EndAt { get; init; }
    public string? Phone { get; init; }
    public string TargetType { get; init; } = "";
    public string WorkType { get; init; } = "";
    public string SourceRule { get; init; } = "";
    public bool OtherStep { get; init; }
    public bool PreviousStep { get; init; }
    public bool RequiresApproval { get; init; }
    public int[] MatchingGroups { get; set; } = [];
    public bool? CanCreate { get; set; }
    public string? CreationStatus { get; set; }
    public string? ExternalUrl { get; set; }
}

public static partial class TaskRuleEngine
{
    public const string Mode = "task-rule-v1";
    public const string WorkTypePrefix = "custom-task:";
    private static readonly string[] ExcludedStatuses = ["closed", "won", "lost", "converted", "completed", "cancelled",
        "closed won", "closed lost", "canceled", "expired", "terminated", "rejected", "done", "archived",
        "blocked", "disqualified", "not interested", "unqualified", "junk lead", "do not contact",
        "gesperrt", "disqualifiziert", "nicht qualifiziert", "kein interesse", "nicht interessiert",
        "nicht erreichbar", "nicht kontaktieren"];

    public static TaskRuleDto Describe(SalesRuleDefinition rule) => new(rule.Id, rule.Name, rule.Version,
        rule.IsEnabled, Read(rule), rule.UpdatedAt, rule.UpdatedBy, rule.Description, rule.Code);
    internal static bool RoutesDirectlyToOwner(string source) => source is not
        ("customer" or "lead" or "deal" or "contract" or "offer" or "order" or "invoice" or "service-case" or "work-item");
    public static TaskRuleConfiguration Read(SalesRuleDefinition rule)
    {
        using var json = JsonDocument.Parse(rule.ParametersJson!);
        JsonElement Field(string key) => json.RootElement.EnumerateObject().FirstOrDefault(p => p.Name.Equals(key, StringComparison.OrdinalIgnoreCase)).Value;
        string? Text(string key) => Field(key).ValueKind == JsonValueKind.String ? Field(key).GetString() : null;
        if (Field("schemaVersion") is { ValueKind: JsonValueKind.Number } schema && schema.GetInt32() == 2)
        {
            var config = json.RootElement.Deserialize<TaskRuleConfiguration>(new JsonSerializerOptions(JsonSerializerDefaults.Web) { PropertyNameCaseInsensitive = true })!;
            return config.Scope == "internal" ? config with { Scope = "acquisition" } : config;
        }
        var legacy = Text("category") ?? TaskRuleDefaults.Definitions.FirstOrDefault(d => d.Code == rule.Code)?.Configuration.Category ?? "";
        return new TaskRuleConfiguration(Text("source")!, Text("scope") ?? (legacy == "renewal-conversation" ? "customer" : "acquisition"),
            Field("priority").GetInt32(), Field("groups").Deserialize<TaskRuleCondition[][]>(new JsonSerializerOptions(JsonSerializerDefaults.Web))!)
            { Category = legacy, DeduplicationFields = Field("deduplicationFields").ValueKind == JsonValueKind.Undefined
                ? rule.Code == "DEFAULT-RENEWAL" && Text("source") == "contract" ? ["contractEnd"] : []
                : Field("deduplicationFields").Deserialize<string[]>()! };
    }

    public static void Validate(TaskRuleConfiguration config)
    {
        if (config is null) throw new ArgumentException("Die Regeldefinition fehlt.");
        if (config.SchemaVersion == 2) { TaskRuleGraphValidation.Validate(config); return; }
        if (config.SchemaVersion != 1) throw new ArgumentException("Unbekannte Filterversion.");
        if (config.Source is not ("customer" or "deal" or "lead" or "contract" or "work-item"))
            throw new ArgumentException("source muss customer, deal, lead oder contract sein.");
        if (config.Scope is not ("customer" or "acquisition"))
            throw new ArgumentException("scope muss customer (Bestand) oder acquisition (Rest) sein.");
        if (config.Priority is < 0 or > 100)
            throw new ArgumentException("priority muss eine ganze Zahl zwischen 0 und 100 sein.");
        if (config.DeduplicationFields is null || config.DeduplicationFields.Length > 5
            || config.DeduplicationFields.Distinct().Count() != config.DeduplicationFields.Length
            || config.DeduplicationFields.Any(field => field switch {
                "status" or "lastContact" => config.Source == "work-item",
                "pipeline" or "stage" => config.Source != "deal",
                "contractEnd" => config.Source != "contract",
                _ => true }))
            throw new ArgumentException("Ungültige deduplicationFields: lastContact/status, bei Deals pipeline/stage und bei Verträgen contractEnd. Jedes Feld höchstens einmal; leere Liste bedeutet einmal je Datensatz.");
        if (config.Groups is null || config.Groups.Length is < 1 or > 8
            || config.Groups.Any(g => g is null || g.Length is < 1 or > 10)
            || config.Groups.Sum(g => g.Length) > 40)
            throw new ArgumentException("groups benötigt 1 bis 8 ODER-Gruppen mit jeweils 1 bis 10 UND-Bedingungen, maximal 40 insgesamt.");
        foreach (var c in config.Groups.SelectMany(g => g))
        {
            if (c is null || c.Value is null || c.Value.Length > 200)
                throw new ArgumentException("Ungültige Bedingung.");
            if (c.Entity is not ("target" or "customer" or "deal" or "lead")) throw new ArgumentException("entity muss target, customer, deal oder lead sein.");
            var filterSource = c.Entity == "target" ? config.Source : c.Entity;
            var valid = c.Field switch
            {
                "pipeline" or "stage" => filterSource == "deal" && c.Operator is "eq" or "neq"
                    && Guid.TryParse(c.Value, out var id) && id != Guid.Empty,
                "industry" or "status" => c.Operator is "eq" or "neq" && !string.IsNullOrWhiteSpace(c.Value),
                "lastContact" => c.Operator is "missing" or "present"
                    || c.Operator == "olderThan" && int.TryParse(c.Value, out var days) && days is >= 1 and <= 36500,
                "phone" => filterSource is "lead" or "work-item" && c.Operator is "present" or "missing",
                "contractEnd" => filterSource == "contract" && c.Operator == "withinDays"
                    && int.TryParse(c.Value, out var horizon) && horizon is >= 1 and <= 36500,
                "workType" or "sourceRule" or "targetType" => filterSource == "work-item" && c.Operator is "eq" or "neq" && !string.IsNullOrWhiteSpace(c.Value),
                "otherStep" or "previousStep" or "requiresApproval" => filterSource == "work-item" && c.Operator == "eq" && c.Value is "true" or "false",
                _ => false
            };
            if (!valid) throw new ArgumentException($"Ungültiger Filter: {c.Field} / {c.Operator}. Feldkey, Quelle und Operator mit sales_rule_options abgleichen. Kontaktalter heißt lastContact (olderThan/present/missing), Pipeline pipeline und Stufe stage (eq/neq, nur deal); keine CRM-Feldnamen verwenden.");
        }
    }

    public static async Task ValidateReferencesAsync(SalesPlattformDbContext db, TaskRuleConfiguration config, CancellationToken ct)
    {
        Validate(config);
        if (config.SchemaVersion == 2) return;
        if (config.Source == "work-item") throw new ArgumentException("Aufgabenfilter müssen CRM-Daten auswählen und neue Aufgaben erzeugen. Alte Arbeitsvorgangsfilter können nicht mehr gespeichert oder aktiviert werden. Bitte Kunde, Lead, Deal oder Vertrag und passende CRM-Bedingungen wählen.");
        foreach (var c in config.Groups.SelectMany(g => g).Where(c => c.Field is "pipeline" or "stage"))
        {
            var id = Guid.Parse(c.Value);
            var exists = c.Field == "pipeline"
                ? await db.SalesPipelines.AnyAsync(p => p.Id == id && p.IsActive, ct)
                : await db.SalesPipelineStages.AnyAsync(s => s.Id == id && s.IsActive && s.Pipeline!.IsActive, ct);
            if (!exists) throw new ArgumentException("Eine ausgewählte Pipeline oder Stufe ist im Mandanten nicht mehr verfügbar.");
        }
    }

    public static IQueryable<TaskRuleRow> Query(SalesPlattformDbContext db, TaskRuleConfiguration config, DateTimeOffset now)
    {
        Validate(config);
        if (config.Source == "work-item") throw new ArgumentException("Arbeitsvorgänge werden durch die Aufgabenplanung ausgewertet.");
        return ApplyFilters(db, SourceQuery(db, config.Source), config, now);
    }

    private static IQueryable<TaskRuleRow> SourceQuery(SalesPlattformDbContext db, string source)
    {
        IQueryable<TaskRuleRow> rows;
        if (source == "customer")
            rows = db.SalesCustomers.AsNoTracking().Where(c => c.IsActive && c.SourceDeletedAt == null)
                .Select(c => new TaskRuleRow { Id = c.Id, CustomerId = c.Id, Name = c.Name, OwnerId = c.OwnerId,
                    Industry = c.Industry, Status = c.Status, LastContactAt = c.LastContactAt });
        else if (source == "deal")
            rows = db.SalesDeals.AsNoTracking().Where(d => d.IsActive && d.SourceDeletedAt == null
                && !ExcludedStatuses.Contains(d.Status.Trim().ToLower().Replace("_", " "))
                && (d.PipelineId == null || d.Pipeline != null && d.Pipeline.IsActive)
                && (d.PipelineStageId == null || d.PipelineStage != null && d.PipelineStage.IsActive && !d.PipelineStage.IsTerminal)
                && (d.CustomerId == null || d.Customer != null && d.Customer.IsActive && d.Customer.SourceDeletedAt == null))
                .Select(d => new TaskRuleRow { Id = d.Id, CustomerId = d.CustomerId, Name = d.Name, OwnerId = d.OwnerId,
                    PipelineId = d.PipelineId, StageId = d.PipelineStageId, Pipeline = d.Pipeline == null ? null : d.Pipeline.Name,
                    Stage = d.PipelineStage == null ? null : d.PipelineStage.Name, Industry = d.Customer == null ? null : d.Customer.Industry, Status = d.Status,
                    LastContactAt = d.Customer == null ? null : d.Customer.LastContactAt });
        else if (source == "contract")
            rows = db.SalesContracts.AsNoTracking().Where(c => c.IsActive && c.SourceDeletedAt == null
                && !ExcludedStatuses.Contains(c.Status.Trim().ToLower().Replace("_", " "))
                && c.Customer != null && c.Customer.IsActive && c.Customer.SourceDeletedAt == null)
                .Select(c => new TaskRuleRow { Id = c.Id, CustomerId = c.CustomerId,
                    Name = c.ContractNumber ?? c.Customer!.Name, OwnerId = c.Customer!.OwnerId,
                    Status = c.Status, Industry = c.Customer.Industry, LastContactAt = c.Customer.LastContactAt, EndAt = c.EndAt });
        else
            rows = db.SalesLeads.AsNoTracking().Where(l => l.IsActive && l.SourceDeletedAt == null
                && !ExcludedStatuses.Contains(l.Status.Trim().ToLower().Replace("_", " "))
                && (l.CustomerId == null || l.Customer != null && l.Customer.IsActive && l.Customer.SourceDeletedAt == null))
                .Select(l => new TaskRuleRow { Id = l.Id, CustomerId = l.CustomerId, Name = l.Name, OwnerId = l.OwnerId,
                    Industry = l.Industry != null && l.Industry.Trim() != "" ? l.Industry : l.Customer == null ? null : l.Customer.Industry,
                    Status = l.Status, LastContactAt = l.LastContactAt, Phone = l.Phone });
        return rows;
    }

    public static Expression<Func<TaskRuleRow, bool>> Predicate(TaskRuleConfiguration config, DateTimeOffset now)
    {
        Validate(config);
        var row = Expression.Parameter(typeof(TaskRuleRow), "row");
        Expression all = Expression.Constant(false);
        foreach (var group in config.Groups)
        {
            Expression combined = Expression.Constant(true);
            foreach (var condition in group)
            {
                var predicate = Condition(condition, now);
                var body = new ReplaceParameter(predicate.Parameters[0], row).Visit(predicate.Body)!;
                combined = Expression.AndAlso(combined, body);
            }
            all = Expression.OrElse(all, combined);
        }
        return Expression.Lambda<Func<TaskRuleRow, bool>>(all, row);
    }

    private static Expression<Func<TaskRuleRow, bool>> Condition(TaskRuleCondition c, DateTimeOffset now)
    {
        var value = c.Value.Trim().ToLowerInvariant();
        var equal = c.Operator == "eq";
        if (c.Field == "contractEnd")
        {
            var until = now.AddDays(int.Parse(c.Value));
            return r => r.EndAt != null && r.EndAt >= now && r.EndAt <= until;
        }
        if (c.Field == "workType") return r => equal ? r.WorkType.ToLower() == value : r.WorkType.ToLower() != value;
        if (c.Field == "sourceRule") return r => equal ? r.SourceRule.ToLower() == value : r.SourceRule.ToLower() != value;
        if (c.Field == "targetType") return r => equal ? r.TargetType.ToLower() == value : r.TargetType.ToLower() != value;
        if (c.Field == "otherStep") return r => r.OtherStep == (value == "true");
        if (c.Field == "previousStep") return r => r.PreviousStep == (value == "true");
        if (c.Field == "requiresApproval") return r => r.RequiresApproval == (value == "true");
        if (c.Field is "pipeline" or "stage")
        {
            var id = Guid.Parse(c.Value);
            return c.Field == "pipeline"
                ? r => r.PipelineId != null && (equal ? r.PipelineId == id : r.PipelineId != id)
                : r => r.StageId != null && (equal ? r.StageId == id : r.StageId != id);
        }
        if (c.Field == "industry") return r => r.Industry != null && (equal ? r.Industry.Trim().ToLower() == value : r.Industry.Trim().ToLower() != value);
        if (c.Field == "status") return r => equal ? r.Status.Trim().ToLower() == value : r.Status.Trim().ToLower() != value;
        if (c.Field == "phone") return c.Operator == "present" ? r => r.Phone != null && r.Phone.Trim() != "" : r => r.Phone == null || r.Phone.Trim() == "";
        if (c.Operator == "missing") return r => r.LastContactAt == null;
        if (c.Operator == "present") return r => r.LastContactAt != null;
        var threshold = now.AddDays(-int.Parse(c.Value));
        return r => r.LastContactAt != null && r.LastContactAt <= threshold;
    }

    private sealed class ReplaceParameter(ParameterExpression source, ParameterExpression target) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) => node == source ? target : base.VisitParameter(node);
    }

    public static IQueryable<TaskRuleRow> Available(SalesPlattformDbContext db, SalesRuleDefinition rule, TaskRuleConfiguration config, DateTimeOffset now)
    {
        var end = config.DeduplicationFields.Contains("contractEnd");
        var contact = config.DeduplicationFields.Contains("lastContact");
        var status = config.DeduplicationFields.Contains("status");
        var pipeline = config.DeduplicationFields.Contains("pipeline");
        var stage = config.DeduplicationFields.Contains("stage");
        return Query(db, config, now).Where(row => !db.SalesWorkItems.Any(w => w.SourceRuleCode == rule.Code
            && w.Relations.Any(r => r.RelationRole == "primary" && r.TargetType == config.Source && r.TargetId == row.Id)
            && (!w.HasGenerationSnapshot || (!end || w.GenerationContractEndAt == row.EndAt)
                && (!contact || w.GenerationLastContactAt == row.LastContactAt)
                && (!status || w.GenerationStatus == row.Status)
                && (!pipeline || w.GenerationPipelineId == row.PipelineId)
                && (!stage || w.GenerationStageId == row.StageId)))
            && !db.SalesWorkItems.Any(w => (w.Status == "open" || w.Status == "scheduled" || w.Status == "snoozed")
                && w.WorkItemType.StartsWith(WorkTypePrefix)
                && w.Relations.Any(r => r.RelationRole == "primary" && r.TargetType == config.Source && r.TargetId == row.Id))
            && !db.SalesTaskAssignments.Any(a => a.RuleScope != "crm" && a.TargetType == config.Source && a.TargetId == row.Id
                && db.SalesWorkItems.Any(w => w.Id == a.WorkItemId && (w.Status == "open" || w.Status == "scheduled" || w.Status == "snoozed"))));
    }

    internal static string GenerationKey(Guid tenant, Guid filter, TaskRuleConfiguration config, TaskRuleRow row)
    {
        var values = config.DeduplicationFields.Order(StringComparer.Ordinal).Select(field => new {
            field, value = field switch {
                "contractEnd" => row.EndAt?.ToUniversalTime().ToString("O"),
                "lastContact" => row.LastContactAt?.ToUniversalTime().ToString("O"),
                "status" => row.Status, "pipeline" => row.PipelineId?.ToString("D"),
                "stage" => row.StageId?.ToString("D"), _ => throw new ArgumentException("Unbekanntes Schlüsselfeld.") }
        });
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { tenant, filter, config.Source, row.Id, values }))));
    }

    public static string DescribeCase(TaskRuleConfiguration config) => "Datensatz-ID" + string.Concat(config.DeduplicationFields.Select(field => " + " + (field switch {
        "contractEnd" => "Vertragsende", "lastContact" => "Letzter Kontakt", "status" => "Status",
        "pipeline" => "Pipeline", "stage" => "Pipeline-Stufe", _ => field })));

    // Called under the existing tenant planning lock. Never performs CRM writes.
    public static async Task<int> MaterializeAsync(SalesPlattformDbContext db, DateTimeOffset now, CancellationToken ct, IReadOnlySet<string>? applicableRules = null)
    {
        var storedRules = await db.SalesRuleDefinitions.Where(r => r.AutomationMode == Mode).ToArrayAsync(ct);
        if (storedRules.Any(r => Read(r).SchemaVersion == 2))
            return await TaskRuleGraphEngine.MaterializeAsync(db, now, ct, applicableRules);
        var rules = storedRules;
        if (rules.Length == 0) return 0;
        var legacyCodes = rules.Select(r => r.Code).ToArray();
        var existing = await db.SalesWorkItems.Include(w => w.Relations)
            .Where(w => w.WorkItemType.StartsWith(WorkTypePrefix) && legacyCodes.Contains(w.SourceRuleCode!)
                && (w.Status == "open" || w.Status == "scheduled" || w.Status == "snoozed")).ToArrayAsync(ct);
        var assigned = await db.SalesTaskAssignments.Select(a => a.WorkItemId).ToHashSetAsync(ct);
        foreach (var source in new[] { "lead", "deal", "customer", "contract" })
        {
            var targetIds = existing.SelectMany(w => w.Relations).Where(r => r.RelationRole == "primary" && r.TargetType == source)
                .Select(r => r.TargetId).ToArray();
            var validIds = await SourceQuery(db, source).Where(r => targetIds.Contains(r.Id)).Select(r => r.Id).ToHashSetAsync(ct);
            foreach (var work in existing.Where(w => w.Relations.Any(r => r.RelationRole == "primary" && r.TargetType == source && !validIds.Contains(r.TargetId))))
            {
                work.Status = "resolved";
                work.ClosureReason = "custom-rule-target-unavailable";
                work.UpdatedAt = now;
            }
        }
        foreach (var rule in rules)
        {
            var config = Read(rule);
            var matched = rule.IsEnabled && config.Source != "work-item" ? await Query(db, config, now).Select(r => r.Id).ToHashSetAsync(ct) : [];
            foreach (var work in existing.Where(w => w.Status != "resolved" && w.SourceRuleCode == rule.Code && !assigned.Contains(w.Id)))
            {
                if (rule.IsEnabled
                    && work.Relations.Any(r => r.RelationRole == "primary" && r.TargetType == config.Source && matched.Contains(r.TargetId))) continue;
                work.Status = "resolved";
                work.ClosureReason = "custom-rule-no-longer-matches";
                work.UpdatedAt = now;
            }
        }
        await db.SaveChangesAsync(ct);
        var created = 0;
        var precedingRules = new List<TaskRuleConfiguration>();
        foreach (var rule in rules.Where(r => r.IsEnabled && Read(r).Source != "work-item" && (applicableRules == null || applicableRules.Contains(r.Code))).OrderByDescending(r => Read(r).Priority).ThenBy(r => r.Id))
        {
            var config = Read(rule);
            var available = Available(db, rule, config, now);
            foreach (var earlier in precedingRules.Where(c => c.Source == config.Source))
            {
                var earlierMatches = Query(db, earlier, now);
                available = available.Where(row => !earlierMatches.Any(prior => prior.Id == row.Id));
            }
            precedingRules.Add(config);
            // Bounded batches keep the scheduled job responsive; later runs continue with remaining matches.
            var matches = await available.OrderBy(r => r.Id).Take(500).ToArrayAsync(ct);
            foreach (var row in matches)
            {
                var key = GenerationKey(db.CurrentTenantId, rule.Id, config, row);
                var id = new Guid(Convert.FromHexString(key)[..16]);
                var work = new SalesWorkItem { Id = id, TenantId = db.CurrentTenantId,
                    GenerationKey = key, HasGenerationSnapshot = true, GenerationContractEndAt = row.EndAt,
                    GenerationLastContactAt = row.LastContactAt, GenerationStatus = row.Status,
                    GenerationPipelineId = row.PipelineId, GenerationStageId = row.StageId,
                    Origin = "rule", SourceRuleDefinitionId = rule.Id, SourceRuleVersion = rule.Version,
                    WorkItemType = WorkTypePrefix + rule.Code, Status = "open",
                    Title = ($"{rule.Name.Trim()} · {row.Name}") is var title && title.Length > 500 ? title[..500] : title,
                    Reason = $"Eigene Regel „{rule.Name}“ (Version {rule.Version}). Pipeline: {row.Pipeline ?? "–"}; Stufe: {row.Stage ?? "–"}.",
                    OwnerId = row.OwnerId, DueAt = now, PriorityScore = config.Priority,
                    SourceRuleCode = rule.Code, WorkItemChainId = id, CreatedAt = now, UpdatedAt = now,
                    Relations = [new SalesWorkItemRelation { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
                        WorkItemId = id, TargetType = config.Source, TargetId = row.Id, RelationRole = "primary" }] };
                work.Events.Add(new SalesWorkItemEvent { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
                    WorkItemId = id, EventType = "custom-rule-created", OccurredAt = now,
                    DetailsJson = JsonSerializer.Serialize(new { rule.Id, rule.Version, Configuration = config, Target = row }) });
                db.SalesWorkItems.Add(work);
                created++;
            }
            await db.SaveChangesAsync(ct);
        }
        return created;
    }
}

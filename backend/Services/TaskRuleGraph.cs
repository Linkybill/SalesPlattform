using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;

namespace SalesPlattform.Backend.Services;

public sealed record TaskRuleEscalation(TaskRuleCondition[] Conditions, int Priority, bool RequiresApproval, string NotificationAudience = "none");

public sealed record TaskRuleBinding(string Alias, string Source, string From, string ForeignKey,
    bool Reverse = false, string Quantifier = "any");

// One tenant-bound, read-only snapshot per evaluation. Relations are explicit, not cartesian joins.
internal sealed class TaskRuleGraph
{
    internal sealed record Row(string Source, Guid Id, Dictionary<string, object?> Values)
    {
        internal Guid? GuidValue(string key) => Values.GetValueOrDefault(key) is Guid value ? value : null;
        internal string Name => Values.GetValueOrDefault("name") as string
            ?? Values.GetValueOrDefault("displayName") as string ?? Values.GetValueOrDefault("subject") as string
            ?? Values.GetValueOrDefault("contractNumber") as string ?? Source;
    }
    internal Dictionary<string, Row[]> Rows { get; } = [];
    private readonly Dictionary<(string Source, Guid Id), Row> byId = [];
    private readonly HashSet<(string From, Guid FromId, string To, Guid ToId)> relations = [];

    internal Guid? WorkItemOwnerId(Row row)
    {
        if (row.Source == "owner") return row.Id;
        if (row.GuidValue("ownerId") is Guid ownerId) return ownerId;
        return row.Source == "contract" && row.GuidValue("customerId") is Guid customerId
            && byId.TryGetValue(("customer", customerId), out var customer) ? customer.GuidValue("ownerId") : null;
    }

    internal static async Task<TaskRuleGraph> LoadAsync(SalesPlattformDbContext db, DateTimeOffset now, CancellationToken ct)
    {
        var graph = new TaskRuleGraph();
        foreach (var source in TaskRuleDataCatalog.Registrations)
        {
            var properties = TaskRuleDataCatalog.Properties(source.Type);
            var loaded = await source.Load(db, ct);
            graph.Rows[source.Key] = loaded.Select(entity => new Row(source.Key, entity.Id,
                properties.ToDictionary(p => TaskRuleDataCatalog.Key(p.Name), p => p.GetValue(entity))))
                .Where(row => row.Values.GetValueOrDefault("sourceDeletedAt") is null
                    && row.Values.GetValueOrDefault("isActive") is not false).ToArray();
            foreach (var row in graph.Rows[source.Key]) graph.byId[(row.Source, row.Id)] = row;
        }
        foreach (var relation in await db.SalesActivityRelations.AsNoTracking().ToArrayAsync(ct))
            graph.relations.Add(("activity", relation.ActivityId, relation.TargetType, relation.TargetId));
        foreach (var relation in await db.SalesAppointmentRelations.AsNoTracking().ToArrayAsync(ct))
            graph.relations.Add(("appointment", relation.AppointmentId, relation.TargetType, relation.TargetId));
        var calendar = await db.SalesWorkCalendars.AsNoTracking().Include(c => c.WorkingHours).Include(c => c.Holidays)
            .Where(c => c.IsDefault && c.IsActive).OrderBy(c => c.Name).FirstOrDefaultAsync(ct);
        foreach (var row in graph.Rows.Values.SelectMany(r => r))
        {
            ct.ThrowIfCancellationRequested();
            var v = row.Values;
            v["isOpen"] = row.Source == "invoice"
                ? !new[] { "paid", "paid_in_full", "settled", "closed", "cancelled", "canceled", "void", "written_off", "written-off" }
                    .Contains((v.GetValueOrDefault("status") as string ?? "").ToLowerInvariant())
                : WorklistService.IsOpenStatus(v.GetValueOrDefault("status") as string);
            if (row.Source == "owner-change") {
                v["isPending"] = new[] { "pending", "open", "requested", "proposed", "new" }.Contains((v["status"] as string ?? "").ToLowerInvariant());
                v["ownerId"] = v.GetValueOrDefault("proposedOwnerId") ?? v.GetValueOrDefault("oldOwnerId");
            }
            if (row.Source == "stage") v["isOwnerChangeStage"] = new[] { "name", "stageType", "key" }
                .Any(k => new[] { "agent wechsel", "owner change" }.Any(term => (v.GetValueOrDefault(k) as string ?? "").Contains(term, StringComparison.OrdinalIgnoreCase)));
            if (row.Source == "service-case") v["isUrgent"] = new[] { "urgent", "critical", "high", "sehr hoch", "hoch" }.Contains((v["priority"] as string ?? "").ToLowerInvariant());
            v["lastContact"] = v.GetValueOrDefault("lastContactAt");
            if (row.Source is "deal" or "contract" && row.GuidValue("customerId") is Guid customerId
                && graph.byId.TryGetValue(("customer", customerId), out var customer))
                v["lastContact"] = customer.Values.GetValueOrDefault("lastContactAt");
            v["contractEnd"] = v.GetValueOrDefault("endAt");
            v["pipeline"] = v.GetValueOrDefault("pipelineId");
            v["stage"] = v.GetValueOrDefault("pipelineStageId");
            v["effectiveActivityAt"] = v.GetValueOrDefault("lastActivityAt") ?? v.GetValueOrDefault("sourceCreatedAt");
            v["effectiveLostAt"] = v.GetValueOrDefault("closingAt") ?? v.GetValueOrDefault("sourceModifiedAt") ?? v.GetValueOrDefault("sourceCreatedAt");
            v["reactivationAnchorAt"] = new[] { v["effectiveLostAt"] as DateTimeOffset?, v["lastContact"] as DateTimeOffset? }.Max();
            v["effectiveOpenAmount"] = v.GetValueOrDefault("openAmount") ?? v.GetValueOrDefault("amount");
            if (row.Source == "lead") v["workingHoursSinceCreation"] = v.GetValueOrDefault("sourceCreatedAt") is DateTimeOffset created
                ? (decimal)WorklistService.CalculateWorkingHours(created, now, calendar) : null;
        }
        graph.AddOwnerMetrics(now);
        return graph;
    }

    private void AddOwnerMetrics(DateTimeOffset now)
    {
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var fiscalYear = Rows["fiscal-year"].Where(r => r.Values.GetValueOrDefault("isClosed") is false
            && r.Values["startsAt"] is DateOnly start && start <= today && r.Values["endsAt"] is DateOnly end && end >= today)
            .OrderByDescending(r => (DateOnly)r.Values["startsAt"]!).FirstOrDefault();
        foreach (var owner in Rows["owner"])
        {
            owner.Values["currentFiscalYearId"] = fiscalYear?.Id;
            owner.Values["targetGapPoints"] = null;
            if (fiscalYear is null) continue;
            var start = (DateOnly)fiscalYear.Values["startsAt"]!;
            var end = (DateOnly)fiscalYear.Values["endsAt"]!;
            var targets = Rows["target"].Where(t => t.GuidValue("ownerId") == owner.Id && t.GuidValue("fiscalYearId") == fiscalYear.Id
                && new[] { "revenue", "umsatz", "sales" }.Any(part => (t.Values["targetType"] as string ?? "").Contains(part, StringComparison.OrdinalIgnoreCase))
                && (DateOnly)t.Values["validFrom"]! <= today && (t.Values["validTo"] is not DateOnly validTo || validTo >= today)).ToArray();
            if (targets.Any(t => t.GuidValue("targetPeriodId") is null)) targets = targets.Where(t => t.GuidValue("targetPeriodId") is null).ToArray();
            var target = targets.Sum(t => (decimal)t.Values["targetValue"]!);
            if (target <= 0) continue;
            var achieved = Rows["deal"].Where(d => d.GuidValue("ownerId") == owner.Id
                && new[] { "won", "closed_won", "converted" }.Contains((d.Values["status"] as string ?? "").ToLowerInvariant())
                && d.Values["closingAt"] is DateTimeOffset close && DateOnly.FromDateTime(close.UtcDateTime) >= start && DateOnly.FromDateTime(close.UtcDateTime) <= end)
                .Sum(d => d.Values.GetValueOrDefault("amount") is decimal amount ? amount : 0m);
            var timeShare = Math.Clamp(today.DayNumber - start.DayNumber, 0, end.DayNumber - start.DayNumber + 1) * 100m
                / Math.Max(1, end.DayNumber - start.DayNumber + 1);
            owner.Values["targetGapPoints"] = timeShare - achieved * 100m / target;
        }
    }

    internal Row[] Match(TaskRuleConfiguration config, DateTimeOffset now, CancellationToken ct)
    {
        TaskRuleGraphValidation.Validate(config);
        return Rows[config.Source].Where(row => {
            ct.ThrowIfCancellationRequested();
            var customer = row.Source == "customer" ? row.Id : row.GuidValue("customerId");
            var isCustomer = customer is Guid id && Rows["deal"].Any(d => d.GuidValue("customerId") == id && d.Values.GetValueOrDefault("status") as string == "won");
            if (isCustomer != (config.Scope == "customer")) return false;
            return config.Groups.Any(group => MatchesNode(row, "target", group, config.Bindings, now));
        }).ToArray();
    }

    // Canonical set of witnesses from complete matching groups, retaining parent/child correlation.
    internal string[] CaseValues(TaskRuleConfiguration config, Row target, string key, DateTimeOffset now)
    {
        var split = key.IndexOf('.');
        var alias = key[..split]; var field = key[(split + 1)..];
        var values = new HashSet<string>(StringComparer.Ordinal);
        void Visit(Row row, string current, TaskRuleCondition[] group, string path)
        {
            if (current == alias)
                values.Add(JsonSerializer.Serialize(new { path, row.Source, row.Id, value = row.Values.GetValueOrDefault(field) }));
            foreach (var binding in config.Bindings.Where(b => b.From == current && b.Quantifier == "any"))
                foreach (var child in Linked(row, binding).Where(r => MatchesNode(r, binding.Alias, group, config.Bindings, now)))
                    Visit(child, binding.Alias, group, path + "/" + binding.Alias + ":" + child.Id.ToString("D"));
        }
        foreach (var group in config.Groups.Where(g => MatchesNode(target, "target", g, config.Bindings, now)))
            Visit(target, "target", group, "target:" + target.Id.ToString("D"));
        return values.Order(StringComparer.Ordinal).ToArray();
    }

    internal string Explain(TaskRuleConfiguration config, Row row, DateTimeOffset now)
    {
        var customer = row.Source == "customer" ? row.Id : row.GuidValue("customerId");
        var isCustomer = customer is Guid id && Rows["deal"].Any(d => d.GuidValue("customerId") == id && d.Values.GetValueOrDefault("status") as string == "won");
        var notes = new List<string> {
            $"Kundenbedingung {config.Scope}: {(isCustomer == (config.Scope == "customer") ? "erfüllt" : "nicht erfüllt")}." };
        for (var index = 0; index < config.Groups.Length; index++)
        {
            var group = config.Groups[index];
            notes.Add($"Bedingungsgruppe {index + 1}: {(MatchesNode(row, "target", group, config.Bindings, now) ? "erfüllt" : "nicht erfüllt")}.");
            foreach (var condition in group.Where(c => c.Entity == "target"))
            {
                var actual = row.Values.GetValueOrDefault(condition.Field);
                notes.Add($"{condition.Field} {condition.Operator} {condition.Value}: aktueller Wert {JsonSerializer.Serialize(actual)}, "
                    + (Compare(actual, condition, now) ? "erfüllt" : "nicht erfüllt"));
            }
            foreach (var binding in config.Bindings.Where(b => b.From == "target"))
            {
                var count = Linked(row, binding).Count(other => MatchesNode(other, binding.Alias, group, config.Bindings, now));
                notes.Add($"Verknüpfung {binding.Alias} ({binding.Quantifier}): {count} passende Datensätze. "
                    + string.Join(" UND ", group.Where(c => c.Entity != "target").Select(c => $"{c.Entity}.{c.Field} {c.Operator} {c.Value}")));
            }
        }
        return string.Join("; ", notes);
    }

    private IEnumerable<Row> Linked(Row row, TaskRuleBinding binding)
        => Rows[binding.Source].Where(other => binding.ForeignKey == "relation"
            ? binding.Reverse ? relations.Contains((other.Source, other.Id, row.Source, row.Id)) : relations.Contains((row.Source, row.Id, other.Source, other.Id))
            : binding.Reverse ? other.GuidValue(binding.ForeignKey) == row.Id : row.GuidValue(binding.ForeignKey) == other.Id);

    private bool MatchesNode(Row row, string alias, TaskRuleCondition[] conditions, TaskRuleBinding[] bindings, DateTimeOffset now)
    {
        if (!conditions.Where(c => c.Entity == alias).All(c => Compare(row.Values.GetValueOrDefault(c.Field), c, now))) return false;
        foreach (var binding in bindings.Where(b => b.From == alias))
        {
            var linked = Linked(row, binding);
            var any = linked.Any(other => MatchesNode(other, binding.Alias, conditions, bindings, now));
            if (binding.Quantifier == "none" ? any : !any) return false;
        }
        return true;
    }

    internal static bool Compare(object? actual, TaskRuleCondition condition, DateTimeOffset now)
    {
        var missing = actual is null || actual is string text && string.IsNullOrWhiteSpace(text);
        if (condition.Operator == "missing") return missing;
        if (condition.Operator == "present") return !missing;
        if (missing) return false;
        if (actual is DateTimeOffset timestamp || actual is DateOnly)
        {
            var date = actual is DateTimeOffset instant ? instant : new DateTimeOffset(((DateOnly)actual!).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            if (condition.Operator == "olderThan") return date <= now.AddDays(-double.Parse(condition.Value, CultureInfo.InvariantCulture));
            if (condition.Operator == "afterDays") return date > now.AddDays(double.Parse(condition.Value, CultureInfo.InvariantCulture));
            if (condition.Operator == "withinDays") return date >= now && date <= now.AddDays(double.Parse(condition.Value, CultureInfo.InvariantCulture));
            return CompareResult(date.CompareTo(DateTimeOffset.Parse(condition.Value, CultureInfo.InvariantCulture)), condition.Operator);
        }
        if (actual is decimal or int or double)
            return CompareResult(Convert.ToDecimal(actual, CultureInfo.InvariantCulture).CompareTo(decimal.Parse(condition.Value, CultureInfo.InvariantCulture)), condition.Operator);
        if (actual is bool boolean) return CompareResult(boolean.CompareTo(bool.Parse(condition.Value)), condition.Operator);
        if (actual is Guid guid) return CompareResult(guid.CompareTo(Guid.Parse(condition.Value)), condition.Operator);
        var left = Convert.ToString(actual, CultureInfo.InvariantCulture)!.Trim();
        return condition.Operator == "contains" ? left.Contains(condition.Value, StringComparison.OrdinalIgnoreCase)
            : CompareResult(string.Compare(left, condition.Value.Trim(), StringComparison.OrdinalIgnoreCase), condition.Operator);
    }
    private static bool CompareResult(int comparison, string op) => op switch {
        "eq" => comparison == 0, "neq" => comparison != 0, "gt" => comparison > 0,
        "gte" => comparison >= 0, "lt" => comparison < 0, "lte" => comparison <= 0, _ => false
    };
}

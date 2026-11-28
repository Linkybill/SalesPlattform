using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;

namespace SalesPlattform.Backend.Services;

public static partial class TaskRuleEngine
{
    internal static IQueryable<TaskRuleRow> RelatedRows(SalesPlattformDbContext db, string entity)
        => entity switch {
            "customer" => SourceQuery(db, "customer"),
            "deal" => db.SalesDeals.AsNoTracking().Where(d => d.IsActive && d.SourceDeletedAt == null)
                .Select(d => new TaskRuleRow { Id = d.Id, CustomerId = d.CustomerId, Status = d.Status, Name = d.Name,
                    PipelineId = d.PipelineId, StageId = d.PipelineStageId, Industry = d.Customer == null ? null : d.Customer.Industry,
                    LastContactAt = d.Customer == null ? null : d.Customer.LastContactAt }),
            "lead" => db.SalesLeads.AsNoTracking().Where(l => l.IsActive && l.SourceDeletedAt == null)
                .Select(l => new TaskRuleRow { Id = l.Id, CustomerId = l.CustomerId, Name = l.Name, Status = l.Status,
                    Phone = l.Phone, Industry = l.Industry, LastContactAt = l.LastContactAt }),
            _ => throw new ArgumentException("Unbekannte verknüpfte Filterquelle.")
        };

    internal static Expression<Func<TaskRuleRow, bool>> GroupPredicate(IEnumerable<TaskRuleCondition> conditions, DateTimeOffset now)
    {
        var row = Expression.Parameter(typeof(TaskRuleRow), "row");
        Expression body = Expression.Constant(true);
        foreach (var condition in conditions)
        {
            var filter = Condition(condition, now);
            body = Expression.AndAlso(body, new ReplaceParameter(filter.Parameters[0], row).Visit(filter.Body)!);
        }
        return Expression.Lambda<Func<TaskRuleRow, bool>>(body, row);
    }

    internal static IQueryable<TaskRuleRow> ApplyFilters(SalesPlattformDbContext db, IQueryable<TaskRuleRow> rows,
        TaskRuleConfiguration config, DateTimeOffset now)
    {
        // This predicate is outside the editable OR groups and cannot be overridden.
        rows = config.Scope == "customer"
            ? rows.Where(r => r.CustomerId != null && db.SalesDeals.Any(d => d.CustomerId == r.CustomerId && d.Status == "won" && d.SourceDeletedAt == null))
            : rows.Where(r => r.CustomerId == null || !db.SalesDeals.Any(d => d.CustomerId == r.CustomerId && d.Status == "won" && d.SourceDeletedAt == null));
        IQueryable<Guid> matches = rows.Where(r => false).Select(r => r.Id);
        foreach (var group in config.Groups)
        {
            var groupRows = rows.Where(GroupPredicate(group.Where(c => c.Entity == "target"), now));
            foreach (var relation in group.Where(c => c.Entity != "target").GroupBy(c => c.Entity))
            {
                var related = RelatedRows(db, relation.Key).Where(GroupPredicate(relation, now));
                groupRows = groupRows.Where(r => r.CustomerId != null && related.Any(other => other.CustomerId == r.CustomerId));
            }
            matches = matches.Concat(groupRows.Select(r => r.Id));
        }
        return rows.Where(r => matches.Contains(r.Id));
    }

    // Work-item candidates already apply availability/CRM-completion checks in planning.
    internal static async Task<Dictionary<Guid, int[]>> MatchWorkRowsAsync(SalesPlattformDbContext db,
        TaskRuleConfiguration config, TaskRuleRow[] rows, DateTimeOffset now, CancellationToken ct)
    {
        var customerIds = rows.Where(r => r.CustomerId != null).Select(r => r.CustomerId!.Value).Distinct().ToArray();
        var won = await db.SalesDeals.Where(d => d.CustomerId != null && customerIds.Contains(d.CustomerId.Value)
            && d.Status == "won" && d.SourceDeletedAt == null).Select(d => d.CustomerId!.Value).ToHashSetAsync(ct);
        var result = new Dictionary<Guid, List<int>>();
        for (var i = 0; i < config.Groups.Length; i++)
        {
            var group = config.Groups[i];
            var target = GroupPredicate(group.Where(c => c.Entity == "target"), now).Compile();
            var allowed = rows.Where(r => ((r.CustomerId is Guid id && won.Contains(id)) == (config.Scope == "customer")) && target(r)).ToArray();
            foreach (var relation in group.Where(c => c.Entity != "target").GroupBy(c => c.Entity))
            {
                var matchingCustomers = await RelatedRows(db, relation.Key).Where(GroupPredicate(relation, now))
                    .Where(r => r.CustomerId != null && customerIds.Contains(r.CustomerId.Value)).Select(r => r.CustomerId!.Value).ToHashSetAsync(ct);
                allowed = allowed.Where(r => r.CustomerId is Guid id && matchingCustomers.Contains(id)).ToArray();
            }
            foreach (var row in allowed)
            {
                if (!result.TryGetValue(row.Id, out var groups)) result[row.Id] = groups = [];
                groups.Add(i + 1);
            }
        }
        return result.ToDictionary(p => p.Key, p => p.Value.ToArray());
    }
}

using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;

namespace SalesPlattform.Backend.Services;

public sealed record TaskRuleReferenceIssue(string Kind, Guid Id, string Name, string Code, string Reason);

internal static class TaskRuleReferences
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    internal static async Task<TaskRuleReferenceIssue[]> InspectAsync(SalesPlattformDbContext db, CancellationToken ct)
    {
        var definitions = await db.SalesRuleDefinitions.AsNoTracking().Where(r => r.AutomationMode == TaskRuleEngine.Mode).ToDictionaryAsync(r => r.Code, ct);
        var allowed = (await TaskRuleGoals.OptionsAsync(db, ct)).Select(r => r.Key).ToHashSet();
        var result = new List<TaskRuleReferenceIssue>();
        void Add(string kind, Guid id, string name, IEnumerable<string> keys)
        {
            foreach (var code in keys.Select(TaskRuleGoals.Code).Distinct())
            {
                if (!definitions.ContainsKey(code)) result.Add(new(kind, id, name, code, "Aufgabenfilter fehlt oder wurde entfernt"));
                else if (!allowed.Contains(code)) result.Add(new(kind, id, name, code, "Aufgabenfilter ist nicht für diese Verteilung geeignet"));
            }
        }
        foreach (var profile in await db.TaskGoalProfiles.AsNoTracking().Include(p => p.Items).ToArrayAsync(ct))
            Add("profile", profile.Id, profile.Name, profile.Items.Select(i => i.TaskType));
        foreach (var plan in await db.SalesTaskGoalPlans.AsNoTracking().Where(p => p.DeactivatedAt == null).ToArrayAsync(ct))
            Add(plan.MembershipId is null ? "period" : "employee", plan.Id, plan.Name,
                JsonSerializer.Deserialize<SalesTaskGoalConfiguration>(plan.Configuration, Json)!.Goals.Select(g => g.TaskType));
        return result.OrderBy(r => r.Name).ThenBy(r => r.Code).ToArray();
    }

    // Caller holds the planning lock. Only the supplied codes are removed; no task history is deleted.
    internal static async Task<int> RemoveAsync(SalesPlattformDbContext db, HashSet<string> codes, CancellationToken ct)
    {
        var removed = 0;
        foreach (var profile in await db.TaskGoalProfiles.Include(p => p.Items).ToArrayAsync(ct))
        {
            var items = profile.Items.Where(i => codes.Contains(TaskRuleGoals.Code(i.TaskType))).ToArray();
            if (items.Length == 0) continue;
            foreach (var item in items) { profile.Items.Remove(item); db.TaskGoalProfileItems.Remove(item); }
            profile.Revision = Guid.NewGuid(); removed += items.Length;
        }
        foreach (var plan in await db.SalesTaskGoalPlans.ToArrayAsync(ct))
        {
            var config = JsonSerializer.Deserialize<SalesTaskGoalConfiguration>(plan.Configuration, Json)!;
            var goals = config.Goals.Where(g => !codes.Contains(TaskRuleGoals.Code(g.TaskType))).ToArray();
            if (goals.Length == config.Goals.Length) continue;
            removed += config.Goals.Length - goals.Length;
            plan.Configuration = JsonSerializer.Serialize(config with { Goals = goals });
            plan.Revision = Guid.NewGuid();
        }
        await db.SaveChangesAsync(ct);
        return removed;
    }
}

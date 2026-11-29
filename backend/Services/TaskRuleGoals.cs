using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;

namespace SalesPlattform.Backend.Services;

// The existing goal DTO/storage field TaskType is retained for API compatibility.
// New values are stable rule codes; historical category keys resolve to defaults.
public static class TaskRuleGoals
{
    public static string Code(string key) => TaskRuleDefaults.Definitions
        .FirstOrDefault(d => d.Configuration.Category == key)?.Code ?? key;

    public static DailyTaskGoal[] Normalize(IEnumerable<DailyTaskGoal> goals) =>
        goals.Select(g => g with { TaskType = Code(g.TaskType) }).ToArray();

    public static async Task<TaskGoalType[]> OptionsAsync(SalesPlattformDbContext db, CancellationToken ct)
    {
        var allRules = await db.SalesRuleDefinitions.AsNoTracking().ToArrayAsync(ct);
        var rules = allRules.Where(r => r.AutomationMode == TaskRuleEngine.Mode).ToArray();
        return rules.Where(r => TaskRuleEngine.Read(r).Scope == "acquisition" && !TaskRuleEngine.RoutesDirectlyToOwner(TaskRuleEngine.Read(r).Source) && TaskRuleEngine.Read(r).Source != "work-item").Select(r => new TaskGoalType(r.Code, r.Name + (r.IsEnabled ? "" : " (inaktiv)"), r.Description))
            .Concat(TaskRuleDefaults.Definitions.Where(d => d.Configuration.Scope == "acquisition" && d.Configuration.Source != "work-item" && !allRules.Any(r => r.Code == d.Code))
                .Select(d => new TaskGoalType(d.Code, d.Title, d.Description))).OrderBy(r => r.Name).ToArray();
    }

    public static async Task<DailyTaskGoal[]> ValidateAsync(SalesPlattformDbContext db, DailyTaskGoal[]? goals, CancellationToken ct)
    {
        if (goals is null || goals.Length > 500 || goals.Any(g => g is null || string.IsNullOrWhiteSpace(g.TaskType)
            || g.DailyTarget is < 0 or > 10000)) throw new ArgumentException("Bitte gültige Regeln und Tagesmengen zwischen 0 und 10.000 wählen.");
        var normalized = Normalize(goals);
        var options = (await OptionsAsync(db, ct)).Select(r => r.Key).ToHashSet();
        if (normalized.Select(g => g.TaskType).Distinct().Count() != normalized.Length
            || normalized.Any(g => !options.Contains(g.TaskType)))
            throw new ArgumentException("Für Tagesziele sind nur Akquiseregeln zulässig; jede Regel darf höchstens einmal ausgewählt werden.");
        return normalized;
    }
}

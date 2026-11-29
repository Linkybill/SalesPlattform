using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Services;

internal static class ReferenceChecks
{
    internal static async Task Run(SalesPlattformDbContext db, Action<bool, string> check)
    {
        var rule = new SalesRuleDefinition { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
            Code = "USR-kept", Name = "Inactive but present", AutomationMode = TaskRuleEngine.Mode,
            IsEnabled = false, ParametersJson = JsonSerializer.Serialize(new TaskRuleConfiguration("lead", "acquisition", 50,
                [[new("phone", "present", "")]])) };
        var profile = new TaskGoalProfile { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, Name = "Needs correction", Revision = Guid.NewGuid() };
        foreach (var code in new[] { rule.Code, "USR-missing" }) profile.Items.Add(new TaskGoalProfileItem {
            Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, ProfileId = profile.Id, TaskType = code, DailyTarget = 3 });
        var plan = new SalesTaskGoalPlan { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
            Name = "Employee plan", MembershipId = Guid.NewGuid(), Revision = Guid.NewGuid(),
            Configuration = JsonSerializer.Serialize(new SalesTaskGoalConfiguration([new(rule.Code, 2), new("USR-missing", 5)], ["Industry"])) };
        db.AddRange(rule, profile, plan); await db.SaveChangesAsync();
        var issues = await TaskRuleReferences.InspectAsync(db, default);
        check(issues.Length == 2 && issues.All(i => i.Code == "USR-missing"), "Missing references appear in profiles and plans; inactive existing filters are not missing.");
        var oldRevision = profile.Revision;
        check(await TaskRuleReferences.RemoveAsync(db, ["USR-missing"], default) == 2, "Cleanup removes only the missing references.");
        check(profile.Items.Single().TaskType == rule.Code && profile.Revision != oldRevision, "Profile keeps valid goals and changes its concurrency revision.");
        var config = JsonSerializer.Deserialize<SalesTaskGoalConfiguration>(plan.Configuration)!;
        check(config.Goals.Single().DailyTarget == 2 && config.Industries.Single() == "Industry", "Cleanup preserves unrelated quantities and industries.");
        check((await TaskRuleReferences.InspectAsync(db, default)).Length == 0, "Cleanup leaves no missing references.");
        check(await TaskRuleReferences.RemoveAsync(db, ["USR-missing"], default) == 0, "Repeated cleanup is idempotent.");
        await TaskRuleReferences.RemoveAsync(db, [rule.Code], default);
        rule.AutomationMode = "deleted-task-filter"; await db.SaveChangesAsync();
        check(!profile.Items.Any() && !JsonSerializer.Deserialize<SalesTaskGoalConfiguration>(plan.Configuration)!.Goals.Any(), "Removing a filter can leave empty profiles and plans.");
        check(!(await TaskRuleGoals.OptionsAsync(db, default)).Any(r => r.Key == rule.Code), "Removed filters cannot be selected again.");
    }
}

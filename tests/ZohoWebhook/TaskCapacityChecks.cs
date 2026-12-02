using System.Text.Json;
using IdentityPlatform.Shared.Database;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Services;

internal static class TaskCapacityChecks
{
    internal static async Task Run(Action<bool, string> check)
    {
        var tenant = Guid.NewGuid(); var member = Guid.NewGuid();
        await using var db = new SalesPlattformDbContext(new DbContextOptionsBuilder<SalesPlattformDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        ((IPlatformTenantDbContext)db).SetPlatformTenant(tenant, true);
        var now = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
        var role = await SalesTaskRoleCatalog.SaveAsync(db, null, new("Capacity"), default);
        db.Add(new SalesTaskEmployeeRole { Id = Guid.NewGuid(), TenantId = tenant, MembershipId = member, RoleId = role.Id });
        db.Add(new SalesRuleDefinition { Id = Guid.NewGuid(), TenantId = tenant, Code = "CAP", Name = "Capacity filter",
            IsEnabled = true, Version = 1, AutomationMode = TaskRuleEngine.Mode,
            ParametersJson = JsonSerializer.Serialize(new TaskRuleConfiguration("lead", "acquisition", 50, [[new("phone", "present", "")]])) });
        for (var i = 0; i < 20; i++) db.Add(new SalesLead { Id = Guid.NewGuid(), TenantId = tenant, Name = "Lead", Phone = "123", Status = "open" });
        await db.SaveChangesAsync();
        SaveTaskGoalProfileRequest Request(int cap, Guid? revision = null) => new("Cap", null, [new("CAP", null, null, cap, null)], revision, [], role.Id);
        var profile = await TaskGoalProfileService.SaveToDatabaseAsync(db, null, Request(3), default);
        await TaskGoalProfileService.SaveToDatabaseAsync(db, null, Request(3), default);
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now, default) == 3, "Identical profiles do not double the cap.");
        async Task CloseAssigned()
        {
            var ids = await db.SalesTaskAssignments.Select(a => a.WorkItemId).ToArrayAsync();
            foreach (var work in await db.SalesWorkItems.Where(w => ids.Contains(w.Id)).ToArrayAsync()) work.Status = "completed";
            await db.SaveChangesAsync();
        }
        await CloseAssigned();
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now.AddHours(1), default) == 0, "Today's completed assignments still consume the daily cap.");
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now.AddDays(1), default) == 3, "New day resets daily cap after old tasks are completed.");
        var openIds = await db.SalesTaskAssignments.Where(a => a.AssignedOn == new DateOnly(2026, 12, 2)).Select(a => a.WorkItemId).ToArrayAsync();
        var open = await db.SalesWorkItems.Where(w => openIds.Contains(w.Id)).ToArrayAsync();
        open[0].Status = "snoozed"; open[1].Status = "scheduled";
        await db.SaveChangesAsync();
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now.AddDays(2), default) == 0, "Old open, scheduled and snoozed tasks all consume capacity.");
        open[0].Status = "completed"; await db.SaveChangesAsync();
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now.AddDays(2), default) == 1, "Completing old work frees exactly one slot.");
        profile = await TaskGoalProfileService.SaveToDatabaseAsync(db, profile.Id, Request(1, profile.Revision), default);
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now.AddDays(3), default) == 0, "Lower cap does not remove existing assignments or refill an overfull queue.");
        await CloseAssigned();
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now.AddDays(3), default) == 1, "Strictest overlapping profile wins after capacity becomes free.");
        var replacement = await SalesTaskRoleCatalog.SaveAsync(db, null, new("Replacement"), default);
        await TaskGoalProfileService.SaveToDatabaseAsync(db, null, Request(1) with { RoleId = replacement.Id }, default);
        (await db.SalesTaskEmployeeRoles.SingleAsync()).RoleId = replacement.Id;
        await db.SaveChangesAsync();
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now.AddDays(3), default) == 0, "Role and source profile changes do not reset counters.");
        await TaskGoalProfileService.SaveToDatabaseAsync(db, null, Request(0) with { RoleId = replacement.Id }, default);
        await CloseAssigned();
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now.AddDays(4), default) == 0, "A zero cap in an overlapping profile blocks allocation.");
        check(await db.SalesTaskAssignments.Select(a => a.WorkItemId).Distinct().CountAsync() == await db.SalesTaskAssignments.CountAsync(), "No work item is assigned twice.");
    }
}

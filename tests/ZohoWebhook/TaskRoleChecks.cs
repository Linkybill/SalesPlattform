using System.Text.Json;
using IdentityPlatform.Shared.Database;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Services;

internal static class TaskRoleChecks
{
    internal static async Task Run(Action<bool, string> check)
    {
        await TaskCapacityChecks.Run(check);
        await TaskPriorityPeriodChecks.Run(check);
        var tenant = Guid.NewGuid();
        var options = new DbContextOptionsBuilder<SalesPlattformDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new SalesPlattformDbContext(options);
        ((IPlatformTenantDbContext)db).SetPlatformTenant(tenant, true);
        var now = new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
        var day = new DateOnly(2026, 11, 30);
        var first = Guid.NewGuid(); var second = Guid.NewGuid(); var unmatched = Guid.NewGuid();
        db.Add(new SalesRuleDefinition { Id = Guid.NewGuid(), TenantId = tenant, Code = "ROLE-TEST", Name = "Role filter",
            IsEnabled = true, Version = 1, AutomationMode = TaskRuleEngine.Mode,
            ParametersJson = JsonSerializer.Serialize(new TaskRuleConfiguration("lead", "acquisition", 50, [[new("phone", "present", "")]])) });
        var junior = await SalesTaskRoleCatalog.SaveAsync(db, null, new(" Junior "), default);
        var other = await SalesTaskRoleCatalog.SaveAsync(db, null, new("Other"), default);
        async Task Reject<T>(Func<Task> action) where T : Exception
        {
            try { await action(); throw new Exception("Expected rejection"); }
            catch (T) { check(true, "Rejected invalid role operation"); }
        }
        await Reject<ArgumentException>(() => SalesTaskRoleCatalog.SaveAsync(db, null, new("junior"), default));
        await Reject<ArgumentException>(() => SalesTaskRoleCatalog.RequireRoleAsync(db, Guid.NewGuid(), default));
        foreach (var member in new[] { first, second, unmatched })
            db.Add(new SalesTaskEmployeeRole { Id = Guid.NewGuid(), TenantId = tenant, MembershipId = member, RoleId = member == unmatched ? other.Id : junior.Id });
        for (var i = 0; i < 40; i++) db.Add(new SalesLead { Id = Guid.NewGuid(), TenantId = tenant, Name = "Role lead", Phone = "123", Status = "open", Industry = i < 20 ? "Bau" : "Handel" });
        await db.SaveChangesAsync();
        TaskGoalItemDto[] Items(int n) => [new("ROLE-TEST", null, null, n, null)];
        var p1 = await TaskGoalProfileService.SaveToDatabaseAsync(db, null, new("Bau", null, Items(1), null, ["Bau"], junior.Id), default);
        var p2 = await TaskGoalProfileService.SaveToDatabaseAsync(db, null, new("Handel", null, Items(2), null, ["Handel"], junior.Id), default);
        check(p1.Role == "Junior", "Profile role is normalized and returned.");
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now, default) == 2, "Matching profiles share the strictest cap per employee/filter instead of adding quantities.");
        await Reject<ArgumentException>(() => SalesTaskRoleCatalog.DeleteAsync(db, junior.Id, default));
        var previousRevision = junior.Revision;
        await SalesTaskRoleCatalog.SaveAsync(db, junior.Id, new("Senior", junior.Revision), default);
        check(await db.TaskGoalProfiles.CountAsync(p => p.RoleId == junior.Id) == 2, "Rename preserves profile references.");
        await Reject<SalesTaskPlanConflictException>(() => SalesTaskRoleCatalog.SaveAsync(db, junior.Id, new("Stale", previousRevision), default));
        var unused = await SalesTaskRoleCatalog.SaveAsync(db, null, new("Unused"), default);
        await SalesTaskRoleCatalog.DeleteAsync(db, unused.Id, default);
        check(!await db.SalesTaskRoles.AnyAsync(r => r.Id == unused.Id), "Unused roles can be deleted.");
        var assignments = await db.SalesTaskAssignments.ToArrayAsync();
        check(assignments.All(a => a.MembershipId != unmatched), "An unmatched role receives no tasks.");
        check(new[] { first, second }.All(m => assignments.Count(a => a.MembershipId == m) == 1)
            && assignments.All(a => (a.PlanId == p1.Id && a.Industry == "Bau") || (a.PlanId == p2.Id && a.Industry == "Handel")),
            "Each member stays within the common cap and assignments retain a matching profile source.");
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now, default) == 0, "Repeated distribution is idempotent across matching profiles.");
        await TaskGoalProfileService.SaveToDatabaseAsync(db, p1.Id, new("Bau", null, Items(2), p1.Revision, ["Bau"], junior.Id), default);
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now, default) == 2, "Profile edits immediately update inherited quantities, counting prior assignments.");
        SalesTeamUser[] users = [new(first, "first@example.test"), new(second, "second@example.test")];
        await SalesTaskPlanningService.SaveToDatabaseAsync(db, first, null, new("Pause", [new("ROLE-TEST", 0)], [], null, null, null), users, day, default);
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now.AddDays(1), default) == 0, "A zero override blocks the first employee; open backlog blocks further allocation to the second.");
        check(!await db.SalesTaskAssignments.AnyAsync(a => a.AssignedOn == day.AddDays(1) && a.MembershipId == first), "Zero does not fall back to inherited quotas.");
        foreach (var work in await db.SalesWorkItems.Where(w => db.SalesTaskAssignments.Any(a => a.WorkItemId == w.Id)).ToArrayAsync()) work.Status = "completed";
        await db.SaveChangesAsync();
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now.AddDays(1), default) == 2,
            "Completed old work frees capacity for the employee without a zero override.");
        await SalesTaskPlanningService.ResetEmployeeGoalsInDatabaseAsync(db, first, default);
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now.AddDays(1), default) == 2, "Reset restores role profiles without changing the other employee's assignments.");
        await SalesTaskPlanningService.SaveToDatabaseAsync(db, first, null, new("Override", [new("ROLE-TEST", 1)], ["Bau"], null, null, null), users, day, default);
        foreach (var work in await db.SalesWorkItems.Where(w => w.Status == "open" && db.SalesTaskAssignments.Any(a => a.WorkItemId == w.Id)).ToArrayAsync()) work.Status = "completed";
        await db.SaveChangesAsync();
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now.AddDays(2), default) == 3, "A positive personal goal replaces rather than adds to role profiles.");
        await SalesTaskPlanningService.SaveToDatabaseAsync(db, null, null, new("Period", [new("ROLE-TEST", 0)], [], null, day.AddDays(3), day.AddDays(3), RoleIds: [junior.Id]), users, day, default);
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now.AddDays(3), default) == 0, "Period goals keep precedence over both personal and role goals.");
        var secondRole = await db.SalesTaskEmployeeRoles.SingleAsync(r => r.MembershipId == second);
        secondRole.RoleId = other.Id; await db.SaveChangesAsync();
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now.AddDays(4), default) == 1, "After priority period ends the personal cap resumes and the other role receives nothing.");
        await using var foreign = new SalesPlattformDbContext(options);
        ((IPlatformTenantDbContext)foreign).SetPlatformTenant(Guid.NewGuid(), true);
        await Reject<ArgumentException>(() => SalesTaskRoleCatalog.RequireRoleAsync(foreign, junior.Id, default));
        check(!await foreign.SalesTaskRoles.AnyAsync() && !await foreign.SalesTaskEmployeeRoles.AnyAsync() && !await foreign.TaskGoalProfiles.AnyAsync(), "Role assignments and profiles are tenant isolated.");
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(foreign, now, default) == 0, "A foreign tenant cannot distribute from these profiles.");
    }
}

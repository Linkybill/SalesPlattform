using System.Text.Json;
using IdentityPlatform.Shared.Database;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Services;

internal static class TaskPriorityPeriodChecks
{
    internal static async Task Run(Action<bool, string> check)
    {
        var options = new DbContextOptionsBuilder<SalesPlattformDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new SalesPlattformDbContext(options);
        var tenant = Guid.NewGuid(); var junior = Guid.NewGuid(); var senior = Guid.NewGuid();
        ((IPlatformTenantDbContext)db).SetPlatformTenant(tenant, true);
        var now = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero); var day = new DateOnly(2026, 12, 1);
        var jr = await SalesTaskRoleCatalog.SaveAsync(db, null, new("Junior"), default);
        var sr = await SalesTaskRoleCatalog.SaveAsync(db, null, new("Senior"), default);
        db.AddRange(new SalesTaskEmployeeRole { Id = Guid.NewGuid(), TenantId = tenant, MembershipId = junior, RoleId = jr.Id },
            new SalesTaskEmployeeRole { Id = Guid.NewGuid(), TenantId = tenant, MembershipId = senior, RoleId = sr.Id });
        foreach (var code in new[] { "NORMAL", "PRIORITY" }) db.Add(new SalesRuleDefinition { Id = Guid.NewGuid(), TenantId = tenant,
            Code = code, Name = code, IsEnabled = true, Version = 1, AutomationMode = TaskRuleEngine.Mode,
            ParametersJson = JsonSerializer.Serialize(new TaskRuleConfiguration("lead", "acquisition", 50, [[new("phone", "present", "")]])) });
        for (var i = 0; i < 12; i++) db.Add(new SalesLead { Id = Guid.NewGuid(), TenantId = tenant, Name = "Period lead", Phone = "123", Status = "open" });
        await db.SaveChangesAsync();
        foreach (var role in new[] { jr, sr }) await TaskGoalProfileService.SaveToDatabaseAsync(db, null,
            new("Normal", null, [new("NORMAL", null, null, 2, null)], null, [], role.Id), default);
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now, default) == 4, "Both roles start with full normal queues.");
        var oldJunior = await db.SalesTaskAssignments.Where(a => a.MembershipId == junior).Select(a => a.WorkItemId).ToArrayAsync();
        var oldSenior = await db.SalesTaskAssignments.Where(a => a.MembershipId == senior).Select(a => a.Id).ToArrayAsync();
        SalesTeamUser[] users = [new(junior, "junior@test.example"), new(senior, "senior@test.example")];
        SaveSalesTaskPlan Request(int cap) => new("Priority", [new("PRIORITY", cap)], [], null, day, day.AddDays(1), RoleIds: [jr.Id]);
        async Task Reject<T>(Func<Task> action) where T : Exception
        {
            try { await action(); throw new Exception("Expected rejection"); }
            catch (T) { check(true, "Invalid period rejected"); }
        }
        await Reject<ArgumentException>(() => SalesTaskPlanningService.SaveToDatabaseAsync(db, null, null, Request(3) with { RoleIds = [] }, users, day, default));
        await Reject<ArgumentException>(() => SalesTaskPlanningService.SaveToDatabaseAsync(db, null, null, Request(3) with { RoleIds = [Guid.NewGuid()] }, users, day, default));
        var period = await SalesTaskPlanningService.SaveToDatabaseAsync(db, null, null, Request(3), users, day, default);
        check(period.RoleIds!.SequenceEqual([jr.Id]), "Period persists central role references.");
        await Reject<ArgumentException>(() => SalesTaskRoleCatalog.DeleteAsync(db, jr.Id, default));
        await Reject<ArgumentException>(() => SalesTaskPlanningService.SaveToDatabaseAsync(db, null, null, Request(3), users, day, default));
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now, default) == 3, "Priority period replaces a full queue with its own tasks, above the profile cap.");
        check(!await db.SalesTaskAssignments.AnyAsync(a => oldJunior.Contains(a.WorkItemId))
            && await db.SalesWorkItems.CountAsync(w => oldJunior.Contains(w.Id) && w.Status == "open") == 2,
            "Old tasks are unassigned, remain open and are not deleted.");
        check(await db.SalesTaskAssignments.CountAsync(a => oldSenior.Contains(a.Id)) == 2, "Unaffected role retains its original assignments.");
        var priorityIds = await db.SalesTaskAssignments.Where(a => a.MembershipId == junior).Select(a => a.Id).ToArrayAsync();
        var events = await db.SalesWorkItemEvents.CountAsync(e => e.EventType == "priority-period-unassigned");
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now.AddMinutes(5), default) == 0
            && await db.SalesTaskAssignments.CountAsync(a => priorityIds.Contains(a.Id)) == 3
            && await db.SalesWorkItemEvents.CountAsync(e => e.EventType == "priority-period-unassigned") == events,
            "Repeated job execution does not revoke or reassign the same period revision.");
        period = await SalesTaskPlanningService.SaveToDatabaseAsync(db, null, period.Id, Request(1) with { Revision = period.Revision }, users, day, default);
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now.AddMinutes(10), default) == 1
            && await db.SalesTaskAssignments.CountAsync(a => a.MembershipId == junior) == 1, "Editing an active period rebuilds its queue once.");
        var newcomer = Guid.NewGuid();
        db.Add(new SalesTaskEmployeeRole { Id = Guid.NewGuid(), TenantId = tenant, MembershipId = newcomer, RoleId = jr.Id });
        await db.SaveChangesAsync();
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now.AddMinutes(15), default) == 1
            && await db.SalesTaskAssignments.AnyAsync(a => a.MembershipId == newcomer && a.PlanId == period.Id), "New role members dynamically enter the priority period.");
        await SalesTaskPlanningService.DeactivatePeriodInDatabaseAsync(db, period.Id, now, default);
        await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now.AddMinutes(20), default);
        check(!await db.SalesTaskPriorityStates.AnyAsync() && !await db.SalesTaskAssignments.AnyAsync(a => a.PlanId == period.Id), "Deactivation returns priority work to the pool and clears applied state.");
        check(await db.SalesTaskAssignments.CountAsync(a => a.MembershipId == junior && a.RuleCode == "NORMAL") == 2, "Normal role profile resumes after deactivation.");
        var protectedIds = new List<Guid>();
        foreach (var scope in new[] { "crm", "customer", "acquisition" })
        {
            var work = new SalesWorkItem { Id = Guid.NewGuid(), TenantId = tenant, Title = "Protected", WorkItemType = "test",
                WorkItemChainId = Guid.NewGuid(), Origin = scope == "acquisition" ? "rule" : "crm",
                Status = scope == "acquisition" ? "completed" : "open", CreatedAt = now, UpdatedAt = now };
            var assignment = new SalesTaskAssignment { Id = Guid.NewGuid(), TenantId = tenant, WorkItemId = work.Id,
                MembershipId = junior, PlanId = Guid.NewGuid(), RuleScope = scope, RuleCode = "PROTECTED", TaskType = "PROTECTED",
                Title = "Protected", TargetType = "lead", TargetId = Guid.NewGuid(), AssignedOn = day.AddDays(-1) };
            db.AddRange(work, assignment); protectedIds.Add(assignment.Id);
        }
        await db.SaveChangesAsync();
        var future = await SalesTaskPlanningService.SaveToDatabaseAsync(db, null, null, Request(1) with { StartsOn = day.AddDays(2), EndsOn = day.AddDays(2) }, users, day, default);
        await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now.AddMinutes(25), default);
        check(!await db.SalesTaskPriorityStates.AnyAsync(), "Future period does not revoke current tasks early.");
        await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now.AddDays(2), default);
        check(await db.SalesTaskAssignments.CountAsync(a => a.PlanId == future.Id) == 2, "Scheduled start applies to current matching role members.");
        check(await db.SalesTaskAssignments.CountAsync(a => protectedIds.Contains(a.Id) && a.MembershipId == junior) == 3,
            "CRM assignments, customer responsibility and completed tasks remain untouched.");
        (await db.SalesTaskEmployeeRoles.SingleAsync(r => r.MembershipId == newcomer)).RoleId = sr.Id;
        await db.SaveChangesAsync();
        await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now.AddDays(2).AddMinutes(5), default);
        check(!await db.SalesTaskPriorityStates.AnyAsync(s => s.MembershipId == newcomer)
            && !await db.SalesTaskAssignments.AnyAsync(a => a.MembershipId == newcomer && a.PlanId == future.Id),
            "Leaving the selected role releases priority work and resumes ordinary distribution.");
        await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now.AddDays(3), default);
        check(!await db.SalesTaskPriorityStates.AnyAsync() && !await db.SalesTaskAssignments.AnyAsync(a => a.PlanId == future.Id), "Inclusive period end releases the priority queue on the following day.");
        var parallel = Request(1) with { StartsOn = day.AddDays(4), EndsOn = day.AddDays(4) };
        await SalesTaskPlanningService.SaveToDatabaseAsync(db, null, null, parallel, users, day, default);
        await SalesTaskPlanningService.SaveToDatabaseAsync(db, null, null, parallel with { RoleIds = [sr.Id] }, users, day, default);
        check(true, "Parallel periods for distinct roles are permitted.");
        await using (var scarce = new SalesPlattformDbContext(new DbContextOptionsBuilder<SalesPlattformDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options))
        {
            ((IPlatformTenantDbContext)scarce).SetPlatformTenant(tenant, true);
            var normalMember = Guid.Parse("00000000-0000-0000-0000-000000000001");
            var priorityMember = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff");
            var role = await SalesTaskRoleCatalog.SaveAsync(scarce, null, new("Priority"), default);
            scarce.AddRange(new SalesTaskEmployeeRole { Id = Guid.NewGuid(), TenantId = tenant, MembershipId = priorityMember, RoleId = role.Id },
                new SalesLead { Id = Guid.NewGuid(), TenantId = tenant, Name = "Only available lead", Phone = "123", Status = "open" },
                new SalesRuleDefinition { Id = Guid.NewGuid(), TenantId = tenant, Code = "ONLY", Name = "Only", IsEnabled = true,
                    Version = 1, AutomationMode = TaskRuleEngine.Mode,
                    ParametersJson = JsonSerializer.Serialize(new TaskRuleConfiguration("lead", "acquisition", 50, [[new("phone", "present", "")]])) });
            await scarce.SaveChangesAsync();
            SalesTeamUser[] scarceUsers = [new(normalMember, "normal@test.example"), new(priorityMember, "priority@test.example")];
            await SalesTaskPlanningService.SaveToDatabaseAsync(scarce, normalMember, null,
                new("Normal", [new("ONLY", 1)], [], null, null, null), scarceUsers, day, default);
            await SalesTaskPlanningService.SaveToDatabaseAsync(scarce, null, null,
                new("Priority", [new("ONLY", 1)], [], null, day, day, RoleIds: [role.Id]), scarceUsers, day, default);
            await SalesTaskPlanningService.DistributeToDatabaseAsync(scarce, now, default);
            check((await scarce.SalesTaskAssignments.SingleAsync()).MembershipId == priorityMember,
                "When tasks are scarce, period recipients take precedence over normal recipients regardless of ID ordering.");
        }
        await using var foreign = new SalesPlattformDbContext(options);
        ((IPlatformTenantDbContext)foreign).SetPlatformTenant(Guid.NewGuid(), true);
        check(!await foreign.SalesTaskPlanRoles.AnyAsync() && !await foreign.SalesTaskPriorityStates.AnyAsync(), "Role links and priority application state remain tenant isolated.");
    }
}

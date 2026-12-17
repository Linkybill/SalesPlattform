using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SalesPlattform.Backend.Data;

internal static class GenerationMigrationChecks
{
    internal static async Task Run(SalesPlattformDbContext db, Action<bool, string> check)
    {
        const string migration = "20261128204923_ConfigurableTaskGenerationKeys";
        if (!(await db.Database.GetPendingMigrationsAsync()).Contains(migration)) return;
        await db.GetService<IMigrator>().MigrateAsync("20261128193809_SeparateTaskRuleScopes");
        var id = Guid.NewGuid(); var unknown = Guid.NewGuid(); var tenant = db.CurrentTenantId;
        var now = DateTimeOffset.UtcNow;
        var end = new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero);
        var payload = System.Text.Json.JsonSerializer.Serialize(new { Target = new {
            Id = Guid.NewGuid(), Status = "active", EndAt = end, LastContactAt = (DateTimeOffset?)null,
            PipelineId = (Guid?)null, StageId = (Guid?)null } });
        foreach (var key in new[] { id, unknown })
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO sales_work_items ("Id","TenantId","WorkItemType","Status","Title","WorkItemChainId","RequiresApproval","CreatedAt","UpdatedAt")
                VALUES ({key},{tenant},'custom-task:TEST-HISTORY','completed','Historical task',{key},false,{now},{now})
                """);
        var eventId = Guid.NewGuid();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO sales_work_item_events ("Id","TenantId","WorkItemId","EventType","OccurredAt","DetailsJson")
            VALUES ({eventId},{tenant},{id},'custom-rule-created',{now},CAST({payload} AS jsonb))
            """);
        await db.GetService<IMigrator>().MigrateAsync("20261201150502_PriorityPeriodRoles");
        await CheckAssignmentUpgradeAsync(db, now, check);
        var recovered = await db.SalesWorkItems.SingleAsync(w => w.Id == id);
        check(recovered.HasGenerationSnapshot && recovered.GenerationContractEndAt == end && recovered.GenerationStatus == "active"
            && recovered.Status == "completed", "Migration recovers the original task-case values from the creation event without altering completed history.");
        check(!(await db.SalesWorkItems.SingleAsync(w => w.Id == unknown)).HasGenerationSnapshot,
            "Missing historic evidence remains unknown, not fabricated from current CRM data.");
        // Synthetic fixture only; keep the following lifecycle tests independent.
        db.Remove(recovered); db.Remove(await db.SalesWorkItems.SingleAsync(w => w.Id == unknown));
        await db.SaveChangesAsync();
    }

    private static async Task CheckAssignmentUpgradeAsync(SalesPlattformDbContext db, DateTimeOffset now, Action<bool, string> check)
    {
        var target = Guid.NewGuid();
        var member = Guid.NewGuid();
        var day = DateOnly.FromDateTime(now.UtcDateTime);
        SalesWorkItem Work(string title) => new() { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
            Title = title, Status = "open", WorkItemType = "follow-up", CreatedAt = now, UpdatedAt = now };
        SalesTaskAssignment Assign(SalesWorkItem work, string rule) => new() { Id = Guid.NewGuid(),
            TenantId = db.CurrentTenantId, WorkItemId = work.Id, MembershipId = member, TargetId = target,
            TargetType = "lead", Title = work.Title, TaskType = rule, RuleCode = rule, RuleScope = "acquisition", AssignedOn = day };

        var existingWork = Work("Aufgabe vor Schema-Upgrade");
        var existingAssignment = Assign(existingWork, "UPGRADE-FIRST");
        db.AddRange(existingWork, existingAssignment);
        await db.SaveChangesAsync();

        await db.Database.MigrateAsync();
        var restored = await db.SalesTaskAssignments.AsNoTracking().SingleAsync(a => a.Id == existingAssignment.Id);
        check(restored.WorkItemId == existingWork.Id && restored.MembershipId == member && restored.TargetId == target
            && restored.RuleCode == "UPGRADE-FIRST" && restored.AssignedOn == day
            && await db.SalesWorkItems.AnyAsync(w => w.Id == existingWork.Id && w.Title == existingWork.Title && w.Status == "open"),
            "The existing task and its assignment survive migration from the prior schema.");

        var newWork = Work("Aufgabe nach Schema-Upgrade");
        var newAssignment = Assign(newWork, "UPGRADE-SECOND");
        db.AddRange(newWork, newAssignment);
        await db.SaveChangesAsync();
        check(await db.SalesTaskAssignments.CountAsync(a => a.TargetType == "lead" && a.TargetId == target && a.AssignedOn == day) == 2,
            "The upgraded database accepts a second independent task on the same target and day.");

        db.RemoveRange(existingAssignment, newAssignment, existingWork, newWork);
        await db.SaveChangesAsync();
    }
}

using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Integrations.Abstractions;
using SalesPlattform.Backend.Services;

internal static class CrmImportChecks
{
    internal static async Task Run(SalesPlattformDbContext db, Action<bool, string> check)
    {
        var now = DateTimeOffset.UtcNow;
        var owner = new SalesOwner { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, DisplayName = "CRM owner" };
        var activity = new SalesActivity { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
            ActivityType = "task", Subject = "Imported task", OwnerId = owner.Id, OccurredAt = now };
        var link = new IntegrationEntityLink { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
            ProviderKey = "test", EntityType = CrmEntityTypes.Activity, ExternalId = "task-1",
            InternalEntityType = "activity", InternalEntityId = activity.Id };
        db.AddRange(owner, activity, link);
        await db.SaveChangesAsync();
        var member = Guid.NewGuid();
        OwnershipMapping[] mapping = [new(owner.Id, member, null)];
        await CrmImportedTaskService.ReconcileAsync(db, mapping, now, default);
        await CrmImportedTaskService.ReconcileAsync(db, mapping, now, default);
        var work = await db.SalesWorkItems.SingleAsync();
        var assignment = await db.SalesTaskAssignments.SingleAsync();
        check(work.Origin == "crm" && work.SourceRuleCode is null && work.SourceRuleDefinitionId is null,
            "Unknown CRM tasks have no invented rule provenance; repeated imports create only one task.");
        check(assignment.MembershipId == member && assignment.RuleScope == "crm" && assignment.RuleCode is null,
            "CRM assignment follows the mapped CRM task owner, without a distribution rule.");
        check(SalesTaskPlanningService.AssignmentRuleCode(assignment, null) == CrmImportedTaskService.NavigationCode,
            "Imported tasks have their own navigation category.");
        await CrmImportedTaskService.ReconcileAsync(db, [], now, default);
        check(assignment.MembershipId is null && assignment.AssignmentIssue is not null,
            "Removing the mapping removes the explicit recipient.");
        await CrmImportedTaskService.ReconcileAsync(db, [new(owner.Id, member, null), new(owner.Id, Guid.NewGuid(), null)], now, default);
        check(assignment.MembershipId is null, "Ambiguous mappings never distribute a CRM task to multiple users.");
        activity.Result = "Completed";
        await db.SaveChangesAsync();
        await CrmImportedTaskService.ReconcileAsync(db, mapping, now, default);
        check(work.Status == "completed" && assignment.CrmCompletedAt is not null, "CRM completion updates the imported task.");
        await CrmImportedTaskService.ReconcileAsync(db, [new(owner.Id, Guid.NewGuid(), null)], now, default);
        check(assignment.MembershipId == member, "A subsequent mapping change preserves the completed task's assignee.");
        // Two different CRM tasks can refer to the same customer on the same import day.
        var customerId = Guid.NewGuid();
        db.SalesActivityRelations.Add(new SalesActivityRelation { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
            ActivityId = activity.Id, TargetType = "customer", TargetId = customerId, RelationRole = "primary" });
        var secondActivity = new SalesActivity { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
            ActivityType = "task", Subject = "Second CRM task", OwnerId = owner.Id, OccurredAt = now };
        secondActivity.Relations.Add(new SalesActivityRelation { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
            ActivityId = secondActivity.Id, TargetType = "customer", TargetId = customerId, RelationRole = "primary" });
        db.AddRange(secondActivity, new IntegrationEntityLink { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
            ProviderKey = "test", EntityType = CrmEntityTypes.Activity, ExternalId = "task-2",
            InternalEntityType = "activity", InternalEntityId = secondActivity.Id });
        await db.SaveChangesAsync();
        await CrmImportedTaskService.ReconcileAsync(db, mapping, now, default);
        await CrmImportedTaskService.ReconcileAsync(db, mapping, now, default);
        check(await db.SalesTaskAssignments.CountAsync(a => a.TargetId == customerId) == 2,
            "Distinct CRM tasks for the same target/day import without conflict and remain idempotent.");
        var filter = new SalesRuleDefinition { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
            Code = "USR-preserved", Name = "Contact customer", AutomationMode = TaskRuleEngine.Mode };
        var config = new TaskRuleConfiguration("customer", "follow-up", "Contact", 50,
            [[new("lastContact", "missing", "")]]) { SchemaVersion = 2 };
        var target = new TaskRuleGraph.Row("customer", customerId, []);
        var importedWorks = await db.SalesWorkItems.Include(w => w.Relations).ToArrayAsync();
        check(TaskRuleGraphEngine.Available(filter, config, [target], importedWorks).Length == 1,
            "Unrelated CRM tasks do not reserve the target against rule-based generation.");
        work.Origin = "rule";
        work.SourceRuleCode = "USR-preserved";
        work.SourceRuleDefinitionId = Guid.NewGuid();
        work.SourceRuleVersion = 7;
        await db.SaveChangesAsync();
        await CrmImportedTaskService.ReconcileAsync(db, mapping, now, default);
        check(work.SourceRuleCode == "USR-preserved" && work.SourceRuleVersion == 7,
            "Known outbound task links preserve their original rule on reimport.");
        check(TaskRuleGraphEngine.Available(filter, config, [target], [work]).Length == 0,
            "A previously generated task of the same filter still prevents duplicate generation.");
    }
}

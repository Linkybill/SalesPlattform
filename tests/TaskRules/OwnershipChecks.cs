using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Services;

internal static class OwnershipChecks
{
    internal static async Task Run(SalesPlattformDbContext db, Guid pipeline, Guid stage, Action<bool, string> check)
    {
        var tenant = db.CurrentTenantId;
        var now = DateTimeOffset.UtcNow;
        var first = Guid.NewGuid(); var second = Guid.NewGuid(); var representative = Guid.NewGuid();
        var owner = new SalesOwner { Id = Guid.NewGuid(), TenantId = tenant, DisplayName = "Verantwortlicher" };
        var nextOwner = new SalesOwner { Id = Guid.NewGuid(), TenantId = tenant, DisplayName = "Nachfolger" };
        var customer = new SalesCustomer { Id = Guid.NewGuid(), TenantId = tenant, Name = "Bestandskunde", OwnerId = owner.Id };
        var lead = new SalesLead { Id = Guid.NewGuid(), TenantId = tenant, Name = "Ansprechpartner", CustomerId = customer.Id };
        db.AddRange(owner, nextOwner, customer, lead);
        db.AddRange(new SalesDeal { Id = Guid.NewGuid(), TenantId = tenant, Name = "Gewonnen", CustomerId = customer.Id,
            PipelineId = pipeline, PipelineStageId = stage, Status = "won" },
            new SalesDeal { Id = Guid.NewGuid(), TenantId = tenant, Name = "Offener Zusatzdeal", CustomerId = customer.Id,
                PipelineId = pipeline, PipelineStageId = stage, Status = "open" });
        SalesTaskAssignment Add(string targetType, Guid target, bool completed = false)
        {
            var work = new SalesWorkItem { Id = Guid.NewGuid(), TenantId = tenant, WorkItemType = "call-follow-up",
                Title = "Kundenkontakt", Status = "open", WorkItemChainId = Guid.NewGuid() };
            var task = new SalesTaskAssignment { Id = Guid.NewGuid(), TenantId = tenant, MembershipId = first,
                PlanId = Guid.NewGuid(), WorkItemId = work.Id, TargetType = targetType, TargetId = target,
                TaskType = "follow-up", Title = work.Title, AssignedOn = DateOnly.FromDateTime(now.UtcDateTime),
                CrmCompletedAt = completed ? now : null };
            db.AddRange(work, task); return task;
        }
        var open = Add("customer", customer.Id);
        var contact = Add("lead", lead.Id);
        var completed = Add("customer", customer.Id, true); completed.AssignedOn = completed.AssignedOn.AddDays(-1);
        var crmCompleted = Add("customer", customer.Id); crmCompleted.AssignedOn = crmCompleted.AssignedOn.AddDays(-2);
        var activity = new SalesActivity { Id = Guid.NewGuid(), TenantId = tenant, ActivityType = "task", Result = "completed", OccurredAt = now };
        db.Add(activity);
        db.Add(new IntegrationEntityLink { Id = Guid.NewGuid(), TenantId = tenant, ProviderKey = "test", EntityType = "activity",
            ExternalId = Guid.NewGuid().ToString(), InternalEntityType = "activity", InternalEntityId = activity.Id,
            WorkItemId = crmCompleted.WorkItemId, LastSeenAt = now });
        var acquisitionLead = new SalesLead { Id = Guid.NewGuid(), TenantId = tenant, Name = "Neukontakt" };
        db.Add(acquisitionLead);
        var acquisition = Add("lead", acquisitionLead.Id);
        await db.SaveChangesAsync();
        OwnershipMapping[] maps = [new(owner.Id, second, "primary")];
        await CustomerOwnershipService.ReconcileAsync(db, maps, now, default);
        check(open.MembershipId == second && contact.MembershipId == second && open.CustomerId == customer.Id,
            "Won deal at customer level routes both customer and lead tasks, despite another open deal.");
        check(completed.MembershipId == first && completed.CustomerId == null && acquisition.MembershipId == first,
            "Completed history and acquisition assignments remain unchanged.");
        check(crmCompleted.MembershipId == first && crmCompleted.CustomerId == null,
            "An imported completed CRM task is protected before assignment completion projection catches up.");
        var auditCount = await db.SalesWorkItemEvents.CountAsync(e => e.WorkItemId == open.WorkItemId);
        await CustomerOwnershipService.ReconcileAsync(db, maps, now, default);
        check(await db.SalesWorkItemEvents.CountAsync(e => e.WorkItemId == open.WorkItemId) == auditCount,
            "Idempotent reconciliation does not duplicate assignment audit.");
        await CustomerOwnershipService.ReconcileAsync(db, [new(owner.Id, second, "primary")], now, default);
        check(open.MembershipId == second && await db.SalesWorkItemEvents.CountAsync(e => e.WorkItemId == open.WorkItemId) == auditCount,
            "Removing a representative does not move the persisted assignment.");
        await CustomerOwnershipService.ReconcileAsync(db, [new(owner.Id, second, "primary"), new(owner.Id, first, "primary")], now, default);
        check(open.MembershipId == null && open.AssignmentIssue != null, "Ambiguous primary mapping becomes an explicit unresolved task.");
        await CustomerOwnershipService.ReconcileAsync(db, [new(owner.Id, second, "primary"), new(owner.Id, representative, "representative")], now, default);
        check(open.MembershipId == null && open.AssignmentIssue!.Contains("mehrfach"), "Legacy primary plus representative mappings are also rejected as a conflict.");
        await CustomerOwnershipService.ReconcileAsync(db, [new(owner.Id, representative, "representative")], now, default);
        check(open.MembershipId == representative, "A unique verified mapping is the task recipient, including a legacy representative mapping.");
        await CustomerOwnershipService.ReconcileAsync(db, [new(owner.Id, null, "primary")], now, default);
        check(open.MembershipId == null, "Unverified legacy membership cannot receive a task.");
        var stateBefore = await db.SalesOwnershipReconciliations.AsNoTracking().SingleAsync();
        customer.OwnerId = nextOwner.Id; await db.SaveChangesAsync();
        var stateAfter = await db.SalesOwnershipReconciliations.AsNoTracking().SingleAsync();
        check(stateAfter.Revision != stateBefore.Revision, "CRM owner change durably signals the shared job.");
        await CustomerOwnershipService.ReconcileAsync(db, [new(nextOwner.Id, first, "primary")], now, default);
        check(open.MembershipId == first && open.AssignmentOwnerId == nextOwner.Id && open.AssignmentIssue == null,
            "CRM customer owner change repairs unresolved assignments to the mapped primary.");
        nextOwner.IsActive = false; await db.SaveChangesAsync();
        await CustomerOwnershipService.ReconcileAsync(db, [new(nextOwner.Id, first, "primary")], now, default);
        check(open.MembershipId == null && open.AssignmentIssue!.Contains("inaktiv"), "Inactive CRM owners cannot retain active assignments.");
        check(await db.SalesTaskAssignments.CountAsync(a => a.WorkItemId == open.WorkItemId) == 1,
            "Ownership changes and representatives do not duplicate tasks.");
        var audit = await db.SalesWorkItemEvents.FirstAsync(e => e.WorkItemId == open.WorkItemId);
        check(audit.DetailsJson!.Contains("previousMembershipId") && audit.DetailsJson.Contains("reason"),
            "Audit records previous/new assignment and reason.");
        var revision = (await db.SalesOwnershipReconciliations.AsNoTracking().SingleAsync()).Revision;
        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
            customer.OwnerId = owner.Id; await db.SaveChangesAsync();
            await transaction.RollbackAsync();
        }
        check((await db.SalesOwnershipReconciliations.AsNoTracking().SingleAsync()).Revision == revision,
            "Rolling back a CRM change also rolls back its wake-up signal.");
    }
}

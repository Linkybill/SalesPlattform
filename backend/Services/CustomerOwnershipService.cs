using System.Security.Claims;
using System.Text.Json;
using IdentityPlatform.Shared.Database;
using IdentityPlatform.Shared.Jobs;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Authorization;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Integrations.Abstractions;

namespace SalesPlattform.Backend.Services;

internal sealed record OwnershipMapping(Guid OwnerId, Guid? MembershipId, string? Role);

public sealed class CustomerOwnershipService(PlatformTenantDbContextFactory<SalesPlattformDbContext> factory,
    OwnerMappingService mappings, TenantAdminAccessService authorization)
{
    public const string JobKey = "customer-task-ownership";

    // Durable wake-up; the shared job worker picks it up on its next scheduled run.
    internal static async Task RequestAsync(SalesPlattformDbContext db, CancellationToken ct)
    {
        if (!db.Database.IsNpgsql()) return;
        var tenant = db.CurrentTenantId;
        var revision = Guid.NewGuid();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO sales_ownership_reconciliation ("Id", "TenantId", "Revision")
            VALUES ({tenant}, {tenant}, {revision})
            ON CONFLICT ("TenantId") DO UPDATE SET "Revision" = EXCLUDED."Revision"
            """, ct);
    }

    public async Task<int> RunAsync(bool force, CancellationToken ct)
    {
        await using var session = await factory.OpenAsync(ct);
        var db = session.Context;
        await using var transaction = await SalesTaskPlanningService.LockAsync(db, ct);
        var state = await db.SalesOwnershipReconciliations.AsNoTracking().SingleOrDefaultAsync(ct);
        var now = DateTimeOffset.UtcNow;
        if (!force && state is not null && state.CompletedRevision == state.Revision && state.CheckedAt > now.AddHours(-1))
            return 0;
        if (state is null)
        {
            await RequestAsync(db, ct);
            state = await db.SalesOwnershipReconciliations.AsNoTracking().SingleAsync(ct);
        }
        var routing = await mappings.RoutingAsync(db.CurrentTenantId, ct);
        var changed = await ReconcileAsync(db, routing, now, ct);
        await TaskRuleEngine.MaterializeAsync(db, now, ct);
        await SalesTaskPlanningService.GenerateCustomerTasksAsync(db, now, ct);
        changed += await ReconcileAsync(db, routing, now, ct);
        // An import can request another pass during this run. Never acknowledge its newer revision.
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE sales_ownership_reconciliation SET "CompletedRevision" = {state.Revision}, "CheckedAt" = {now}
            WHERE "TenantId" = {db.CurrentTenantId}
            """, ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return changed;
    }

    private static async Task ReconcileInternalAsync(SalesPlattformDbContext db, OwnershipMapping[] mappings, DateTimeOffset now, CancellationToken ct)
    {
        var definitions = (await db.SalesRuleDefinitions.Where(r => r.AutomationMode == TaskRuleEngine.Mode).ToArrayAsync(ct))
            .Where(r => TaskRuleEngine.RoutesDirectlyToOwner(TaskRuleEngine.Read(r).Source)).Select(r => r.Code).ToArray();
        var works = await db.SalesWorkItems.Include(w => w.Relations).Where(w => definitions.Contains(w.SourceRuleCode!)
            && (w.Status == "open" || w.Status == "scheduled" || w.Status == "snoozed")).ToArrayAsync(ct);
        var ids = works.Select(w => w.Id).ToArray();
        var assignments = await db.SalesTaskAssignments.Where(a => ids.Contains(a.WorkItemId)).ToDictionaryAsync(a => a.WorkItemId, ct);
        var activeOwners = await db.SalesOwners.Where(o => o.IsActive && o.SourceDeletedAt == null).Select(o => o.Id).ToHashSetAsync(ct);
        foreach (var work in works)
        {
            var target = work.Relations.FirstOrDefault(r => r.RelationRole == "primary");
            if (target is null) continue;
            if (!assignments.TryGetValue(work.Id, out var assignment)) {
                assignment = new SalesTaskAssignment { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, WorkItemId = work.Id,
                    TargetType = target.TargetType, TargetId = target.TargetId, TaskType = work.SourceRuleCode!, RuleCode = work.SourceRuleCode,
                    RuleScope = "internal", Title = work.Title, AssignedOn = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(now, "Europe/Berlin").DateTime) };
                db.SalesTaskAssignments.Add(assignment);
            }
            var matches = mappings.Where(m => m.OwnerId == work.OwnerId).ToArray();
            var recipient = work.OwnerId is Guid owner && activeOwners.Contains(owner) && matches.Length == 1
                && matches[0].MembershipId is Guid member && member != Guid.Empty ? (Guid?)member : null;
            assignment.MembershipId = recipient;
            assignment.AssignmentOwnerId = work.OwnerId;
            assignment.AssignmentIssue = recipient is null ? "Eindeutige CRM-Benutzerzuordnung für interne Prüfaufgabe fehlt" : null;
        }
        await db.SaveChangesAsync(ct);
    }

    internal static async Task<int> ReconcileAsync(SalesPlattformDbContext db, OwnershipMapping[] mappings,
        DateTimeOffset now, CancellationToken ct)
    {
        await CrmImportedTaskService.ReconcileAsync(db, mappings, now, ct);
        await ReconcileInternalAsync(db, mappings, now, ct);
        var assignments = await (from a in db.SalesTaskAssignments
            join w in db.SalesWorkItems on a.WorkItemId equals w.Id
            where a.RuleScope != "internal" && a.RuleScope != "crm" && a.CrmCompletedAt == null && w.CompletedAt == null && w.DismissedAt == null
                && (w.Status == "open" || w.Status == "scheduled" || w.Status == "snoozed")
                && (w.Origin == "rule" || !(from link in db.IntegrationEntityLinks
                     join activity in db.SalesActivities on link.InternalEntityId equals activity.Id
                     where link.WorkItemId == w.Id && link.EntityType == CrmEntityTypes.Activity && link.SourceDeletedAt == null
                        && activity.ActivityType == "task" && activity.SourceDeletedAt == null && activity.Result != null
                        && CrmTaskStatus.CompletedValues.Contains(activity.Result.Trim().ToLower())
                     select link.Id).Any())
            select a).ToArrayAsync(ct);
        var ids = assignments.Select(a => a.TargetId).Distinct().ToArray();
        var targets = await db.SalesLeads.Where(x => ids.Contains(x.Id)).Select(x => new { Type = "lead", x.Id, x.CustomerId })
            .Concat(db.SalesDeals.Where(x => ids.Contains(x.Id)).Select(x => new { Type = "deal", x.Id, x.CustomerId }))
            .Concat(db.SalesContracts.Where(x => ids.Contains(x.Id)).Select(x => new { Type = "contract", x.Id, CustomerId = (Guid?)x.CustomerId }))
            .Concat(db.SalesOffers.Where(x => ids.Contains(x.Id)).Select(x => new { Type = "offer", x.Id, x.CustomerId }))
            .Concat(db.SalesOrders.Where(x => ids.Contains(x.Id)).Select(x => new { Type = "order", x.Id, x.CustomerId }))
            .Concat(db.SalesInvoices.Where(x => ids.Contains(x.Id)).Select(x => new { Type = "invoice", x.Id, x.CustomerId }))
            .Concat(db.SalesServiceCases.Where(x => ids.Contains(x.Id)).Select(x => new { Type = "service-case", x.Id, x.CustomerId }))
            .ToDictionaryAsync(x => (x.Type, x.Id), x => x.CustomerId, ct);
        var customers = await db.SalesCustomers.AsNoTracking().ToDictionaryAsync(c => c.Id, ct);
        var won = await db.SalesDeals.Where(d => d.Status == "won" && d.SourceDeletedAt == null && d.CustomerId != null)
            .Select(d => d.CustomerId!.Value).Distinct().ToArrayAsync(ct);
        var wonIds = won.ToHashSet();
        var activeOwners = (await db.SalesOwners.Where(o => o.IsActive && o.SourceDeletedAt == null)
            .Select(o => o.Id).ToArrayAsync(ct)).ToHashSet();
        var changed = 0;
        foreach (var assignment in assignments)
        {
            var customerId = assignment.TargetType == "customer" ? assignment.TargetId
                : targets.GetValueOrDefault((assignment.TargetType, assignment.TargetId));
            // Once owner-routed, a missing/invalid target must enter clarification, not the acquisition pool.
            customerId ??= assignment.CustomerId;
            var customer = customerId is Guid id ? customers.GetValueOrDefault(id) : null;
            var isCustomer = customerId is Guid currentCustomerId && wonIds.Contains(currentCustomerId);
            if (assignment.RuleScope is "customer" or "acquisition" && isCustomer != (assignment.RuleScope == "customer"))
            {
                var work = await db.SalesWorkItems.SingleAsync(w => w.Id == assignment.WorkItemId, ct);
                if (work.Origin == "rule") continue; // Only the generating rule ends a rule-owned case.
                work.Status = "resolved";
                work.ClosureReason = "task-rule-customer-scope-changed";
                work.UpdatedAt = now;
                db.SalesWorkItemEvents.Add(new SalesWorkItemEvent { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
                    WorkItemId = work.Id, EventType = "rule-scope-changed", OccurredAt = now,
                    ActorSubject = "system:customer-task-ownership", DetailsJson = JsonSerializer.Serialize(new { assignment.RuleScope, isCustomer }) });
                changed++;
                continue;
            }
            if (assignment.CustomerId is null && !isCustomer) continue;
            var ownerId = customer?.OwnerId;
            var ownerMappings = mappings.Where(m => m.OwnerId == ownerId).ToArray();
            var primaries = ownerMappings.Length == 1 ? ownerMappings : [];
            var recipient = primaries.Length == 1 && primaries[0].MembershipId != Guid.Empty ? primaries[0].MembershipId : null;
            var issue = customer is null || !customer.IsActive || customer.SourceDeletedAt != null ? "Kunde fehlt oder ist inaktiv"
                : !wonIds.Contains(customer.Id) ? "Kein gewonnener Deal mehr vorhanden"
                : ownerId is null || !activeOwners.Contains(ownerId.Value) ? "CRM-Kundenbesitzer fehlt oder ist inaktiv"
                : ownerMappings.Length > 1 ? "CRM-Benutzer ist mehrfach zugeordnet – Zuordnungen bereinigen"
                : recipient is null ? "Eindeutige verantwortliche Plattform-Zuordnung fehlt" : null;
            if (issue is not null) recipient = null;
            if (assignment.CustomerId == customerId && assignment.AssignmentOwnerId == ownerId
                && assignment.MembershipId == recipient && assignment.AssignmentIssue == issue) continue;
            db.SalesWorkItemEvents.Add(new SalesWorkItemEvent { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
                WorkItemId = assignment.WorkItemId, EventType = "customer-ownership-assigned", OccurredAt = now,
                ActorSubject = "system:customer-task-ownership", DetailsJson = JsonSerializer.Serialize(new {
                    previousMembershipId = assignment.MembershipId, membershipId = recipient,
                    previousOwnerId = assignment.AssignmentOwnerId, ownerId, customerId,
                    reason = issue ?? "Aktuelle CRM-Kundenverantwortung und primäres Mapping" }) });
            assignment.CustomerId = customerId;
            assignment.AssignmentOwnerId = ownerId;
            assignment.MembershipId = recipient;
            assignment.AssignmentIssue = issue;
            changed++;
        }
        await db.SaveChangesAsync(ct);
        return changed;
    }

    public async Task<object> IssuesAsync(ClaimsPrincipal user, CancellationToken ct)
    {
        if (!await authorization.IsCurrentTenantAdminAsync(user, ct)) throw new UnauthorizedAccessException();
        await using var session = await factory.OpenReadOnlyAsync(ct);
        var db = session.Context;
        return await (from a in db.SalesTaskAssignments.AsNoTracking()
            join w in db.SalesWorkItems on a.WorkItemId equals w.Id
            where a.AssignmentIssue != null && a.CrmCompletedAt == null
                && (w.Status == "open" || w.Status == "scheduled" || w.Status == "snoozed")
            orderby a.Title, a.Id
            select new { a.Id, a.Title, a.CustomerId, a.AssignmentOwnerId, a.AssignmentIssue }).ToArrayAsync(ct);
    }
}

public sealed class CustomerOwnershipJob(CustomerOwnershipService service) : IPlatformJob
{
    public async Task<PlatformJobResult> ExecuteAsync(PlatformJobExecutionContext context, CancellationToken cancellationToken)
        => PlatformJobResult.Success($"{await service.RunAsync(context.Trigger == "manual", cancellationToken)} Bestandskunden-Zuweisungen aktualisiert.");
}

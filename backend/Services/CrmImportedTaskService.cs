using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Integrations.Abstractions;

namespace SalesPlattform.Backend.Services;

// Called under the tenant planning lock. CRM tasks never enter quantity distribution.
internal static class CrmImportedTaskService
{
    internal const string NavigationCode = "crm:unruled";
    internal static async Task ReconcileAsync(SalesPlattformDbContext db, OwnershipMapping[] mappings,
        DateTimeOffset now, CancellationToken ct)
    {
        var activities = await db.SalesActivities.Include(a => a.Relations)
            .Where(a => a.ActivityType == "task" && a.SourceDeletedAt == null).ToDictionaryAsync(a => a.Id, ct);
        var links = await db.IntegrationEntityLinks.Where(l => l.EntityType == CrmEntityTypes.Activity && l.SourceDeletedAt == null && l.TaskResetDeletedAt == null).ToArrayAsync(ct);
        var works = await db.SalesWorkItems.Include(w => w.Relations).ToDictionaryAsync(w => w.Id, ct);
        var assignments = await db.SalesTaskAssignments.ToDictionaryAsync(a => a.WorkItemId, ct);
        var activeOwners = (await db.SalesOwners.Where(o => o.IsActive && o.SourceDeletedAt == null).Select(o => o.Id).ToArrayAsync(ct)).ToHashSet();
        foreach (var link in links)
        {
            if (!activities.TryGetValue(link.InternalEntityId, out var activity)) continue;
            SalesWorkItem? work = link.WorkItemId is Guid id ? works.GetValueOrDefault(id) : null;
            // A round-trip of our own exported task retains its original filter and version.
            if (work is not null && work.Origin == "rule") continue;
            if (work is null)
            {
                var workId = Guid.NewGuid();
                work = new SalesWorkItem { Id = workId, TenantId = db.CurrentTenantId, WorkItemChainId = workId,
                    Origin = "crm", WorkItemType = "crm-import", Status = "open", Title = activity.Subject ?? "CRM-Aufgabe",
                    CreatedAt = now, UpdatedAt = now };
                db.SalesWorkItems.Add(work);
                works.Add(work.Id, work);
                link.WorkItemId = work.Id;
                db.SalesWorkItemEvents.Add(new SalesWorkItemEvent { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
                    WorkItemId = work.Id, EventType = "crm-task-imported", OccurredAt = now, ActorSubject = "system:crm-import" });
            }
            work.Title = activity.Subject ?? "CRM-Aufgabe";
            work.Reason = activity.Description;
            work.OwnerId = activity.OwnerId;
            work.DueAt = activity.TaskDueAt;
            var completed = CrmTaskStatus.IsCompleted(activity.Result);
            work.Status = completed ? "completed" : "open";
            work.CompletedAt = completed ? work.CompletedAt ?? activity.SourceModifiedAt ?? now : null;
            if (!completed) work.CompletedBy = null;
            work.UpdatedAt = now;
            var relation = activity.Relations.OrderByDescending(r => r.RelationRole == "primary").ThenBy(r => r.Id).FirstOrDefault();
            var targetType = relation?.TargetType ?? "activity";
            var targetId = relation?.TargetId ?? activity.Id;
            var primary = work.Relations.FirstOrDefault(r => r.RelationRole == "primary");
            if (primary is null)
                db.SalesWorkItemRelations.Add(new SalesWorkItemRelation { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
                    WorkItemId = work.Id, TargetType = targetType, TargetId = targetId, RelationRole = "primary" });
            else { primary.TargetType = targetType; primary.TargetId = targetId; }
            if (!assignments.TryGetValue(work.Id, out var assignment))
            {
                assignment = new SalesTaskAssignment { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
                    WorkItemId = work.Id, TaskType = "crm-import", RuleScope = "crm", Title = work.Title,
                    TargetType = targetType, TargetId = targetId,
                    AssignedOn = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(now, "Europe/Berlin").DateTime) };
                db.SalesTaskAssignments.Add(assignment);
                assignments.Add(work.Id, assignment);
            }
            if (!completed || assignment.MembershipId is null)
            {
                var matches = mappings.Where(m => m.OwnerId == activity.OwnerId).ToArray();
                assignment.MembershipId = activity.OwnerId is Guid owner && activeOwners.Contains(owner) && matches.Length == 1
                    && matches[0].MembershipId is Guid member && member != Guid.Empty ? member : null;
                assignment.AssignmentOwnerId = activity.OwnerId;
                assignment.AssignmentIssue = assignment.MembershipId is null ? "CRM-Aufgabe ohne eindeutige Benutzerzuordnung" : null;
            }
            assignment.Title = work.Title;
            assignment.TargetType = targetType;
            assignment.TargetId = targetId;
            assignment.CrmCompletedAt = work.CompletedAt;
        }
        await db.SaveChangesAsync(ct);
    }
}

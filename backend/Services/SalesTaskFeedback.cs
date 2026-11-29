using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;

namespace SalesPlattform.Backend.Services;

public sealed record SalesTaskFeedback(Guid RequestId, string Action, string Text);

public sealed partial class SalesTaskPlanningService
{
    public async Task FeedbackAsync(Guid assignmentId, SalesTaskFeedback request, ClaimsPrincipal user, CancellationToken ct)
    {
        var member = await directory.CurrentMembershipAsync(user, ct);
        await using var session = await factory.OpenAsync(ct);
        var db = session.Context;
        await using var transaction = await LockAsync(db, ct);
        await CustomerOwnershipService.ReconcileAsync(db, await ownerMappings.RoutingAsync(db.CurrentTenantId, ct), DateTimeOffset.UtcNow, ct);
        await RecordFeedbackAsync(db, assignmentId, member, user.Identity?.Name ?? member.ToString(), request, DateTimeOffset.UtcNow, ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }

    internal static async Task RecordFeedbackAsync(SalesPlattformDbContext db, Guid assignmentId, Guid member,
        string actor, SalesTaskFeedback request, DateTimeOffset now, CancellationToken ct)
    {
        if (request.RequestId == Guid.Empty || request.Action is not ("complete" or "question")
            || string.IsNullOrWhiteSpace(request.Text) || request.Text.Length > 4000)
            throw new ArgumentException("Bitte einen Kommentar oder eine Rückfrage mit höchstens 4.000 Zeichen eingeben.");
        var assignment = await db.SalesTaskAssignments.SingleOrDefaultAsync(a => a.Id == assignmentId, ct)
            ?? throw new KeyNotFoundException();
        if (assignment.MembershipId != member) throw new UnauthorizedAccessException();
        var work = await db.SalesWorkItems.Include(w => w.Relations).SingleAsync(w => w.Id == assignment.WorkItemId, ct);
        if (work.Origin == "rule") throw new ArgumentException("Regelaufgaben werden ausschließlich durch ihre Regel abgeschlossen.");
        var previous = await db.SalesWorkItemEvents.SingleOrDefaultAsync(e => e.Id == request.RequestId, ct);
        if (previous is not null)
        {
            if (previous.WorkItemId != work.Id) throw new ArgumentException("Diese Anfrage wurde bereits verwendet.");
            return;
        }
        if (work.Status is not ("open" or "scheduled" or "snoozed")) throw new ArgumentException("Diese Aufgabe ist bereits geschlossen.");
        var note = $"[{TimeZoneInfo.ConvertTimeBySystemTimeZoneId(now, "Europe/Berlin"):dd.MM.yyyy HH:mm} · {actor}] "
            + (request.Action == "complete" ? "Erledigt: " : "Rückfrage: ") + request.Text.Trim();
        var description = string.IsNullOrWhiteSpace(work.Reason) ? note : work.Reason + "\n\n" + note;
        if (description.Length > 30000) throw new ArgumentException("Die Aufgabenbeschreibung ist zu lang für einen weiteren Vermerk.");
        var link = await db.IntegrationEntityLinks.Where(l => l.WorkItemId == work.Id && l.EntityType == "activity" && l.SourceDeletedAt == null)
            .OrderByDescending(l => l.LastSeenAt).FirstOrDefaultAsync(ct);
        var activity = link is null ? null : await db.SalesActivities.SingleAsync(a => a.Id == link.InternalEntityId, ct);
        if (link is not null && activity is not null && link.LastOutboundTaskProjectionJson is null)
        {
            var owner = await db.IntegrationEntityLinks.Where(l => l.ProviderKey == link.ProviderKey && l.ConnectionKey == link.ConnectionKey
                && l.InternalEntityId == activity.OwnerId && l.InternalEntityType == "owner" && l.SourceDeletedAt == null)
                .Select(l => l.ExternalId).FirstOrDefaultAsync(ct);
            var relation = work.Relations.FirstOrDefault(r => r.RelationRole == "primary" && r.TargetType != "activity");
            var target = relation is null ? null : await db.IntegrationEntityLinks.Where(l => l.ProviderKey == link.ProviderKey
                && l.ConnectionKey == link.ConnectionKey && l.InternalEntityType == relation.TargetType && l.InternalEntityId == relation.TargetId
                && l.SourceDeletedAt == null).Select(l => l.ExternalId).FirstOrDefaultAsync(ct);
            link.LastOutboundTaskProjectionJson = JsonSerializer.Serialize(new CrmTaskProjection(activity.Subject ?? work.Title,
                activity.Description, CrmTaskFields.Id(owner), relation?.TargetType, CrmTaskFields.Id(target)) {
                    Status = activity.Result ?? "Not Started", DueDate = activity.TaskDueAt?.ToString("yyyy-MM-dd") });
        }
        work.Reason = description;
        work.UpdatedAt = now;
        if (activity is not null) activity.Description = description;
        if (request.Action == "complete")
        {
            work.Status = "completed"; work.CompletedAt = now; work.CompletedBy = actor;
            assignment.CrmCompletedAt = now;
            if (activity is not null) activity.Result = "Completed";
        }
        db.SalesWorkItemEvents.Add(new SalesWorkItemEvent { Id = request.RequestId, TenantId = db.CurrentTenantId,
            WorkItemId = work.Id, EventType = request.Action == "complete" ? "task-feedback-completed" : "task-question",
            ActorSubject = actor, OccurredAt = now, DetailsJson = JsonSerializer.Serialize(new { request.Action, Text = request.Text.Trim(), member }) });
        await db.SaveChangesAsync(ct);
    }
}

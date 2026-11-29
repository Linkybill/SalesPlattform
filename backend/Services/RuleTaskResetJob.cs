using System.Text.Json;
using IdentityPlatform.Shared.Database;
using IdentityPlatform.Shared.Jobs;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Integrations;

namespace SalesPlattform.Backend.Services;

/// <summary>Manual admin job, serialized with CRM imports, hooks, exports and generation.</summary>
public sealed class RuleTaskResetJob(PlatformTenantDbContextFactory<SalesPlattformDbContext> factory,
    CrmAdapterRegistry adapters, ILogger<RuleTaskResetJob> logger) : IPlatformJob
{
    public async Task<PlatformJobResult> ExecuteAsync(PlatformJobExecutionContext context, CancellationToken cancellationToken)
    {
        Guid[] ids;
        await using (var session = await factory.OpenAsync(cancellationToken))
            ids = await session.Context.SalesWorkItems.Where(w => w.TenantId == context.TenantId && w.Origin == "rule")
                .OrderBy(w => w.Id).Select(w => w.Id).ToArrayAsync(cancellationToken);
        await context.Progress.ReportAsync(new PlatformJobProgress(Step: "reset",
            Message: $"{ids.Length} regelbasierte Aufgaben werden zurückgesetzt.", ItemsTotal: ids.Length), cancellationToken);
        var deleted = 0;
        var processed = 0;
        var failures = new List<CrmTaskMirrorFailure>();
        foreach (var id in ids)
        {
            cancellationToken.ThrowIfCancellationRequested();
            // Commit each task separately. A cancelled/restarted run can safely retry remaining tasks.
            await using var session = await factory.OpenAsync(cancellationToken);
            var db = session.Context;
            await using var transaction = await SalesTaskPlanningService.LockAsync(db, cancellationToken);
            try
            {
                var removed = await DeleteOneAsync(db, id, async (link, ct) =>
                    await adapters.Resolve(link.ProviderKey).DeleteTaskAsync(link.ExternalId, ct), cancellationToken);
                if (transaction is not null) await transaction.CommitAsync(cancellationToken);
                if (removed) deleted++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Rule task reset failed for {WorkItemId}", id);
                failures.Add(new(id, ex.Message));
                await context.Logger.WarningAsync($"Aufgabe {id}: {ex.Message}", "reset", cancellationToken: cancellationToken);
            }
            processed++;
            if (processed % 25 == 0 || processed == ids.Length)
                await context.Progress.ReportAsync(new PlatformJobProgress(Step: "reset",
                    Message: $"{deleted} gelöscht, {failures.Count} fehlgeschlagen.",
                    ProgressPercent: 100m * processed / ids.Length, ItemsProcessed: processed,
                    ItemsTotal: ids.Length, ItemsFailed: failures.Count), cancellationToken);
        }
        var details = JsonSerializer.SerializeToElement(new { Selected = ids.Length, Deleted = deleted,
            Failed = failures.Count, Failures = failures.Take(100).ToArray() });
        var message = $"Aufgaben-Reset: {deleted} Regelaufgaben gelöscht, {failures.Count} fehlgeschlagen. Filter bleiben erhalten.";
        return failures.Count == 0 ? PlatformJobResult.Success(message, details)
            : PlatformJobResult.SuccessWithWarnings(message, details);
    }

    internal static async Task<bool> DeleteOneAsync(SalesPlattformDbContext db, Guid id,
        Func<IntegrationEntityLink, CancellationToken, Task> deleteRemote, CancellationToken ct)
    {
        var work = await db.SalesWorkItems.SingleOrDefaultAsync(w => w.Id == id && w.Origin == "rule", ct);
        if (work is null) return false;
        var links = await db.IntegrationEntityLinks.Where(l => l.WorkItemId == id).ToArrayAsync(ct);
        var activityIds = links.Select(l => l.InternalEntityId).ToArray();
        var activities = await db.SalesActivities.Where(a => activityIds.Contains(a.Id)).ToArrayAsync(ct);
        // Validate every link before the first external mutation. Never infer a CRM ID from a title/target.
        if (links.Any(l => l.EntityType != "activity" || l.InternalEntityType != "activity"
            || l.ConnectionKey != "default" || string.IsNullOrWhiteSpace(l.ExternalId)
            || !activities.Any(a => a.Id == l.InternalEntityId && a.ActivityType == "task")))
            throw new InvalidOperationException("Die CRM-Verknüpfung ist nicht eindeutig als Aufgabe löschbar.");
        if (await db.IntegrationEntityLinks.AnyAsync(l => activityIds.Contains(l.InternalEntityId)
            && l.WorkItemId != null && l.WorkItemId != id, ct))
            throw new InvalidOperationException("Eine CRM-Aufgabe ist mit mehreren Sales-Aufgaben verknüpft.");
        foreach (var link in links.Where(l => l.SourceDeletedAt is null && l.TaskResetDeletedAt is null))
            await deleteRemote(link, ct);

        var now = DateTimeOffset.UtcNow;
        foreach (var link in links)
        {
            link.TaskResetDeletedAt = now;
            link.SourceDeletedAt ??= now;
            link.WorkItemId = null;
            link.LastOutboundTaskProjectionJson = null;
        }
        foreach (var activity in activities) activity.SourceDeletedAt ??= now;
        db.SalesTaskAssignments.RemoveRange(await db.SalesTaskAssignments.Where(a => a.WorkItemId == id).ToArrayAsync(ct));
        db.SalesNotifications.RemoveRange(await db.SalesNotifications.Where(a => a.WorkItemId == id).ToArrayAsync(ct));
        db.SalesRuleEvaluations.RemoveRange(await db.SalesRuleEvaluations.Where(a => a.WorkItemId == id).ToArrayAsync(ct));
        db.SalesWorkItemRelations.RemoveRange(await db.SalesWorkItemRelations.Where(a => a.WorkItemId == id).ToArrayAsync(ct));
        db.SalesWorkItemEvents.RemoveRange(await db.SalesWorkItemEvents.Where(a => a.WorkItemId == id).ToArrayAsync(ct));
        db.SalesWorkItems.Remove(work);
        await db.SaveChangesAsync(ct);
        return true;
    }
}

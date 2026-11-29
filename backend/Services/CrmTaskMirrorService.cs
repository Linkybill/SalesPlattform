using IdentityPlatform.Shared.Database;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Integrations.Abstractions;
using SalesPlattform.Backend.Integrations;

namespace SalesPlattform.Backend.Services;

public sealed record CrmTaskMirrorFailure(Guid WorkItemId, string Message);

public sealed record CrmTaskMirrorDecision(
    Guid WorkItemId,
    string Subject,
    string Action,
    string? ExternalId,
    string? Message);

public sealed record CrmTaskMirrorResult(
    int ActiveItems,
    int Created,
    int Updated,
    int Unchanged,
    int BaselineEstablished,
    int Failed,
    int Skipped,
    IReadOnlyCollection<CrmTaskMirrorFailure> Failures,
    IReadOnlyCollection<CrmTaskMirrorDecision> Decisions)
{
    public bool HasWarnings => Failed > 0 || Skipped > 0;
}

public sealed record CrmTaskProjection(
    string Subject,
    string? Description,
    string? OwnerExternalId,
    string? TargetEntityType,
    string? TargetExternalId)
{
    public bool? Completed { get; init; }
    public string? Status { get; init; }
    public string? DueDate { get; init; }
}

/// <summary>
/// Mirrors active Sales work-item occurrences as CRM Tasks. The CRM RemoteId
/// belongs to one occurrence only; a replacement occurrence gets a new link.
/// </summary>
public sealed class CrmTaskMirrorService(
    PlatformTenantDbContextFactory<SalesPlattformDbContext> dbFactory,
    CrmAdapterRegistry adapters,
    ILogger<CrmTaskMirrorService> logger)
{
    internal static bool HasValidOwner(Guid? localOwnerId, string? externalId, IReadOnlySet<string> activeIds)
        => externalId is null ? localOwnerId is null : activeIds.Contains(externalId);

    private static readonly string[] ActiveStatuses = ["open", "scheduled", "snoozed"];

    public async Task<CrmTaskMirrorResult> EnsureActiveTasksAsync(
        Guid tenantId,
        string? providerKey = null,
        string connectionKey = "default",
        CancellationToken cancellationToken = default,
        IReadOnlySet<string>? activeOwnerIds = null)
    {
        var adapter = providerKey is null
            ? await adapters.ResolveCurrentAsync(cancellationToken)
            : adapters.Resolve(providerKey);
        await using var session = await dbFactory.OpenAsync(cancellationToken);
        var db = session.Context;
        var now = DateTimeOffset.UtcNow;
        var items = await db.SalesWorkItems
            .Include(item => item.Relations)
            .Where(item => item.TenantId == tenantId
                && (ActiveStatuses.Contains(item.Status) || item.Status == "completed" || item.Status == "resolved"))
            .Where(item => item.Origin == "rule" || !item.Relations.Any(relation => relation.TargetType == CrmEntityTypes.Lead &&
                db.SalesLeads.Any(lead => lead.TenantId == tenantId && lead.Id == relation.TargetId &&
                    (!lead.IsActive || lead.SourceDeletedAt != null))))
            .OrderBy(item => item.CreatedAt)
            .ToArrayAsync(cancellationToken);
        if (items.Length == 0)
            return new CrmTaskMirrorResult(0, 0, 0, 0, 0, 0, 0, [], []);

        var timeZone = await ResolveTenantTimeZoneAsync(db, cancellationToken);
        var workItemIds = items.Select(item => item.Id).ToArray();
        var existingLinks = (await db.IntegrationEntityLinks
            .Where(link => link.TenantId == tenantId
                && link.ProviderKey == adapter.ProviderKey
                && link.ConnectionKey == connectionKey
                && link.EntityType == CrmEntityTypes.Activity
                && link.WorkItemId.HasValue
                && workItemIds.Contains(link.WorkItemId.Value)
                && link.SourceDeletedAt == null)
            .ToArrayAsync(cancellationToken))
            .GroupBy(link => link.WorkItemId!.Value)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(link => link.LastSeenAt).First());
        var activityIds = existingLinks.Values.Select(l => l.InternalEntityId).ToArray();
        var activities = await db.SalesActivities.Where(a => activityIds.Contains(a.Id)).ToDictionaryAsync(a => a.Id, cancellationToken);
        var createdCount = 0;
        var updatedCount = 0;
        var unchangedCount = 0;
        var baselineEstablishedCount = 0;
        var failedCount = 0;
        var skippedCount = 0;
        var outboundStateChanged = false;
        var failures = new List<CrmTaskMirrorFailure>();
        var decisions = new List<CrmTaskMirrorDecision>(items.Length);

        foreach (var item in items)
        {
            // A case that ended before its first export does not need a new CRM task.
            if (item.Status == "resolved" && !existingLinks.ContainsKey(item.Id)) continue;
            if (item.Origin == "crm" && !existingLinks.ContainsKey(item.Id)) continue;
            var relation = item.Relations.FirstOrDefault(candidate => candidate.RelationRole == "primary")
                ?? item.Relations.FirstOrDefault();
            if (item.Origin != "rule" && relation?.TargetType == "activity") relation = null;
            var targetLink = relation is null
                ? null
                : await db.IntegrationEntityLinks
                    .AsNoTracking()
                    .Where(link => link.TenantId == tenantId
                        && link.ProviderKey == adapter.ProviderKey
                        && link.ConnectionKey == connectionKey
                        && link.InternalEntityType == relation.TargetType
                        && link.InternalEntityId == relation.TargetId
                        && link.SourceDeletedAt == null)
                    .OrderByDescending(link => link.LastSeenAt)
                    .FirstOrDefaultAsync(cancellationToken);
            var ownerExternalId = item.OwnerId is null
                ? null
                : await db.IntegrationEntityLinks
                    .AsNoTracking()
                    .Where(link => link.TenantId == tenantId
                        && link.ProviderKey == adapter.ProviderKey
                        && link.ConnectionKey == connectionKey
                        && link.InternalEntityType == CrmEntityTypes.Owner
                        && link.InternalEntityId == item.OwnerId.Value
                        && link.SourceDeletedAt == null)
                    .OrderByDescending(link => link.LastSeenAt)
                    .Select(link => link.ExternalId)
                    .FirstOrDefaultAsync(cancellationToken);

            if (relation is not null && targetLink is null && !existingLinks.ContainsKey(item.Id))
            {
                skippedCount++;
                var message = $"Ziel {relation.TargetType}/{relation.TargetId} besitzt keine aktive CRM-Remote-ID.";
                failures.Add(new CrmTaskMirrorFailure(item.Id, message));
                decisions.Add(new CrmTaskMirrorDecision(
                    item.Id,
                    item.Title,
                    "skipped",
                    null,
                    message));
                logger.LogWarning(
                    "CRM-Aufgabe für Arbeitsvorgang {WorkItemId} wird zurückgestellt, weil {Message}",
                    item.Id,
                    message);
                continue;
            }

            var request = new CrmTaskWriteRequest(
                item.Title,
                item.Origin == "rule" ? null : item.DueAt,
                item.Reason,
                ownerExternalId,
                relation?.TargetType,
                targetLink?.ExternalId) {
                    Completed = item.Origin == "rule" ? item.Status == "resolved" : null,
                    Status = item.Origin == "rule" ? null : existingLinks.TryGetValue(item.Id, out var activityLink)
                        && activities.TryGetValue(activityLink.InternalEntityId, out var importedActivity) ? importedActivity.Result ?? "Not Started"
                        : item.Status == "completed" ? "Completed" : "Not Started" };
            if (item.Origin != "rule" && existingLinks.TryGetValue(item.Id, out var baselineLink)
                && CrmTaskFields.Read(baselineLink.LastOutboundTaskProjectionJson) is { } baseline)
            {
                // An unresolved local lookup is not an employee request to clear the CRM lookup.
                if (item.OwnerId is null) request = request with { OwnerExternalId = baseline.OwnerExternalId };
                if (targetLink is null) request = request with {
                    TargetEntityType = baseline.TargetEntityType, TargetExternalId = baseline.TargetExternalId };
            }
            if (activeOwnerIds is not null && !HasValidOwner(item.OwnerId, request.OwnerExternalId, activeOwnerIds))
            {
                skippedCount++;
                var message = "Der zugeordnete CRM-Verantwortliche fehlt im aktuellen aktiven Benutzerbestand. Bitte die Benutzerzuordnung prüfen.";
                failures.Add(new CrmTaskMirrorFailure(item.Id, message));
                decisions.Add(new CrmTaskMirrorDecision(item.Id, item.Title, "skipped",
                    existingLinks.GetValueOrDefault(item.Id)?.ExternalId, message));
                continue;
            }
            var projection = BuildProjection(request);
            var projectionJson = JsonSerializer.Serialize(projection);

            if (existingLinks.TryGetValue(item.Id, out var existingLink))
            {
                if (existingLink.LastOutboundTaskProjectionJson is null && item.Origin != "rule")
                {
                    // Existing links predate the outbound projection marker.
                    // Their task was already created from the current model;
                    // establish a baseline without causing a one-time write
                    // burst. Future content changes are compared exactly.
                    existingLink.LastOutboundTaskProjectionJson = projectionJson;
                    outboundStateChanged = true;
                    baselineEstablishedCount++;
                    decisions.Add(new CrmTaskMirrorDecision(
                        item.Id,
                        item.Title,
                        "baseline-established",
                        existingLink.ExternalId,
                        "Bestehender CRM-Task wurde als Ausgangsstand übernommen; kein Update gesendet."));
                    continue;
                }

                if (existingLink.LastOutboundTaskProjectionJson is not null && TaskProjectionMatches(existingLink.LastOutboundTaskProjectionJson, projection))
                {
                    unchangedCount++;
                    decisions.Add(new CrmTaskMirrorDecision(
                        item.Id,
                        item.Title,
                        "unchanged",
                        existingLink.ExternalId,
                        "Task-Inhalt unverändert; kein Update gesendet."));
                    continue;
                }

                if (item.Origin != "rule")
                    request = request with { ChangedFields = CrmTaskFields.Changed(CrmTaskFields.Read(existingLink.LastOutboundTaskProjectionJson), projection) };
                try
                {
                    await adapter.UpdateTaskAsync(existingLink.ExternalId, request, cancellationToken);
                    existingLink.LastSeenAt = now;
                    existingLink.LastOutboundTaskProjectionJson = projectionJson;
                    outboundStateChanged = true;
                    updatedCount++;
                    decisions.Add(new CrmTaskMirrorDecision(
                        item.Id,
                        item.Title,
                        "updated",
                        existingLink.ExternalId,
                        "Task-Inhalt geändert; Update gesendet."));
                }
                catch (CrmApiRateLimitException exception)
                {
                    failedCount++;
                    var message = exception.Message;
                    failures.Add(new CrmTaskMirrorFailure(item.Id, message));
                    decisions.Add(new CrmTaskMirrorDecision(
                        item.Id,
                        item.Title,
                        "failed",
                        existingLink.ExternalId,
                        message));
                    logger.LogWarning(
                        exception,
                        "CRM-Aufgaben-Abgleich wegen Zoho-API-Limit nach Arbeitsvorgang {WorkItemId} beendet.",
                        item.Id);
                    break;
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    failedCount++;
                    var message = exception.Message;
                    failures.Add(new CrmTaskMirrorFailure(item.Id, message));
                    decisions.Add(new CrmTaskMirrorDecision(
                        item.Id,
                        item.Title,
                        "failed",
                        existingLink.ExternalId,
                        message));
                    logger.LogError(
                        exception,
                        "CRM-Aufgabe für Arbeitsvorgang {WorkItemId} konnte nicht aktualisiert werden.",
                        item.Id);
                }

                continue;
            }

            request = request with { DueAt = item.Origin == "rule" ? ResolveInitialCrmDueAt(item, now, timeZone) : item.DueAt };
            CrmTaskWriteResult created;
            try
            {
                created = await adapter.CreateTaskAsync(request, cancellationToken);
            }
            catch (CrmApiRateLimitException exception)
            {
                failedCount++;
                var message = exception.Message;
                failures.Add(new CrmTaskMirrorFailure(item.Id, message));
                decisions.Add(new CrmTaskMirrorDecision(
                    item.Id,
                    item.Title,
                    "failed",
                    null,
                    message));
                logger.LogWarning(
                    exception,
                    "CRM-Aufgaben-Abgleich wegen Zoho-API-Limit nach Arbeitsvorgang {WorkItemId} beendet.",
                    item.Id);
                break;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                failedCount++;
                var message = exception.Message;
                failures.Add(new CrmTaskMirrorFailure(item.Id, message));
                decisions.Add(new CrmTaskMirrorDecision(
                    item.Id,
                    item.Title,
                    "failed",
                    null,
                    message));
                logger.LogError(
                    exception,
                    "CRM-Aufgabe für Arbeitsvorgang {WorkItemId} konnte nicht angelegt werden.",
                    item.Id);
                continue;
            }

            var activity = new SalesActivity
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ActivityType = "task",
                Subject = item.Title,
                OccurredAt = request.DueAt ?? now,
                OwnerId = item.OwnerId,
                SourceCreatedAt = now,
                SourceModifiedAt = now,
                LastSeenAt = now
            };
            foreach (var itemRelation in item.Relations)
            {
                activity.Relations.Add(new SalesActivityRelation
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    ActivityId = activity.Id,
                    TargetType = itemRelation.TargetType,
                    TargetId = itemRelation.TargetId,
                    RelationRole = itemRelation.RelationRole
                });
            }

            db.SalesActivities.Add(activity);
            db.IntegrationEntityLinks.Add(new IntegrationEntityLink
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ProviderKey = created.Provider,
                ConnectionKey = created.ConnectionKey,
                EntityType = CrmEntityTypes.Activity,
                ExternalId = created.ExternalId,
                ExternalUrl = created.ExternalUrl,
                InternalEntityType = CrmEntityTypes.Activity,
                InternalEntityId = activity.Id,
                WorkItemId = item.Id,
                LastOutboundTaskProjectionJson = projectionJson,
                LastSeenAt = now
            });
            db.IntegrationRawRecords.Add(new IntegrationRawRecord
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ProviderKey = created.Provider,
                ConnectionKey = created.ConnectionKey,
                EntityType = CrmEntityTypes.Activity,
                ExternalId = created.ExternalId,
                PayloadJson = created.Payload.GetRawText(),
                FirstSeenAt = now,
                LastSeenAt = now,
                SyncedAt = now
            });
            await db.SaveChangesAsync(cancellationToken);
            createdCount++;
            outboundStateChanged = true;
            decisions.Add(new CrmTaskMirrorDecision(
                item.Id,
                item.Title,
                "created",
                created.ExternalId,
                "CRM-Task angelegt."));
        }

        if (outboundStateChanged)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        return new CrmTaskMirrorResult(
            items.Length,
            createdCount,
            updatedCount,
            unchangedCount,
            baselineEstablishedCount,
            failedCount,
            skippedCount,
            failures.Take(10).ToArray(),
            decisions);
    }

    private static bool TaskProjectionMatches(string storedJson, CrmTaskProjection expected)
    {
        // jsonb normalizes whitespace and property order. Text equality would
        // resend every task on every hook batch, generating more incoming hooks.
        // Older projections may contain DueDate, which is ignored on reads.
        try {
            var stored = JsonSerializer.Deserialize<CrmTaskProjection>(storedJson);
            if (stored is not null && expected.Status is null) stored = stored with { DueDate = null };
            return stored == expected;
        }
        catch (JsonException) { return false; }
    }

    private static CrmTaskProjection BuildProjection(CrmTaskWriteRequest request)
        => new(
            request.Subject,
            string.IsNullOrWhiteSpace(request.Description) ? null : request.Description,
            NormalizeExternalId(request.OwnerExternalId),
            NormalizeTargetType(request.TargetEntityType),
            NormalizeExternalId(request.TargetExternalId)) { Completed = request.Completed, Status = request.Status,
                DueDate = request.Status is null ? null : request.DueAt?.ToString("yyyy-MM-dd") };

    private static string? NormalizeTargetType(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToLowerInvariant();

    private static string? NormalizeExternalId(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var trimmed = value.Trim();
        var separator = trimmed.LastIndexOf(':');
        return separator >= 0 && separator < trimmed.Length - 1
            ? trimmed[(separator + 1)..]
            : trimmed;
    }

    private static DateTimeOffset ResolveInitialCrmDueAt(
        SalesWorkItem item,
        DateTimeOffset now,
        TimeZoneInfo timeZone)
    {
        var deferredUntil = item.Status is "scheduled" or "snoozed"
            ? item.AvailableFrom ?? item.SnoozedUntil
            : null;
        if (deferredUntil is not null && deferredUntil > now)
            return deferredUntil.Value;

        var localNow = TimeZoneInfo.ConvertTime(now, timeZone);
        var localToday = DateTime.SpecifyKind(localNow.Date, DateTimeKind.Unspecified);
        return new DateTimeOffset(localToday, localNow.Offset);
    }

    private static async Task<TimeZoneInfo> ResolveTenantTimeZoneAsync(
        SalesPlattformDbContext db,
        CancellationToken cancellationToken)
    {
        var timeZoneId = await db.SalesWorkCalendars
            .AsNoTracking()
            .Where(calendar => calendar.IsDefault && calendar.IsActive)
            .OrderBy(calendar => calendar.Name)
            .Select(calendar => calendar.TimeZone)
            .FirstOrDefaultAsync(cancellationToken)
            ?? "Europe/Berlin";

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc;
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }
}

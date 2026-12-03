using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using IdentityPlatform.Shared.Database;
using IdentityPlatform.Shared.Jobs;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Integrations.Abstractions;
using SalesPlattform.Backend.Integrations.Repositories;
using SalesPlattform.Backend.Services;

namespace SalesPlattform.Backend.Integrations.Zoho;

/// <summary>
/// Zoho-specific implementation of the provider-neutral CRM hook update
/// boundary. One subscription is maintained per relevant Zoho module.
/// </summary>
public sealed class ZohoCrmHookUpdateService(
    PlatformTenantDbContextFactory<SalesPlattformDbContext> dbFactory,
    ZohoCrmAdapter crm,
    ZohoConfigurationService configuration,
    ZohoConnectionStore connections,
    ZohoSchemaCacheService schemaCache,
    ICrmRecordMapper recordMapper,
    ISalesCrmRepositoryFactory repositoryFactory,
    SalesApplicationSettingsService applicationSettings,
    ICrmBusinessChangeProcessor businessChanges,
    ICrmApiUsageRecorder apiUsage,
    ZohoWebhookSettingsService webhookSettings,
    ZohoHookHandoffService handoff,
    ILogger<ZohoCrmHookUpdateService> logger)
    : ICrmHookUpdateService
{
    private const string ConnectionKey = "default";
    private const string ActiveStatus = "active";
    private const string QueuedStatus = "queued";
    private const string FailedStatus = "failed";
    private const string ProcessingStatus = "processing";
    private const string ProcessedStatus = "processed";
    private const int EventBatchSize = 100;
    // Renew before the next daily run, with headroom for scheduling delays.
    private static readonly TimeSpan SubscriptionRenewalLeadTime = TimeSpan.FromHours(36);

    public CrmHookJobRegistration JobRegistration { get; } = new(
        "crm-zoho-hook-update",
        "Zoho-Hooks erneuern",
        "Manuell: Modul-Hooks neu registrieren. Geplant: fällige Hooks erneuern.",
        "0 3 * * *");

    internal static readonly string[] RelevantModules =
    [
        "Users",
        "Leads",
        "Accounts",
        "Deals",
        "Products",
        "Calls",
        "Tasks",
        "Events",
        "Meetings",
        "Appointments",
        "Cases",
        "Quotes",
        "Sales_Orders",
        "Invoices"
    ];

    public string ProviderKey => CrmProviders.Zoho;

    public async Task<CrmHookUpdateResult> ExecuteAsync(
        PlatformJobExecutionContext context,
        CancellationToken cancellationToken = default)
    {
        using var usageScope = apiUsage.BeginScope(
            context.TenantId,
            context.RunId,
            context.RequestedBy ?? "system:platform-job",
            CrmApiUsageOrigins.Job);
        List<(string Module, string Summary, JsonElement Request, JsonElement? Response)> requests = [];
        JsonElement[] RequestDiagnostics() => requests.Select(request =>
            JsonSerializer.SerializeToElement(new
            {
                module = request.Module,
                summary = request.Summary,
                request = request.Request,
                response = request.Response
            })).ToArray();
        try
        {
            var configurationResult = await configuration.ResolveCurrentAsync(cancellationToken);
            var hooksDisabled = string.Equals(
                    configurationResult.ChangeDetectionMode,
                    CrmChangeDetectionModes.CrawlOnly,
                    StringComparison.OrdinalIgnoreCase);
            var connection = hooksDisabled ? null : await connections.GetActiveAsync(cancellationToken);
            var handoffWarnings = await handoff.ResumeAsync(context, cancellationToken,
                hooksDisabled ? "hooks-disabled" : connection is null ? "connection-unavailable" : null);
            if (handoffWarnings is not null)
            {
                foreach (var warning in handoffWarnings)
                    await context.Logger.WarningAsync(warning, "Callback-Übergabe", cancellationToken: cancellationToken);
                if (handoffWarnings.Count == 0)
                    await context.Logger.InfoAsync("Callback-Übergabe bestätigt. Bestehende Channels und Tokens bleiben erhalten; kein Neuaufbau in diesem Lauf.",
                        "Callback-Übergabe", cancellationToken: cancellationToken);
                return new CrmHookUpdateResult(ProviderKey, 0, 0, 0, 0, 0, 0, handoffWarnings)
                { PlacementChangeCompleted = handoffWarnings.Count == 0 && context.Installation?.PlacementChange is not null };
            }

            if (hooksDisabled || connection is null)
            {
                var skipped = hooksDisabled
                    ? "Hooks sind deaktiviert (crm.changeDetectionMode = crawl-only); kein Neuaufbau ausgeführt."
                    : "Keine aktive Zoho-Verbindung; kein Neuaufbau ausgeführt.";
                await context.Logger.InfoAsync(skipped, "CRM-Hooks", cancellationToken: cancellationToken);
                return SkippedResult(context.Trigger, skipped);
            }

            var webhookConfiguration = await webhookSettings.ResolveCurrentAsync(cancellationToken);
            if (webhookConfiguration.BaseUri is not { } webhookBaseUrl)
            {
                var urlError = webhookConfiguration.Error!;
                await context.Logger.WarningAsync(
                    $"Zoho-Hooks nicht registriert: {urlError}",
                    "CRM-Hooks",
                    JsonSerializer.SerializeToElement(new
                    {
                        reason = "webhook-url-not-configured",
                        source = webhookConfiguration.Source
                    }),
                    cancellationToken);
                return new CrmHookUpdateResult(
                    ProviderKey,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    [urlError]);
            }

            var schema = await schemaCache.GetCachedAsync(cancellationToken);
            if (schema is null)
            {
                const string message =
                    "Zoho-Hooks können erst registriert werden, wenn der Job 'Zoho-Schema cachen' einmal erfolgreich gelaufen ist.";
                await context.Logger.WarningAsync(message, "CRM-Hooks", cancellationToken: cancellationToken);
                return new CrmHookUpdateResult(
                    ProviderKey,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    [message]);
            }

            var hookTargets = ResolveHookTargets(schema);
            var availableModules = hookTargets
                .Select(target => target.Module)
                .ToArray();
            var skippedModules = RelevantModules
                .Except(availableModules, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            await context.Logger.InfoAsync(
                $"Zoho-Hooks werden für {availableModules.Length} fachlich relevante Module geprüft.",
                "CRM-Hooks",
                JsonSerializer.SerializeToElement(new
                {
                    modules = availableModules,
                    generatedSignalModules = hookTargets
                        .Where(target => target.UseAllOperations)
                        .Select(target => target.Module)
                        .ToArray(),
                    skippedModules,
                    reason = "module-not-in-local-schema-cache"
                }),
                cancellationToken);

            var now = DateTimeOffset.UtcNow;
            var forceRebuild = IsManualRebuild(context.Trigger);
            var created = 0;
            var renewed = 0;
            var unchanged = 0;
            var warnings = new List<string>();
            if (forceRebuild && availableModules.Length == 0)
                warnings.Add("Keine verfügbaren relevanten Module im Schema-Cache; kein Hook neu registriert.");
            await context.Logger.InfoAsync(forceRebuild
                ? "Manueller Neuaufbau: alle verfügbaren Modul-Hooks erhalten neue Channel-IDs und Tokens."
                : "Geplante Wartung: gültige Hooks außerhalb der Erneuerungsfrist bleiben bestehen.",
                "CRM-Hooks", cancellationToken: cancellationToken);

            // Finish all DELETEs before the first POST, including across modules.
            var preparedTargets = new List<ZohoHookTarget>();
            foreach (var target in hookTargets)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    await using var preparationSession = await dbFactory.OpenAsync(cancellationToken);
                    var preparationDb = preparationSession.Context;
                    var subscription = await preparationDb.IntegrationSubscriptions.SingleOrDefaultAsync(
                        item => item.ProviderKey == ProviderKey && item.ConnectionKey == ConnectionKey
                            && item.Module == target.Module, cancellationToken);
                    var notifyUrl = BuildTenantWebhookUrl(webhookBaseUrl, context.TenantId);
                    if (!forceRebuild && CanKeepSubscription(subscription, notifyUrl,
                            Operations(target.Module, target.UseAllOperations), now))
                    {
                        subscription!.LastCheckedAt = now;
                        await preparationDb.SaveChangesAsync(cancellationToken);
                        unchanged++;
                        continue;
                    }

                    // A previous failed registration may already have a confirmed DELETE.
                    if (subscription is not null && subscription.Status != "disabled")
                    {
                        await crm.EnsureNotificationsDisabledAsync(subscription.ChannelId, target.Module, cancellationToken);
                        subscription.Status = "disabled";
                        subscription.LastCheckedAt = DateTimeOffset.UtcNow;
                        subscription.Error = "Alter Channel deaktiviert; Neuregistrierung steht aus.";
                        await preparationDb.SaveChangesAsync(cancellationToken);
                    }
                    preparedTargets.Add(target);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
                catch (Exception exception)
                {
                    var message = $"Zoho-Hook '{target.Module}': Deaktivierung oder lokales Speichern nicht bestätigt; keine Neuregistrierung für dieses Modul. {ZohoWebhookOverviewService.SafeError(exception.Message)}";
                    warnings.Add(message);
                    await context.Logger.WarningAsync(message, "CRM-Hooks",
                        JsonSerializer.SerializeToElement(new { module = target.Module,
                            stage = "disable", errorType = exception.GetType().Name }), cancellationToken);
                }
            }

            foreach (var target in preparedTargets)
            {
                var module = target.Module;
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    // An unsuccessful save must never remain tracked and get flushed
                    // by another module or by queued-event processing later in the run.
                    await using var moduleSession = await dbFactory.OpenAsync(cancellationToken);
                    var moduleDb = moduleSession.Context;
                    var subscription = await moduleDb.IntegrationSubscriptions.SingleOrDefaultAsync(
                        item => item.ProviderKey == ProviderKey && item.ConnectionKey == ConnectionKey
                            && item.Module == module, cancellationToken);
                    var notifyUrl = BuildTenantWebhookUrl(webhookBaseUrl, context.TenantId);
                    var expectedOperations = Operations(module, target.UseAllOperations);
                    var oldChannelId = subscription?.ChannelId;
                    var token = CreateVerificationToken();
                    string requestedChannelId;
                    do { requestedChannelId = CreateChannelId(); } while (requestedChannelId == oldChannelId);
                    var wasMissing = subscription is null;
                    await context.Logger.InfoAsync($"Neuaufbau des Zoho-Hooks '{module}' beginnt.", "CRM-Hooks",
                        JsonSerializer.SerializeToElement(new { module, oldChannelId, requestedChannelId }), cancellationToken);
                    var outcome = await ZohoHookReplacement.ExecuteAsync(oldChannelId,
                        ct => crm.RegisterNotificationsAsync(
                            webhookBaseUrl,
                            context.TenantId,
                            token,
                            requestedChannelId,
                            module,
                            target.UseAllOperations,
                            forceRebuild ? context.Logger : null,
                            forceRebuild
                                ? (Action<string, JsonElement>)((summary, details) => requests.Add((module, summary, details, null)))
                                : null,
                            forceRebuild
                                ? (Action<string, JsonElement>)((_, details) =>
                                {
                                    var index = requests.FindLastIndex(item => item.Module == module && item.Response is null);
                                    if (index < 0) return;
                                    var item = requests[index];
                                    requests[index] = (item.Module, item.Summary, item.Request,
                                        details.GetProperty("response").Clone());
                                })
                                : null,
                            ct),
                        async (registration, ct) =>
                        {
                            if (subscription is null)
                            {
                                subscription = new IntegrationSubscription
                                {
                                    Id = Guid.NewGuid(), TenantId = context.TenantId,
                                    ProviderKey = ProviderKey, ConnectionKey = ConnectionKey, Module = module,
                                    EventsJson = JsonSerializer.Serialize(expectedOperations),
                                    ChannelId = registration.ChannelId, VerificationTokenHash = HashToken(token),
                                    NotifyUrl = notifyUrl, Status = ActiveStatus
                                };
                                moduleDb.IntegrationSubscriptions.Add(subscription);
                            }
                            else
                            {
                                subscription.EventsJson = JsonSerializer.Serialize(expectedOperations);
                                subscription.ChannelId = registration.ChannelId;
                                subscription.VerificationTokenHash = HashToken(token);
                                subscription.NotifyUrl = notifyUrl;
                                subscription.Status = ActiveStatus;
                            }
                            subscription.ExpiresAt = registration.ExpiresAt;
                            subscription.LastCheckedAt = DateTimeOffset.UtcNow;
                            subscription.LastRenewedAt = subscription.LastCheckedAt;
                            subscription.Error = null;
                            await moduleDb.SaveChangesAsync(ct);
                        }, cancellationToken);
                    if (outcome.Installed)
                    {
                        if (wasMissing) created++; else renewed++;
                        await context.Logger.InfoAsync($"Zoho-Hook für '{module}' ist neu registriert und lokal gespeichert.",
                            "CRM-Hooks", JsonSerializer.SerializeToElement(new
                            {
                                module, channelId = requestedChannelId, expiresAt = subscription!.ExpiresAt,
                                operations = expectedOperations,
                                generatedSignalOnly = target.UseAllOperations
                            }), cancellationToken);
                    }
                    if (outcome.Warning is not null)
                    {
                        var message = $"Zoho-Hook '{module}': {outcome.Warning}";
                        warnings.Add(message);
                        await context.Logger.WarningAsync(message, "CRM-Hooks",
                            JsonSerializer.SerializeToElement(new { module, stage = outcome.Stage,
                                oldChannelId, requestedChannelId, installed = outcome.Installed }), cancellationToken);
                    }
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
                catch (Exception exception)
                {
                    var message = $"Zoho-Hook '{module}': Aktualisierung nicht vollständig abgeschlossen; Jobdetails und Registrierung prüfen.";
                    warnings.Add(message);
                    await context.Logger.WarningAsync(
                        message,
                        "CRM-Hooks",
                        JsonSerializer.SerializeToElement(new { module, errorType = exception.GetType().Name }),
                        cancellationToken);
                }
            }

            return new CrmHookUpdateResult(
                ProviderKey,
                created,
                renewed,
                unchanged,
                0,
                0,
                0,
                warnings)
            {
                ApiRequests = RequestDiagnostics()
            };
        }
        catch (InvalidOperationException exception) when (
            exception.Message.Contains("nicht als CRM-Integration ausgewählt", StringComparison.OrdinalIgnoreCase))
        {
            await context.Logger.InfoAsync(
                "Zoho-Hooks übersprungen: Zoho CRM ist für diesen Mandanten nicht ausgewählt.",
                "CRM-Hooks",
                cancellationToken: cancellationToken);
            return SkippedResult(context.Trigger, "Zoho ist nicht als CRM-Integration ausgewählt; kein Neuaufbau ausgeführt.");
        }
        finally
        {
            await FlushUsageAsync(context);
        }
    }

    public async Task<CrmHookUpdateResult> ProcessEventsAsync(PlatformJobExecutionContext context, CancellationToken cancellationToken = default)
    {
        var empty = new CrmHookUpdateResult(ProviderKey, 0, 0, 0, 0, 0, 0, []);
        await using var session = await dbFactory.OpenAsync(cancellationToken);
        var db = session.Context;
        if (!await PendingEvents(db).AnyAsync(cancellationToken))
            return empty;

        using var usageScope = apiUsage.BeginScope(context.TenantId, context.RunId,
            context.RequestedBy ?? "system:platform-job", CrmApiUsageOrigins.Job);
        try
        {
            var crmConfiguration = await configuration.ResolveCurrentAsync(cancellationToken);
            if (string.Equals(crmConfiguration.ChangeDetectionMode, CrmChangeDetectionModes.CrawlOnly, StringComparison.OrdinalIgnoreCase))
                return empty;
            if (await connections.GetActiveAsync(cancellationToken) is null)
                return empty with { Warnings = ["Wartende Zoho-Hooks wurden zurückgestellt. Es fehlt eine aktive Zoho-Verbindung."] };

            var result = await ProcessQueuedEventsAsync(context, db, cancellationToken);
            return empty with { EventsQueued = result.Queued, EventsProcessed = result.Processed,
                EventsFailed = result.Failed, Warnings = result.Warnings };
        }
        catch (InvalidOperationException exception) when (
            exception.Message.Contains("nicht als CRM-Integration ausgewählt", StringComparison.OrdinalIgnoreCase))
        {
            return empty;
        }
        finally
        {
            await FlushUsageAsync(context);
        }
    }

    private async Task FlushUsageAsync(PlatformJobExecutionContext context)
    {
        var summary = apiUsage.GetPendingSummary();
        await context.Logger.InfoAsync(
            $"CRM-API-Verbrauch des Hook-Jobs: {summary.Requests} Requests, {summary.EstimatedUnits} Einheiten, {summary.FailedRequests} fehlgeschlagen.",
            "API-Verbrauch",
            JsonSerializer.SerializeToElement(summary),
            CancellationToken.None);
        try
        {
            await apiUsage.FlushAsync(CancellationToken.None);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "CRM-API-Verbrauch des Zoho-Hook-Jobs konnte nicht gespeichert werden.");
        }
    }

    private IQueryable<IntegrationWebhookEvent> PendingEvents(SalesPlattformDbContext db) =>
        db.IntegrationWebhookEvents.Where(item => item.ProviderKey == ProviderKey
            && item.ConnectionKey == ConnectionKey
            && (item.Status == QueuedStatus || (item.Status == FailedStatus && item.AttemptCount < 5)));

    private async Task<WebhookProcessingResult> ProcessQueuedEventsAsync(
        PlatformJobExecutionContext context,
        SalesPlattformDbContext db,
        CancellationToken cancellationToken)
    {
        var events = await PendingEvents(db)
            .OrderBy(item => item.ReceivedAt)
            .Take(EventBatchSize)
            .ToArrayAsync(cancellationToken);
        if (events.Length == 0)
            return new WebhookProcessingResult(0, 0, 0, []);

        await context.Logger.InfoAsync(
            $"{events.Length} Zoho-Hook-Ereignis(se) werden gezielt verarbeitet; kein vollständiger Crawl wird gestartet.",
            "CRM-Hook-Ereignisse",
            JsonSerializer.SerializeToElement(new
            {
                queued = events.Length,
                maxBatchSize = EventBatchSize,
                processing = "affected-records-only"
            }),
            cancellationToken);

        var syncRun = await GetOrCreateWebhookRunAsync(db, context, events, cancellationToken);
        var repository = repositoryFactory.Create(db);
        var changes = new HashSet<CrmSynchronizationChange>();
        var processed = 0;
        var failed = 0;
        var warnings = new List<string>();
        var threshold = await applicationSettings.GetCallConversationThresholdSecondsAsync(
            context.TenantId,
            "system:zoho-webhook",
            cancellationToken);
        var generatedSignalModules = (await schemaCache.GetCachedAsync(cancellationToken))
            ?.GetGeneratedHookModules()
            .ToHashSet(StringComparer.OrdinalIgnoreCase)
            ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var index = 0; index < events.Length; index++)
        {
            var webhookEvent = events[index];
            ZohoWebhookPayload? affectedPayload = null;
            string? affectedId = null;
            string? affectedRecordJson = null;
            try
            {
                webhookEvent.Status = ProcessingStatus;
                webhookEvent.AttemptCount++;
                await db.SaveChangesAsync(cancellationToken);
                var payload = ZohoWebhookPayload.ParseStored(webhookEvent.PayloadJson);
                affectedPayload = payload;
                await context.Logger.InfoAsync(
                    "Zoho-Hook-Import gestartet.", "CRM-Hook-Ereignisse",
                    JsonSerializer.SerializeToElement(new { eventId = webhookEvent.Id,
                        module = payload.Module, operation = payload.Operation,
                        attempt = webhookEvent.AttemptCount, records = payload.RecordIds.Count }), cancellationToken);
                var runItem = await repository.GetOrCreateSyncRunItemAsync(
                    syncRun,
                    payload.Module,
                    cancellationToken);
                runItem.Status = ProcessingStatus;
                runItem.StartedAt ??= DateTimeOffset.UtcNow;
                if (generatedSignalModules.Contains(payload.Module))
                {
                    runItem.RecordsRead += payload.RecordIds.Count;
                    syncRun.RecordsRead += payload.RecordIds.Count;
                    runItem.Status = "succeeded";
                    runItem.FinishedAt = DateTimeOffset.UtcNow;
                    webhookEvent.Status = ProcessedStatus;
                    webhookEvent.ProcessedAt = DateTimeOffset.UtcNow;
                    webhookEvent.Error = null;
                    processed++;
                    await db.SaveChangesAsync(cancellationToken);
                    await context.Logger.InfoAsync(
                        $"Zoho-Hook-Signal verarbeitet: {payload.Module} {payload.Operation}, {payload.RecordIds.Count} generierte Datensätze gemeldet.",
                        "CRM-Hook-Ereignisse",
                        JsonSerializer.SerializeToElement(new
                        {
                            eventId = webhookEvent.Id,
                            module = payload.Module,
                            operation = payload.Operation,
                            records = payload.RecordIds.Count,
                            handling = "generated-module-signal-only",
                            reason = "Subform/MxN-Hooks werden registriert; kanonisches Parent-Mapping erfolgt über den regulären Crawl."
                        }),
                        cancellationToken);
                    continue;
                }

                foreach (var externalId in payload.RecordIds)
                {
                    affectedId = externalId;
                    affectedRecordJson = null;
                    cancellationToken.ThrowIfCancellationRequested();
                    runItem.RecordsRead++;
                    syncRun.RecordsRead++;
                    if (payload.Operation == "delete")
                    {
                        var deleted = new CrmDeletedRecord(
                            ProviderKey,
                            payload.Module,
                            recordMapper.GetEntityType(payload.Module),
                            ZohoCrmAdapter.CanonicalizeExternalId(payload.Module, externalId),
                            DateTimeOffset.UtcNow,
                            ConnectionKey);
                        if (await repository.MarkDeletedAsync(deleted, syncRun.Id, cancellationToken))
                        {
                            changes.Add(new CrmSynchronizationChange(
                                deleted.Provider,
                                deleted.ConnectionKey,
                                deleted.EntityType,
                                deleted.ExternalId,
                                "deleted"));
                        }
                        runItem.RecordsWritten++;
                        syncRun.RecordsWritten++;
                        continue;
                    }

                    var record = await crm.GetRecordAsync(
                        payload.Module,
                        externalId,
                        recordMapper.GetPreferredFields(payload.Module),
                        cancellationToken)
                        ?? throw new InvalidOperationException(
                            $"Zoho lieferte den Datensatz '{payload.Module}/{externalId}' nicht mehr zurück.");
                    affectedRecordJson = record.Payload.GetRawText();
                    var canonical = recordMapper.Map(record);
                    await repository.UpsertAsync(
                        canonical,
                        syncRun.Id,
                        threshold,
                        cancellationToken);
                    changes.Add(new CrmSynchronizationChange(
                        canonical.ProviderKey,
                        canonical.ConnectionKey,
                        canonical.EntityType,
                        canonical.ExternalId,
                        "upserted"));
                    runItem.RecordsWritten++;
                    syncRun.RecordsWritten++;
                }

                runItem.Status = "succeeded";
                runItem.FinishedAt = DateTimeOffset.UtcNow;
                webhookEvent.Status = ProcessedStatus;
                webhookEvent.ProcessedAt = DateTimeOffset.UtcNow;
                webhookEvent.Error = null;
                processed++;
                await db.SaveChangesAsync(cancellationToken);
                await context.Logger.InfoAsync(
                    $"Zoho-Hook verarbeitet: {payload.Module} {payload.Operation}, {payload.RecordIds.Count} betroffene Datensätze.",
                    "CRM-Hook-Ereignisse",
                    JsonSerializer.SerializeToElement(new
                    {
                        eventId = webhookEvent.Id,
                        attempt = webhookEvent.AttemptCount,
                        module = payload.Module,
                        operation = payload.Operation,
                        records = payload.RecordIds.Count,
                        remaining = events.Length - index - 1
                    }),
                    cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                failed++;
                var contentSource = "Zoho-Abruf";
                if (affectedRecordJson is null && affectedPayload is not null && affectedId is not null)
                {
                    try
                    {
                        var entityType = recordMapper.GetEntityType(affectedPayload.Module);
                        var canonicalId = ZohoCrmAdapter.CanonicalizeExternalId(affectedPayload.Module, affectedId);
                        affectedRecordJson = await db.IntegrationRawRecords.AsNoTracking()
                            .Where(x => x.TenantId == context.TenantId && x.ProviderKey == ProviderKey
                                && x.ConnectionKey == ConnectionKey && x.EntityType == entityType
                                && x.ExternalId == canonicalId)
                            .Select(x => x.PayloadJson).FirstOrDefaultAsync(cancellationToken);
                        contentSource = "letzter lokal gespeicherter Stand";
                    }
                    catch (Exception diagnosticError) when (diagnosticError is not OperationCanceledException)
                    {
                        // Diagnostics must not replace the original processing failure.
                    }
                }
                var recordContext = ZohoHookRecordDiagnostic.Describe(affectedPayload?.Module,
                    affectedId, affectedPayload?.Operation, affectedRecordJson, contentSource);
                var message = recordContext + " — " + ZohoWebhookOverviewService.SafeError(exception.Message)!;
                warnings.Add(message);
                repository.DetachRecordChanges();
                webhookEvent.Status = FailedStatus;
                webhookEvent.Error = message;
                webhookEvent.ProcessedAt = null;
                db.IntegrationWebhookEvents.Update(webhookEvent);
                syncRun.RecordsFailed++;
                await db.SaveChangesAsync(cancellationToken);
                await context.Logger.WarningAsync(
                    $"Zoho-Hook konnte nicht verarbeitet werden: {message}",
                    "CRM-Hook-Ereignisse",
                    JsonSerializer.SerializeToElement(new { eventId = webhookEvent.Id,
                        eventType = webhookEvent.EventType, attempt = webhookEvent.AttemptCount,
                        module = affectedPayload?.Module, recordId = affectedId,
                        operation = affectedPayload?.Operation, recordContext,
                        retryPending = webhookEvent.AttemptCount < 5, errorType = exception.GetType().Name,
                        remaining = events.Length - index - 1 }),
                    cancellationToken);
            }

            await context.Progress.ReportAsync(
                new PlatformJobProgress(
                    Step: "CRM-Hook-Ereignisse",
                    Message: $"{index + 1} von {events.Length} Hook-Ereignissen verarbeitet.",
                    ProgressPercent: (index + 1) * 60m / events.Length,
                    ItemsProcessed: index + 1,
                    ItemsTotal: events.Length,
                    ItemsFailed: failed),
                cancellationToken);
        }

        if (changes.Count > 0)
        {
            syncRun.Status = failed == 0 ? "succeeded" : "completed_with_errors";
            syncRun.FinishedAt = DateTimeOffset.UtcNow;
            syncRun.CurrentModule = null;
            syncRun.Error = failed == 0 ? null : $"{failed} Hook-Ereignis(se) konnten nicht verarbeitet werden.";
            await db.SaveChangesAsync(cancellationToken);
            await businessChanges.ProcessAsync(
                context,
                new CrmBusinessChangeRequest(
                    ProviderKey,
                    ConnectionKey,
                    CrmSyncModes.Incremental,
                    changes,
                    "system:zoho-webhook"),
                cancellationToken);
        }
        else
        {
            syncRun.Status = failed == 0 ? "succeeded" : "completed_with_errors";
            syncRun.FinishedAt = DateTimeOffset.UtcNow;
            syncRun.CurrentModule = null;
            syncRun.Error = failed == 0 ? null : $"{failed} Hook-Ereignis(se) konnten nicht verarbeitet werden.";
            await db.SaveChangesAsync(cancellationToken);
        }

        return new WebhookProcessingResult(events.Length, processed, failed, warnings);
    }

    private async Task<IntegrationSyncRun> GetOrCreateWebhookRunAsync(
        SalesPlattformDbContext db,
        PlatformJobExecutionContext context,
        IReadOnlyCollection<IntegrationWebhookEvent> events,
        CancellationToken cancellationToken)
    {
        var run = await db.IntegrationSyncRuns
            .SingleOrDefaultAsync(item => item.Id == context.RunId, cancellationToken);
        if (run is not null)
            return run;

        run = new IntegrationSyncRun
        {
            Id = context.RunId,
            TenantId = context.TenantId,
            ProviderKey = ProviderKey,
            ConnectionKey = ConnectionKey,
            Mode = "webhook",
            Status = "running",
            RequestedModulesJson = JsonSerializer.Serialize(
                events.Select(item => item.EventType.Split('.', 2)[0]).Distinct(StringComparer.OrdinalIgnoreCase)),
            RequestedBy = "system:zoho-webhook",
            QueuedAt = DateTimeOffset.UtcNow,
            StartedAt = DateTimeOffset.UtcNow,
            WorkerId = Environment.MachineName
        };
        db.IntegrationSyncRuns.Add(run);
        await db.SaveChangesAsync(cancellationToken);
        return run;
    }

    internal static bool IsManualRebuild(string trigger)
        => string.Equals(trigger, "manual", StringComparison.OrdinalIgnoreCase);

    internal static bool CanKeepSubscription(
        IntegrationSubscription? subscription,
        string notifyUrl,
        IReadOnlyCollection<string> expectedEvents,
        DateTimeOffset now)
        => subscription?.ExpiresAt > now.Add(SubscriptionRenewalLeadTime)
            && string.Equals(subscription.NotifyUrl, notifyUrl, StringComparison.Ordinal)
            && string.Equals(subscription.Status, ActiveStatus, StringComparison.OrdinalIgnoreCase)
            && HasExpectedEvents(subscription.EventsJson, expectedEvents);

    internal const string WebhookPath = "/api/integrations/zoho/webhook";

    internal static bool TryValidateWebhookUrl(string? webhookUrl, out Uri uri, out string error)
    {
        if (!Uri.TryCreate(webhookUrl, UriKind.Absolute, out uri!)
            || (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            || string.IsNullOrWhiteSpace(uri.Host)
            || !string.IsNullOrEmpty(uri.UserInfo)
            || !string.IsNullOrEmpty(uri.Query)
            || !string.IsNullOrEmpty(uri.Fragment)
            || !(uri.AbsolutePath == WebhookPath || uri.AbsolutePath == "/apps/sales-plattform" + WebhookPath))
        {
            error = "In den Sales-AppSettings unter Zoho Webhook-URL (zoho.webhookUrl) eine öffentliche HTTP(S)-Basisadresse mit /api/integrations/zoho/webhook (am zentralen Router /apps/sales-plattform/api/integrations/zoho/webhook) ohne Tenant, Zugangsdaten, Query oder Fragment eintragen. Der Queryparameter tenant_id wird automatisch ergänzt.";
            uri = null!;
            return false;
        }

        if (uri.IsLoopback
            || uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || uri.Host.EndsWith(".local", StringComparison.OrdinalIgnoreCase))
        {
            error = "Die Zoho Webhook-URL zeigt auf localhost bzw. eine lokale Domain und kann von Zoho nicht erreicht werden. Die Mandanteneinstellung zoho.webhookUrl prüfen.";
            return false;
        }

        error = string.Empty;
        return true;
    }

    internal static string BuildTenantWebhookUrl(Uri baseUri, Guid tenantId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Für den Zoho-Callback ist eine gültige Tenant-ID erforderlich.", nameof(tenantId));
        if (!TryValidateWebhookUrl(baseUri.OriginalString, out var validatedUri, out var error))
            throw new ArgumentException(error, nameof(baseUri));
        return $"{validatedUri.AbsoluteUri}?tenant_id={tenantId:D}";
    }

    internal static IReadOnlyCollection<ZohoHookTarget> ResolveHookTargets(
        ZohoSchemaCacheSnapshot schema)
    {
        var targets = RelevantModules
            .Where(module => schema.AvailableModules.Contains(module, StringComparer.OrdinalIgnoreCase))
            .Select(module => new ZohoHookTarget(module, false))
            .ToList();
        var known = targets
            .Select(target => target.Module)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var module in schema.GetGeneratedHookModules())
        {
            if (known.Add(module))
                targets.Add(new ZohoHookTarget(module, true));
        }

        return targets;
    }

    private static string CreateChannelId()
    {
        var random = BitConverter.ToInt64(RandomNumberGenerator.GetBytes(sizeof(long)), 0)
            & long.MaxValue;
        return (1_000_000_000L + random % 8_000_000_000L).ToString();
    }

    private static string CreateVerificationToken()
        => "sp_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();

    internal static string HashToken(string token)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();

    private static bool HasExpectedEvents(string eventsJson, IReadOnlyCollection<string> expectedEvents)
    {
        try
        {
            var storedEvents = JsonSerializer.Deserialize<string[]>(eventsJson) ?? [];
            return storedEvents.Length == expectedEvents.Count
                && storedEvents.ToHashSet(StringComparer.OrdinalIgnoreCase)
                    .SetEquals(expectedEvents);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string[] Operations(string module, bool allOperations)
        => module.Equals("Users", StringComparison.OrdinalIgnoreCase) ? ["users.all"]
            : allOperations ? [module + ".all"]
            : [module + ".create", module + ".edit", module + ".delete"];

    private static CrmHookUpdateResult EmptyResult()
        => new(CrmProviders.Zoho, 0, 0, 0, 0, 0, 0, []);

    private static CrmHookUpdateResult SkippedResult(string trigger, string reason)
        => IsManualRebuild(trigger) ? new(CrmProviders.Zoho, 0, 0, 0, 0, 0, 0, [reason]) : EmptyResult();

    private sealed record WebhookProcessingResult(
        int Queued,
        int Processed,
        int Failed,
        IReadOnlyCollection<string> Warnings);

    internal sealed record ZohoHookTarget(string Module, bool UseAllOperations);
}

public sealed class ZohoWebhookReceiver(
    PlatformTenantDbContextFactory<SalesPlattformDbContext> dbFactory,
    ZohoWebhookDiagnosticService diagnostics,
    ILogger<ZohoWebhookReceiver> logger)
{
    internal static bool HasValidSubscriptionToken(IntegrationSubscription? subscription, string token, DateTimeOffset now)
    {
        if (subscription is null || subscription.Status != "active"
            || subscription.ExpiresAt is null || subscription.ExpiresAt <= now
            || string.IsNullOrEmpty(token) || string.IsNullOrEmpty(subscription.VerificationTokenHash)) return false;
        try
        {
            return CryptographicOperations.FixedTimeEquals(
                Convert.FromHexString(subscription.VerificationTokenHash),
                SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        }
        catch (FormatException) { return false; }
    }

    public async Task<ZohoWebhookReceipt> ReceiveAsync(
        JsonElement payload,
        CancellationToken cancellationToken = default)
    {
        var diagnostic = await diagnostics.IsEnabledAsync(cancellationToken);
        await using var session = await dbFactory.OpenAsync(cancellationToken);
        return await ReceiveCoreAsync(session.Context, payload, diagnostic, cancellationToken);
    }

    internal async Task<ZohoWebhookReceipt> ReceiveCoreAsync(
        SalesPlattformDbContext db, JsonElement payload, bool diagnostic, CancellationToken cancellationToken)
    {
        var parsed = diagnostic
            ? ZohoWebhookPayload.ParseDiagnostic(payload.GetRawText())
            : ZohoWebhookPayload.Parse(payload.GetRawText());
        if (parsed.Module.Equals("Contacts", StringComparison.OrdinalIgnoreCase))
        {
            // Contacts/Ansprechpartner are deliberately outside the SalesPlattform
            // domain. This also protects us from a stale Zoho channel that may
            // still exist until it expires or is disabled manually.
            throw new InvalidOperationException(
                "Zoho-Webhook für Contacts wird nicht verarbeitet; Kontakte sind in der SalesPlattform deaktiviert.");
        }

        if (!diagnostic)
        {
            var subscription = await db.IntegrationSubscriptions
                .SingleOrDefaultAsync(item => item.ProviderKey == CrmProviders.Zoho
                    && item.ConnectionKey == "default"
                    && item.ChannelId == parsed.ChannelId
                    && item.Module == parsed.Module
                    && item.Status == "active", cancellationToken);
            if (!HasValidSubscriptionToken(subscription, parsed.Token, DateTimeOffset.UtcNow))
            {
                logger.LogWarning("Rejected Zoho webhook: subscription verification failed.");
                throw new UnauthorizedAccessException("Zoho-Webhook konnte nicht verifiziert werden.");
            }
        }
        else
        {
            logger.LogWarning("Zoho webhook diagnostic received: subscription verification skipped; submitting to queue.");
        }

        var externalEventId = Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes(parsed.PayloadJson + "|" + parsed.ChannelId))).ToLowerInvariant();
        var existing = await db.IntegrationWebhookEvents
            .SingleOrDefaultAsync(item => item.ProviderKey == CrmProviders.Zoho
                && item.ConnectionKey == "default"
                && item.ExternalEventId == externalEventId, cancellationToken);
        if (existing is not null)
        {
            if (diagnostic && existing.Status == "failed")
            {
                existing.Status = "queued";
                existing.AttemptCount = 0;
                existing.Error = null;
                existing.ProcessedAt = null;
                existing.ReceivedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync(cancellationToken);
                logger.LogInformation("Zoho diagnostic webhook requeued: EventId {EventId}, Module {Module}, Operation {Operation}.",
                    existing.Id, parsed.Module, parsed.Operation);
                return new ZohoWebhookReceipt(existing.Id, true, existing.Status, Authenticated: false);
            }
            logger.LogInformation("Zoho webhook duplicate ignored: EventId {EventId}, Status {Status}.", existing.Id, existing.Status);
            return new ZohoWebhookReceipt(existing.Id, false, existing.Status, Authenticated: !diagnostic);
        }

        var webhookEvent = new IntegrationWebhookEvent
        {
            Id = Guid.NewGuid(),
            ProviderKey = CrmProviders.Zoho,
            ConnectionKey = "default",
            EventType = $"{parsed.Module}.{parsed.Operation}",
            ExternalEventId = externalEventId,
            PayloadJson = parsed.ToStoredJson(),
            Status = "queued",
            AttemptCount = 0,
            ReceivedAt = DateTimeOffset.UtcNow
        };
        db.IntegrationWebhookEvents.Add(webhookEvent);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Zoho webhook queued: EventId {EventId}, Module {Module}, Operation {Operation}, Records {Records}.",
            webhookEvent.Id, parsed.Module, parsed.Operation, parsed.RecordIds.Count);
        return new ZohoWebhookReceipt(webhookEvent.Id, true, webhookEvent.Status, Authenticated: !diagnostic);
    }
}

public sealed record ZohoWebhookReceipt(Guid EventId, bool Queued, string Status, bool Authenticated);

internal sealed record ZohoWebhookPayload(
    string Module,
    string Operation,
    string ChannelId,
    string Token,
    IReadOnlyCollection<string> RecordIds,
    string PayloadJson)
{
    // Normal callbacks require channel/token; tenant-enabled diagnostics only require event data.
    public static ZohoWebhookPayload Parse(string payloadJson) => ParseCore(payloadJson, requireToken: true);
    public static ZohoWebhookPayload ParseDiagnostic(string payloadJson) => ParseCore(payloadJson, requireToken: false);
    public static ZohoWebhookPayload ParseStored(string payloadJson) => ParseCore(payloadJson, requireToken: false);
    public string ToStoredJson() => JsonSerializer.Serialize(new
    {
        module = Module, operation = Operation, channel_id = ChannelId, ids = RecordIds
    });

    private static ZohoWebhookPayload ParseCore(string payloadJson, bool requireToken)
    {
        using var document = JsonDocument.Parse(payloadJson);
        var root = document.RootElement;
        var module = ReadString(root, "module");
        if (string.Equals(module, "users", StringComparison.OrdinalIgnoreCase)) module = "Users";
        var channelId = ReadString(root, "channel_id");
        var token = ReadString(root, "token");
        if (string.IsNullOrWhiteSpace(module)
            || (requireToken && string.IsNullOrWhiteSpace(channelId))
            || (requireToken && string.IsNullOrWhiteSpace(token)))
        {
            throw new InvalidOperationException("Zoho-Webhook enthält kein Modul, keine Channel-ID oder keinen Verification-Token.");
        }

        var operation = ReadString(root, "operation")?.Trim().ToLowerInvariant() switch
        {
            "insert" or "create" => "create",
            "update" or "edit" => "edit",
            "delete" => "delete",
            _ => throw new InvalidOperationException("Zoho-Webhook enthält keine unterstützte Operation.")
        };
        var recordIds = root.TryGetProperty("ids", out var ids)
            && ids.ValueKind == JsonValueKind.Array
            ? ids.EnumerateArray()
                .Select(item => item.ValueKind == JsonValueKind.String ? item.GetString() : item.ToString())
                .Where(item => !string.IsNullOrWhiteSpace(item))
                .Select(item => item!)
                .Distinct(StringComparer.Ordinal)
                .ToArray()
            : [];
        if (recordIds.Length == 0)
            throw new InvalidOperationException("Zoho-Webhook enthält keine betroffene Remote-ID.");

        return new ZohoWebhookPayload(
            module,
            operation,
            channelId ?? string.Empty,
            token ?? string.Empty,
            recordIds,
            payloadJson);
    }

    private static string? ReadString(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var value))
            return null;
        return value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString();
    }
}

using System.Security.Claims;
using IdentityPlatform.Shared.Authentication;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Services;
using IdentityPlatform.Shared.Authorization;
using IdentityPlatform.Shared.Database;
using IdentityPlatform.Shared.ApplicationSettings;
using IdentityPlatform.Shared.Hosting;
using IdentityPlatform.Shared.Installations;
using IdentityPlatform.Shared.Jobs;
using IdentityPlatform.Shared.Registration;
using SalesPlattform.Backend.Integrations.Abstractions;
using SalesPlattform.Backend.Integrations;
using SalesPlattform.Backend.Integrations.Zoho;
using SalesPlattform.Backend.Authorization;
using SalesPlattform.Backend.Integrations.Repositories;
using SalesPlattform.Backend.Integrations.Jobs;
using SalesPlattform.Backend.Services.Mail;
using SalesPlattform.Backend.Strategy;

var builder = WebApplication.CreateBuilder(args);
builder.Services
    .AddApplicationJobs<SalesPlattformDbContext>(builder.Configuration)
    .AddJob<CustomerOwnershipJob>(new PlatformJobDefinition(
        Key: CustomerOwnershipService.JobKey,
        Name: "Aufgabenstatus und Zuständigkeiten abgleichen",
        Description: "Gleicht Aufgabenstatus und Verantwortliche anhand der bereits importierten CRM-Daten ab und erzeugt passende Bestandskundenaufgaben. Verarbeitet Änderungen alle fünf Minuten; vollständiger Sicherheitsabgleich mindestens stündlich.",
        ScheduleMode: PlatformJobScheduleMode.Fixed,
        DefaultCronExpression: "*/5 * * * *", AllowManualStart: true, ComponentKey: "backend"))
    .AddJob<DistributeSalesTasksJob>(new PlatformJobDefinition(
        Key: "sales-task-distribution",
        Name: "Aufgaben erzeugen und verteilen",
        Description: "Erzeugt zuerst Aufgaben aus allen aktiven CRM-Filtern, unabhängig von Verteilregeln. Weist Bestandskundenaufgaben dem CRM-Verantwortlichen zu und verteilt den Akquisebestand nach wirksamen Filtermengen.",
        ScheduleMode: PlatformJobScheduleMode.Fixed,
        DefaultCronExpression: "*/5 * * * *",
        AllowManualStart: true,
        ComponentKey: "backend",
        ConcurrencyGroup: "crm-synchronization"))
    .AddJob<CrmFullImportJob>(new PlatformJobDefinition(
        Key: "crm-full-import",
        Name: "CRM-Vollimport",
        Description: "Gleicht alle verfügbaren Daten des ausgewählten CRM mit dem neutralen Sales-Datenmodell ab.",
        ScheduleMode: PlatformJobScheduleMode.Configurable,
        DefaultCronExpression: "0 2 * * *",
        DefaultTimeZoneId: "Europe/Berlin",
        AllowManualStart: true,
        ComponentKey: "backend",
        ConcurrencyGroup: "crm-synchronization"))
    .AddJob<CrmIncrementalCrawlJob>(new PlatformJobDefinition(
        Key: "crm-incremental-crawl",
        Name: "CRM-Änderungen synchronisieren",
        Description: "Übernimmt neue, geänderte und gelöschte CRM-Datensätze; standardmäßig alle 15 Minuten.",
        ScheduleMode: PlatformJobScheduleMode.Configurable,
        DefaultCronExpression: "*/15 * * * *",
        DefaultTimeZoneId: "Europe/Berlin",
        AllowManualStart: true,
        ComponentKey: "backend",
        ConcurrencyGroup: "crm-synchronization"))
    .AddJob<ZohoSchemaCacheJob>(new PlatformJobDefinition(
        Key: "zoho-schema-cache",
        Name: "Zoho-Schema cachen",
        Description: "Aktualisiert Zoho-Module und Felddefinitionen im lokalen Schema-Cache; standardmäßig einmal täglich. Der Zeitplan ist konfigurierbar.",
        ScheduleMode: PlatformJobScheduleMode.Configurable,
        DefaultCronExpression: "0 1 * * *",
        DefaultTimeZoneId: "Europe/Berlin",
        AllowManualStart: true,
        ComponentKey: "backend",
        ConcurrencyGroup: "crm-synchronization"))
    .AddJob<CrmHookUpdateJob>(new PlatformJobDefinition(
        // Keep the persisted key stable so existing tenant schedules continue
        // to point to the same Platform job after the service refactor.
        Key: "crm-subscription-maintenance",
        Name: "CRM-Hooks erneuern",
        Description: "Manueller Start registriert die verfügbaren Zoho-Modul-Hooks mit neuen Channels/Tokens. Geplante Läufe erneuern nur fällige Hooks.",
        ScheduleMode: PlatformJobScheduleMode.Configurable,
        DefaultCronExpression: "0 3 * * *",
        DefaultTimeZoneId: "Europe/Berlin",
        AllowManualStart: true,
        ComponentKey: "backend",
        ConcurrencyGroup: "crm-hook-processing",
        OnInstallationPlacementChanged: true))
    .AddJob<CrmWebhookProcessingJob>(new PlatformJobDefinition(
        Key: "crm-webhook-processing",
        Name: "CRM-Hooks verarbeiten",
        Description: "Importiert wartende Hook-Ereignisse anhand der betroffenen CRM-Datensätze. Der Zeitplan ist je Mandant einstellbar.",
        ScheduleMode: PlatformJobScheduleMode.Configurable,
        DefaultCronExpression: "* * * * *",
        DefaultTimeZoneId: "Europe/Berlin",
        AllowManualStart: true,
        ComponentKey: "backend",
        ConcurrencyGroup: "crm-synchronization") { EnableByDefault = true })
    .AddJob<CrmTaskSyncJob>(new PlatformJobDefinition(
    Key: "crm-task-sync", Name: "Aufgaben ins CRM synchronisieren",
    Description: "Legt neue Aufgaben im CRM an und überträgt geänderte Aufgabenfelder, Kommentare und Abschlüsse.",
    ScheduleMode: PlatformJobScheduleMode.Configurable, DefaultCronExpression: "* * * * *",
    DefaultTimeZoneId: "Europe/Berlin", AllowManualStart: true, ComponentKey: "backend",
    ConcurrencyGroup: "crm-synchronization") { EnableByDefault = true })
    .AddJob<RuleTaskResetJob>(new PlatformJobDefinition(
        Key: "sales-rule-task-reset", Name: "Regelbasierte Aufgaben zurücksetzen",
        Description: "Löscht alle regelbasierten Aufgaben dieses Mandanten einschließlich ihrer CRM-Aufgaben und Zuweisungen. Filter bleiben erhalten; der nächste Erzeugungslauf kann neue Aufgaben anlegen. Fehlerhafte Löschungen bleiben zur Wiederholung erhalten.",
        ScheduleMode: PlatformJobScheduleMode.Manual, AllowManualStart: true, ComponentKey: "backend",
        ConcurrencyGroup: "crm-synchronization"));
if (builder.Services.TryExportInstallationJobCatalog(args, "sales-plattform")) return;
builder.AddIdentityPlatform();
builder.Services.AddPlatformTenantDatabase<SalesPlattformDbContext>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddAuthorization(authorization =>
{
        authorization.AddPolicy("sales-access", policy => policy
            .RequireAuthenticatedUser()
            .RequireAssertion(context =>
            TenantApplicationRole.IsInRole(context.User, "sales-user")
            || TenantApplicationRole.IsInRole(context.User, "sales-manager")
            || TenantApplicationRole.IsInRole(context.User, "sales-management")
            || TenantApplicationRole.IsInRole(context.User, "sales-backoffice")));
        authorization.AddPolicy("sales-layout-access", policy => policy
            .RequireAuthenticatedUser());
});

builder.Services.AddScoped<PlatformJobLivenessClient>();
builder.Services.AddApplicationSettings<SalesPlattformDbContext>(builder.Configuration, options =>
{
    options.ApplicationKey = builder.Configuration["IdentityPlatform:ApplicationKey"] ?? "sales-plattform";
});
builder.Services.AddScoped<TenantAdminAccessService>();
builder.Services.AddScoped<HelloWorldService>();
builder.Services.AddScoped<OwnerMappingService>();
builder.Services.AddScoped<CustomerOwnershipService>();
builder.Services.AddScoped<SalesApplicationSettingsService>();
builder.Services.AddScoped<WorklistService>();
builder.Services.AddScoped<SalesMailSettingsService>();
builder.Services.AddScoped<SalesMailDeliveryProviderRegistry>();
builder.Services.AddScoped<ISalesMailDeliveryProvider, SmtpSalesMailDeliveryProvider>();
builder.Services.AddScoped<SalesNotificationOutboxService>();
builder.Services.AddScoped<SalesNotificationDeliveryService>();
builder.Services.AddScoped<CrmTaskMirrorService>();
builder.Services.AddScoped<CrmTaskUserRefresh>();
builder.Services.AddScoped<CrmBusinessChangeProcessor>();
builder.Services.AddScoped<ICrmBusinessChangeProcessor>(services =>
    services.GetRequiredService<CrmBusinessChangeProcessor>());
builder.Services.AddScoped<CrmApiUsageRecorder>();
builder.Services.AddScoped<ICrmApiUsageRecorder>(services =>
    services.GetRequiredService<CrmApiUsageRecorder>());
builder.Services.AddScoped<CrmApiUsageService>();
builder.Services.AddScoped<CrmDailyUsageService>();
builder.Services.AddSingleton<ICrmApiUsageCostModel, ZohoCrmApiUsageCostModel>();
builder.Services.AddScoped<SalesDashboardLayoutService>();
builder.Services.AddScoped<SalesTeamDirectory>();
builder.Services.AddScoped<SalesTeamService>();
builder.Services.AddScoped<TaskGoalProfileService>();
builder.Services.AddDataProtection();
builder.Services.AddScoped<TaskRuleService>();
builder.Services.AddScoped<SalesTaskPlanningService>();
builder.Services.AddScoped<PersonalSalesWorkspaceService>();
builder.Services.AddScoped<SalesWeekService>();
builder.Services.AddSalesStrategy();
builder.Services.AddScoped<SalesReportService>();
builder.Services.AddScoped<SalesSnapshotService>();
builder.Services.AddOptions<ZohoOptions>()
    .Bind(builder.Configuration.GetSection("Zoho"))
    .Configure<IServiceProvider>((options, services) =>
    {
        if (services.GetService<InstallationRuntimeOptions>() is { } installation)
            options.ApplyInstallationOrigin(installation.PublicOrigin);
    });
builder.Services.AddScoped<ZohoConfigurationService>();
builder.Services.AddScoped<ZohoSchemaCacheService>();
builder.Services.AddScoped<ZohoConnectionStore>();
builder.Services.AddSingleton<ZohoAccessTokenCache>();
builder.Services.AddScoped<ZohoTokenService>();
builder.Services.AddScoped<ZohoOAuthService>();
builder.Services.AddScoped<ZohoCrmAdapter>();
builder.Services.AddScoped<ICrmAdapter>(services =>
    services.GetRequiredService<ZohoCrmAdapter>());
builder.Services.AddScoped<CrmAdapterRegistry>();
builder.Services.AddScoped<ZohoCrmHookUpdateService>();
builder.Services.AddScoped<ZohoWebhookReceiver>();
builder.Services.AddScoped<ZohoWebhookOverviewService>();
builder.Services.AddScoped<ZohoWebhookSettingsService>();
builder.Services.AddScoped<ZohoHookHandoffService>();
builder.Services.AddScoped<ZohoWebhookDiagnosticService>();
builder.Services.AddScoped<ZohoHookVerificationService>();
builder.Services.AddSingleton<ZohoCrmRecordMapper>();
builder.Services.AddSingleton<ICrmRecordMapper>(services =>
    services.GetRequiredService<ZohoCrmRecordMapper>());
builder.Services.AddSingleton<ISalesCrmRepositoryFactory, SalesCrmRepositoryFactory>();
builder.Services.AddScoped<ZohoSyncService>();
builder.Services.AddScoped<ICrmSynchronizationAdapter>(services =>
    services.GetRequiredService<ZohoSyncService>());
builder.Services.AddScoped<CrmProviderSelectionService>();
builder.Services.AddScoped<CrmSynchronizationAdapterRegistry>();
builder.Services.AddScoped<CrmSynchronizationService>();
builder.Services.AddScoped<ICrmHookUpdateService>(services =>
    services.GetRequiredService<ZohoCrmHookUpdateService>());
builder.Services.AddScoped<CrmHookUpdateServiceRegistry>();


var app = builder.Build();

app.UseIdentityPlatform();
app.UseCrmApiUsage();
app.MapIdentityPlatformEndpoints();
app.MapApplicationJobs<SalesPlattformDbContext>();
app.MapApplicationSettingsEndpoints();
app.MapZohoIntegrationEndpoints();
app.MapCrmApiUsageEndpoints();
app.MapAnnualTargetEndpoints();
app.MapSalesTeamEndpoints();
app.MapTaskGoalProfileEndpoints();
app.MapTaskRuleEndpoints();
app.MapSalesTaskPlanningEndpoints();
app.MapPersonalSalesWorkspaceEndpoints();
app.MapSalesStrategy();

app.MapGet("/api/reports/dashboard", async (
    ClaimsPrincipal user,
    SalesReportService reports,
    string? timeframe,
    CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await reports.GetDashboardAsync(user, timeframe, cancellationToken));
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Forbid();
    }
}).RequireAuthorization("sales-access");

app.MapGet("/api/reports/layout", async (
    ClaimsPrincipal user,
    SalesReportService reports,
    TenantAdminAccessService tenantAdminAccess,
    CancellationToken cancellationToken) =>
{
    try
    {
        if (!SalesDashboardLayoutService.HasAnyRole(
                user,
                "sales-user",
                "sales-manager",
                "sales-management",
                "sales-backoffice"
            )
            && !await tenantAdminAccess.IsCurrentTenantAdminAsync(user, cancellationToken))
        {
            return Results.Forbid();
        }

        return Results.Ok(await reports.GetLayoutAsync(user, cancellationToken));
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Forbid();
    }
}).RequireAuthorization("sales-layout-access");

app.MapPut("/api/reports/layout", async (
    SaveSalesDashboardLayoutRequest request,
    ClaimsPrincipal user,
    SalesReportService reports,
    CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await reports.SaveLayoutAsync(request, user, cancellationToken));
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Forbid();
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { message = exception.Message });
    }
}).RequireAuthorization("sales-layout-access");

app.MapGet("/api/owner-mappings", async (
    ClaimsPrincipal user,
    OwnerMappingService ownerMappings,
    CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await ownerMappings.GetAsync(user, cancellationToken));
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Forbid();
    }
    catch (InvalidOperationException exception)
    {
        return Results.BadRequest(new { message = exception.Message });
    }
}).RequireAuthorization("sales-access");

app.MapGet("/api/owner-mappings/suggestions", async (ClaimsPrincipal user, OwnerMappingService mappings,
    SalesTeamDirectory directory, CancellationToken ct) =>
{
    try
    {
        var current = await mappings.GetAsync(user, ct);
        return Results.Ok(OwnerMappingSuggestions.Build(current, await directory.GetAsync(user, ct)));
    }
    catch (UnauthorizedAccessException) { return Results.Forbid(); }
    catch (TeamDirectoryUnavailableException)
    { return Results.Json(new { message = "Plattformbenutzer konnten nicht geladen werden. Bitte erneut versuchen." }, statusCode: 503); }
}).RequireAuthorization("sales-access");

app.MapGet("/api/owner-mappings/users", async (ClaimsPrincipal user, TenantAdminAccessService access,
    SalesTeamDirectory directory, CancellationToken ct) =>
{
    try
    {
        if (!await access.IsCurrentTenantAdminAsync(user, ct)) return Results.Forbid();
        return Results.Ok(await directory.GetAsync(user, ct));
    }
    catch (UnauthorizedAccessException) { return Results.Forbid(); }
    catch (TeamDirectoryUnavailableException)
    { return Results.Json(new { message = "Plattformbenutzer konnten nicht geladen werden." }, statusCode: 503); }
}).RequireAuthorization("sales-access");

app.MapPut("/api/owner-mappings", async (
    SaveOwnerMappingRequest request,
    ClaimsPrincipal user,
    OwnerMappingService ownerMappings,
    CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await ownerMappings.SaveAsync(request, user, cancellationToken));
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Forbid();
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { message = exception.Message });
    }
    catch (TeamDirectoryUnavailableException)
    { return Results.Json(new { message = "Benutzerverzeichnis derzeit nicht erreichbar. Zuordnung wurde nicht gespeichert." }, statusCode: 503); }
}).RequireAuthorization("sales-access");

app.MapDelete("/api/owner-mappings/{platformUserEmail}", async (
    string platformUserEmail,
    Guid? crmOwnerId,
    ClaimsPrincipal user,
    OwnerMappingService ownerMappings,
    CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await ownerMappings.DeleteAsync(platformUserEmail, user, cancellationToken, crmOwnerId));
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Forbid();
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { message = exception.Message });
    }
}).RequireAuthorization("sales-access");

app.MapGet("/api/worklist", async (
    ClaimsPrincipal user,
    WorklistService worklist,
    bool? refresh,
    CancellationToken cancellationToken) =>
{
    if (!Guid.TryParse(user.FindFirstValue("tenant_id"), out _))
    {
        return Results.BadRequest(new { message = "The access token does not contain a valid tenant_id claim." });
    }

    var result = await worklist.GetAsync(user, refresh ?? false, cancellationToken);
    return Results.Ok(result);
}).RequireAuthorization("sales-access");

app.MapPost("/api/worklist/{workItemId:guid}/snooze", async (
    Guid workItemId,
    SnoozeWorklistItemRequest request,
    ClaimsPrincipal user,
    WorklistService worklist,
    CancellationToken cancellationToken) =>
{
    if (!Guid.TryParse(user.FindFirstValue("tenant_id"), out _))
        return Results.BadRequest(new { message = "The access token does not contain a valid tenant_id claim." });

    try
    {
        var result = await worklist.SnoozeAsync(workItemId, request, user, cancellationToken);
        return result is null ? Results.NotFound() : Results.Ok(result);
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { message = exception.Message });
    }
}).RequireAuthorization("sales-access");

app.MapGet("/api/hello-world", async (
    ClaimsPrincipal user,
    HelloWorldService helloWorld,
    CancellationToken cancellationToken) =>
{
    if (!Guid.TryParse(user.FindFirstValue("tenant_id"), out var tenantId))
    {
        return Results.BadRequest(new
        {
            message = "The access token does not contain a valid tenant_id claim."
        });
    }

    try
    {
        var result = await helloWorld.GetAsync(cancellationToken);
        return Results.Ok(new
        {
            tenantId,
            message = "Hallo aus der SalesPlattform!",
            database = new
            {
                connected = true,
                storedRecords = result.StoredRecords,
                strategy = result.DatabaseStrategy
            }
        });
    }
    catch (InvalidOperationException exception)
    {
        app.Logger.LogError(exception, "Sales database request unavailable; HTTP {StatusCode}", 503);
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
}).RequireAuthorization();

app.Run();

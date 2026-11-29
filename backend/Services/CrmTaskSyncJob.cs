using System.Text.Json;
using IdentityPlatform.Shared.Jobs;

namespace SalesPlattform.Backend.Services;

public sealed class CrmTaskSyncJob(CrmTaskMirrorService mirror, CrmTaskUserRefresh users) : IPlatformJob
{
    public async Task<PlatformJobResult> ExecuteAsync(PlatformJobExecutionContext context, CancellationToken cancellationToken)
    {
        await context.Logger.InfoAsync("Aktuelle CRM-Benutzer und Zuweisungs-IDs werden geladen.", "users", cancellationToken: cancellationToken);
        var currentUsers = await users.RefreshAsync(cancellationToken);
        await context.Logger.InfoAsync($"{currentUsers.Count} CRM-Benutzer geladen, davon {currentUsers.ActiveIds.Count} aktiv.", "users", cancellationToken: cancellationToken);
        var result = await mirror.EnsureActiveTasksAsync(context.TenantId, providerKey: currentUsers.ProviderKey,
            cancellationToken: cancellationToken, activeOwnerIds: currentUsers.ActiveIds);
        var message = $"CRM-Aufgaben: {result.Created} erstellt, {result.Updated} aktualisiert, {result.Failed} fehlgeschlagen, {result.Skipped} zurückgestellt.";
        var details = JsonSerializer.SerializeToElement(new {
            UsersLoaded = currentUsers.Count, ActiveUsers = currentUsers.ActiveIds.Count,
            result.ActiveItems, result.Created, result.Updated, result.Unchanged, result.BaselineEstablished,
            result.Failed, result.Skipped, result.Failures,
            Changes = result.Decisions.Where(d => d.Action != "unchanged").Take(100).ToArray() });
        return result.HasWarnings ? PlatformJobResult.SuccessWithWarnings(message, details)
            : PlatformJobResult.Success(message, details);
    }
}

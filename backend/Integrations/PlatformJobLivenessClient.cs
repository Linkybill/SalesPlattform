using IdentityPlatform.Shared.Jobs;
using SalesPlattform.Backend.Data;

namespace SalesPlattform.Backend.Integrations;

/// <summary>Reconciles import history; Shared's job concurrency group exclusively controls execution.</summary>
public sealed class PlatformJobLivenessClient(IPlatformJobRunStatusClient platform)
{
    public async Task<bool> ReconcileAsync(IntegrationSyncRun run, Guid tenantId, DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        if (run.Status is not ("queued" or "running")) return false;
        var status = await platform.GetStatusAsync(run.Id, tenantId, cancellationToken);
        var terminalStatus = status switch
        {
            PlatformJobRunStatus.Cancelled or PlatformJobRunStatus.Revoked or PlatformJobRunStatus.Interrupted => "cancelled",
            PlatformJobRunStatus.Succeeded or PlatformJobRunStatus.SucceededWithWarnings or PlatformJobRunStatus.Failed => "failed",
            _ => null
        };
        // Unknown is not evidence of completion, but a historical row cannot block a new job.
        if (terminalStatus is null) return false;
        run.Status = terminalStatus;
        run.CurrentModule = null;
        run.FinishedAt ??= now;
        run.LeaseUntil = null;
        run.WorkerId = null;
        run.Error = $"Importprotokoll abgeglichen: Zugehörige Jobinstanz ist beendet ({status}).";
        foreach (var item in run.Items.Where(item => item.Status is "queued" or "running"))
        {
            item.Status = terminalStatus;
            item.FinishedAt ??= now;
            item.Error = run.Error;
        }
        return true;
    }
}

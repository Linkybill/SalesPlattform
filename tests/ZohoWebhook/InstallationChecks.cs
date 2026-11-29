using IdentityPlatform.Shared.Jobs;
using SalesPlattform.Backend.Integrations;
using SalesPlattform.Backend.Data;

internal static class InstallationChecks
{
    public static async Task RunAsync(Action<bool, string> check)
    {
        var run = Guid.NewGuid(); var tenant = Guid.NewGuid();
        var source = new StatusSource(); var client = new PlatformJobLivenessClient(source);
        var now = DateTimeOffset.UtcNow;
        IntegrationSyncRun Import() => new() { Id = run, TenantId = tenant, Status = "running",
            CurrentModule = "Leads", WorkerId = "old-worker", LeaseUntil = now.AddMinutes(15),
            Items = [new() { Module = "Leads", Status = "running" }, new() { Module = "Accounts", Status = "succeeded" }] };
        foreach (var status in new[] { PlatformJobRunStatus.Queued, PlatformJobRunStatus.Running, PlatformJobRunStatus.Unknown })
        {
            source.Status = status;
            var import = Import();
            check(!await client.ReconcileAsync(import, tenant, now),
                "Active or unknown job status leaves history intact without blocking the executing job.");
            check(import.Status == "running" && import.LeaseUntil != null,
                "An unconfirmed completion must not be fabricated.");
        }
        foreach (var status in new[] { PlatformJobRunStatus.Succeeded, PlatformJobRunStatus.SucceededWithWarnings,
            PlatformJobRunStatus.Failed, PlatformJobRunStatus.Cancelled, PlatformJobRunStatus.Revoked, PlatformJobRunStatus.Interrupted })
        {
            source.Status = status;
            var import = Import();
            check(await client.ReconcileAsync(import, tenant, now), "Terminal job status reconciles an unfinished import.");
            var expected = status is PlatformJobRunStatus.Cancelled or PlatformJobRunStatus.Revoked or PlatformJobRunStatus.Interrupted
                ? "cancelled" : "failed";
            check(import.Status == expected && import.FinishedAt == now && import.LeaseUntil == null
                && import.WorkerId == null && import.CurrentModule == null, "A finished job cannot leave stale execution markers.");
            check(import.Items.First().Status == expected && import.Items.Last().Status == "succeeded",
                "Only incomplete modules are closed; completed import history survives.");
            check(!await client.ReconcileAsync(import, tenant, now.AddMinutes(1)) && import.FinishedAt == now,
                "Repeated reconciliation preserves terminal history.");
        }
        check(source.LastRun == run && source.LastTenant == tenant, "CRM reconciliation preserves the exact run and tenant scope.");
    }

    private sealed class StatusSource : IPlatformJobRunStatusClient
    {
        public PlatformJobRunStatus Status { get; set; }
        public Guid LastRun { get; private set; }
        public Guid LastTenant { get; private set; }
        public Task<PlatformJobRunStatus> GetStatusAsync(Guid runId, Guid tenantId, CancellationToken cancellationToken = default)
        { LastRun = runId; LastTenant = tenantId; return Task.FromResult(Status); }
    }
}

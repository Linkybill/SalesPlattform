using System.Text.Json;
using IdentityPlatform.Shared.Database;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Services;

internal static class RuleArtifactChecks
{
    internal static async Task Run(Action<bool, string> check)
    {
        var artifact = TaskRuleArtifact.Current;
        TaskRuleArtifact.Validate(artifact);
        check(artifact.Rules.Length == 40 && artifact.Rules.Count(r => r.Enabled) == 38,
            "Deployment artifact contains all 40 exported UI rules, with 38 active after correction.");
        check(artifact.Rules.Where(r => r.Enabled).All(r => r.Configuration.SchemaVersion == 2),
            "Every active artifact rule uses the extended query structure.");
        check(artifact.Rules.Where(r => r.Code.StartsWith("MIG-R-08-deal")).All(r => r.Configuration.DeduplicationFields.Contains("stage.id")),
            "Ownership-stage rules use the matching linked stage in their case key.");
        await using var db = new SalesPlattformDbContext(new DbContextOptionsBuilder<SalesPlattformDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        ((IPlatformTenantDbContext)db).SetPlatformTenant(artifact.TenantId, true);
        check((await TaskRuleGoals.OptionsAsync(db, default)).Length == 0, "Empty DB does not invent selectable default rules.");
        check(await TaskRuleEngine.MaterializeAsync(db, DateTimeOffset.UtcNow, default) == 0 && !await db.SalesRuleDefinitions.AnyAsync(),
            "An ordinary task run cannot seed hidden rules into an empty database.");
        var source = artifact.Rules.Single(r => r.Code == "MIG-R-14-deal-acquisition");
        var existingId = Guid.NewGuid();
        var existing = new SalesRuleDefinition { Id = existingId, TenantId = artifact.TenantId, Code = source.Code,
            Name = "Individuell bearbeitet", AutomationMode = TaskRuleEngine.Mode, IsEnabled = false, Version = 15,
            ParametersJson = JsonSerializer.Serialize(source.Configuration with { DeduplicationFields = [] }), UpdatedBy = "employee" };
        var extra = new SalesRuleDefinition { Id = Guid.NewGuid(), TenantId = artifact.TenantId, Code = "USR-extra",
            Name = "Additional rule", AutomationMode = TaskRuleEngine.Mode, IsEnabled = true, Version = 1,
            ParametersJson = JsonSerializer.Serialize(source.Configuration) };
        db.AddRange(existing, extra); await db.SaveChangesAsync();
        var before = TaskRuleService.RuleState([existing, extra]);
        check(await TaskRuleService.ApplyDefaultsAsync(db, artifact, "test-admin", default) == 41,
            "Explicit restore writes all artifact rules and disables additional rules.");
        check(existing.Id == existingId && existing.Version == 16 && existing.Name == source.DisplayName
            && existing.UpdatedBy == "test-admin", "Restore preserves existing rule identities and advances live versions, independent of origin/author.");
        check(!extra.IsEnabled && extra.Version == 2 && await db.SalesRuleDefinitions.CountAsync() == 41,
            "Additional rules remain as editable inactive history rather than being deleted.");
        check(before != TaskRuleService.RuleState(await db.SalesRuleDefinitions.ToArrayAsync()), "Concurrent rule changes invalidate a restore preview fingerprint.");
        check(await TaskRuleService.ApplyDefaultsAsync(db, artifact, "test-admin", default) == 0,
            "Restoring the same artifact twice is idempotent and does not bump versions.");
        check(!await db.SalesWorkItems.AnyAsync(), "Restoring rule definitions does not create or delete tasks directly.");
        // Mutually exclusive renewal rules must close the regular case and create a separate urgent case.
        foreach (var rule in await db.SalesRuleDefinitions.ToArrayAsync()) rule.IsEnabled = rule.Code is "DEFAULT-RENEWAL" or "MIG-R-06-contract-customer";
        var now = new DateTimeOffset(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);
        var customer = new SalesCustomer { Id = Guid.NewGuid(), TenantId = artifact.TenantId, Name = "Renewal", Status = "active" };
        var contract = new SalesContract { Id = Guid.NewGuid(), TenantId = artifact.TenantId, CustomerId = customer.Id,
            Status = "active", EndAt = now.AddDays(80) };
        db.AddRange(customer, contract, new SalesDeal { Id = Guid.NewGuid(), TenantId = artifact.TenantId,
            CustomerId = customer.Id, Name = "Won deal", Status = "won" });
        await db.SaveChangesAsync();
        check(await TaskRuleEngine.MaterializeAsync(db, now, default) == 1,
            "Renewal artifact creates one task in the 90-day window.");
        var renewal = await db.SalesWorkItems.SingleAsync();
        var renewalKey = renewal.GenerationKey;
        check(renewal.PriorityScore == 90, "Renewal starts at priority 90.");
        var regularConfig = artifact.Rules.Single(r => r.Code == "DEFAULT-RENEWAL").Configuration;
        var urgentConfig = artifact.Rules.Single(r => r.Code == "MIG-R-06-contract-customer").Configuration;
        var graph = await TaskRuleGraph.LoadAsync(db, now, default);
        foreach (var elapsed in new[] { -10d, 0d, 49.999d, 50d, 60d, 80d, 80.001d })
        {
            var at = now.AddDays(elapsed);
            var regular = graph.Match(regularConfig, at, default).Length;
            var urgent = graph.Match(urgentConfig, at, default).Length;
            check(regular + urgent <= 1, $"Renewal intervals cannot overlap at elapsed day {elapsed}.");
        }
        check(graph.Match(regularConfig, now.AddDays(50), default).Length == 0
            && graph.Match(urgentConfig, now.AddDays(50), default).Length == 1,
            "Exactly 30 days remaining belongs only to the urgent rule.");
        check(await TaskRuleEngine.MaterializeAsync(db, now.AddDays(50), default) == 1
            && renewal.Status == "resolved" && renewal.PriorityScore == 90,
            "At 30 days the first task closes and a new urgent task is created.");
        var urgentTask = await db.SalesWorkItems.SingleAsync(w => w.Status == "open");
        check(urgentTask.PriorityScore == 100 && urgentTask.GenerationKey != renewalKey && urgentTask.Id != renewal.Id,
            "The urgent task has its own identity and priority 100.");
        check(await TaskRuleEngine.MaterializeAsync(db, now.AddDays(60), default) == 0
            && await db.SalesWorkItems.CountAsync() == 2, "Repeated urgent evaluations do not duplicate either task.");
        ((IPlatformTenantDbContext)db).SetPlatformTenant(Guid.NewGuid(), true);
        var rejected = false;
        try { await TaskRuleService.ApplyDefaultsAsync(db, artifact, "test-admin", default); }
        catch (UnauthorizedAccessException) { rejected = true; }
        check(rejected && !await db.SalesRuleDefinitions.AnyAsync(), "Tenant-specific artifact cannot overwrite another tenant's rules.");
    }
}

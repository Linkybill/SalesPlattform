using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Services;

internal static class GenerationChecks
{
    internal static async Task Run(SalesPlattformDbContext db, Action<bool, string> check)
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var old in TaskRuleDefaults.LegacyDefinitions)
            db.SalesRuleDefinitions.Add(new SalesRuleDefinition { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
                Code = old.Code, Name = old.Title, Description = old.Description, Version = 4, IsEnabled = true,
                AutomationMode = TaskRuleEngine.Mode, ParametersJson = JsonSerializer.Serialize(old.Configuration) });
        var custom = new SalesRuleDefinition { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, Code = "CUSTOM-OLD",
            Name = "Angepasste Altdefinition", Version = 9, IsEnabled = true, AutomationMode = TaskRuleEngine.Mode,
            ParametersJson = JsonSerializer.Serialize(TaskRuleDefaults.LegacyDefinitions[0].Configuration with { Priority = 15 }) };
        db.Add(custom); await db.SaveChangesAsync();
        var original = custom.ParametersJson;
        var ids = await db.SalesRuleDefinitions.ToDictionaryAsync(r => r.Code, r => r.Id);
        await TaskRuleDefaults.EnsureAsync(db, default);
        var definitions = await db.SalesRuleDefinitions.ToDictionaryAsync(r => r.Code);
        check(definitions.All(p => p.Value.Id == ids[p.Key]), "Upgrading defaults preserves stable IDs and profile mappings.");
        check(definitions["DEFAULT-COLD-CALL"].IsEnabled && TaskRuleEngine.Read(definitions["DEFAULT-COLD-CALL"]).Source == "lead",
            "Known cold-call selector upgrades to CRM generation.");
        check(!definitions["DEFAULT-FOLLOW-UP"].IsEnabled && !custom.IsEnabled && custom.ParametersJson == original,
            "Untranslatable selectors remain intact and inactive, rather than inventing CRM criteria.");
        var versions = definitions.ToDictionary(p => p.Key, p => p.Value.Version);
        await TaskRuleDefaults.EnsureAsync(db, default);
        check(definitions.All(p => p.Value.Version == versions[p.Key]), "Default conversion is idempotent.");
        var customer = new SalesCustomer { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, Name = "Bestand" };
        var prospect = new SalesCustomer { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, Name = "Interessent" };
        db.AddRange(customer, prospect, new SalesDeal { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
            Name = "Abschluss", CustomerId = customer.Id, Status = "won" });
        SalesContract Contract(Guid customerId, int days) => new() { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
            CustomerId = customerId, ContractNumber = Guid.NewGuid().ToString(), Status = "active", EndAt = now.AddDays(days) };
        var renewal = Contract(customer.Id, 30);
        db.AddRange(renewal, Contract(customer.Id, -1), Contract(customer.Id, 120), Contract(prospect.Id, 30));
        var cold = new SalesLead { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, Name = "Neu", Phone = "123" };
        var stale = new SalesLead { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, Name = "Inaktiv", Phone = "123", LastContactAt = now.AddDays(-100) };
        db.AddRange(cold, stale);
        await db.SaveChangesAsync();
        check(!await db.SalesWorkItems.AnyAsync() && !await db.SalesTaskGoalPlans.AnyAsync(), "Generation starts without existing tasks or distribution rules.");
        check(await TaskRuleEngine.MaterializeAsync(db, now, default) == 3, "CRM defaults create cold, reactivation and renewal tasks independently of plans.");
        var work = await db.SalesWorkItems.Include(w => w.Relations).ToArrayAsync();
        check(work.Single(w => w.SourceRuleCode == "DEFAULT-RENEWAL").Relations.Single().TargetId == renewal.Id,
            "Renewal uses real contract dates and excludes expired, distant and acquisition contracts.");
        check(await TaskRuleEngine.MaterializeAsync(db, now, default) == 0, "Running generation again does not duplicate the pool.");
        check((await TaskRuleGoals.OptionsAsync(db, default)).Select(o => o.Key).ToHashSet().SetEquals(["DEFAULT-COLD-CALL", "DEFAULT-REACTIVATION"]),
            "Distribution exposes only named acquisition generators, never care or archived selectors.");
    }
}

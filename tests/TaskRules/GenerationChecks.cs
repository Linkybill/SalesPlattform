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
        var owner = new SalesOwner { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, DisplayName = "CRM owner" };
        db.Add(owner);
        var customer = new SalesCustomer { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, Name = "Bestand", OwnerId = owner.Id };
        var prospect = new SalesCustomer { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, Name = "Interessent" };
        db.AddRange(customer, prospect, new SalesDeal { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
            Name = "Abschluss", CustomerId = customer.Id, Status = "won" });
        SalesContract Contract(Guid customerId, int days) => new() { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
            CustomerId = customerId, ContractNumber = Guid.NewGuid().ToString(), Status = "active", EndAt = now.AddDays(days) };
        var renewal = Contract(customer.Id, 30);
        db.AddRange(renewal, Contract(customer.Id, -1), Contract(customer.Id, 120), Contract(prospect.Id, 30));
        var cold = new SalesLead { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, Name = "Neu", Phone = "123", OwnerId = owner.Id };
        var stale = new SalesLead { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, Name = "Inaktiv", Phone = "123", LastContactAt = now.AddDays(-100) };
        db.AddRange(cold, stale);
        await db.SaveChangesAsync();
        check(!await db.SalesWorkItems.AnyAsync() && !await db.SalesTaskGoalPlans.AnyAsync(), "Generation starts without existing tasks or distribution rules.");
        check(await TaskRuleEngine.MaterializeAsync(db, now, default) == 3, "CRM defaults create cold, reactivation and renewal tasks independently of plans.");
        var work = await db.SalesWorkItems.Include(w => w.Relations).ToArrayAsync();
        check(work.Single(w => w.SourceRuleCode == "DEFAULT-COLD-CALL").OwnerId == null
            && !await db.SalesTaskAssignments.AnyAsync(), "Acquisition generation ignores CRM ownership and leaves assignment to distribution.");
        check(work.Single(w => w.SourceRuleCode == "DEFAULT-RENEWAL").OwnerId == owner.Id,
            "Customer generation retains CRM ownership.");
        var graphLead = new SalesLead { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
            Name = "Graph acquisition", Phone = "456", OwnerId = owner.Id };
        db.Add(graphLead); await db.SaveChangesAsync();
        check(await TaskRuleGraphEngine.MaterializeAsync(db, now, default) == 1,
            "Graph generation creates an additional acquisition task.");
        var graphWork = await db.SalesWorkItems.SingleAsync(w => w.Relations.Any(r => r.TargetId == graphLead.Id));
        check(graphWork.OwnerId == null, "Graph acquisition generation does not copy the CRM owner.");
        await TaskRuleGraphEngine.MaterializeAsync(db, now, default);
        check(graphWork.OwnerId == null, "Graph reevaluation leaves acquisition ownership unassigned.");
        graphWork.Status = "completed"; await db.SaveChangesAsync();
        check(work.Single(w => w.SourceRuleCode == "DEFAULT-RENEWAL").Relations.Single().TargetId == renewal.Id,
            "Renewal uses real contract dates and excludes expired, distant and acquisition contracts.");
        check(await TaskRuleEngine.MaterializeAsync(db, now, default) == 0, "Running generation again does not duplicate the pool.");
        check((await TaskRuleGoals.OptionsAsync(db, default)).Select(o => o.Key).ToHashSet().SetEquals(["DEFAULT-COLD-CALL", "DEFAULT-REACTIVATION"]),
            "Distribution exposes only named acquisition generators, never care or archived selectors.");
        var renewalRule = definitions["DEFAULT-RENEWAL"];
        var renewalConfig = TaskRuleEngine.Read(renewalRule);
        check(renewalConfig.DeduplicationFields.SequenceEqual(["contractEnd"]), "Renewal default explicitly keys occurrences by contract end.");
        var firstRenewal = work.Single(w => w.SourceRuleCode == renewalRule.Code);
        var frozenEnd = firstRenewal.GenerationContractEndAt;
        firstRenewal.Status = "completed"; firstRenewal.CompletedAt = now;
        await db.SaveChangesAsync();
        check(!await TaskRuleEngine.Available(db, renewalRule, renewalConfig, now).AnyAsync(), "Completing renewal does not regenerate the same contract/end combination.");
        renewal.EndAt = now.AddDays(365); await db.SaveChangesAsync();
        check(!await TaskRuleEngine.Available(db, renewalRule, renewalConfig, now).AnyAsync(), "A new key still must satisfy the 90-day filter.");
        check(await TaskRuleEngine.MaterializeAsync(db, now.AddDays(300), default) == 1,
            "The renewed contract gets exactly one new task once its new end enters the horizon.");
        var renewals = await db.SalesWorkItems.Where(w => w.SourceRuleCode == renewalRule.Code).ToArrayAsync();
        var secondRenewal = renewals.Single(w => w.Id != firstRenewal.Id);
        check(renewals.Length == 2 && firstRenewal.Status == "completed" && firstRenewal.GenerationContractEndAt == frozenEnd
            && firstRenewal.GenerationKey != secondRenewal.GenerationKey, "Completed history and its snapshot stay immutable; new occurrence has a different identity.");
        check(await TaskRuleEngine.MaterializeAsync(db, now.AddDays(300), default) == 0, "Repeated runs cannot duplicate the new occurrence.");
        renewal.EndAt = now.AddDays(370); await db.SaveChangesAsync();
        check(await TaskRuleEngine.Available(db, renewalRule, renewalConfig, now.AddDays(300)).AnyAsync(), "A different case key is available even while the previous case is open.");
        secondRenewal.Status = "completed"; await db.SaveChangesAsync();
        check(await TaskRuleEngine.Available(db, renewalRule, renewalConfig, now.AddDays(300)).CountAsync() == 1,
            "Preview exposes a new occurrence after the previous one completes.");
        renewal.EndAt = frozenEnd; await db.SaveChangesAsync();
        check(!await TaskRuleEngine.Available(db, renewalRule, renewalConfig, now).AnyAsync(), "Returning to an old key does not recreate its completed occurrence.");
        var coldRule = definitions["DEFAULT-COLD-CALL"];
        var coldWork = work.Single(w => w.SourceRuleCode == coldRule.Code);
        coldWork.Status = "completed"; await db.SaveChangesAsync();
        check(!await TaskRuleEngine.Available(db, coldRule, TaskRuleEngine.Read(coldRule), now).AnyAsync(), "Default without extra fields remains once per CRM record.");
        var contactConfig = TaskRuleEngine.Read(definitions["DEFAULT-REACTIVATION"]) with { DeduplicationFields = ["lastContact", "status"] };
        var row = new TaskRuleRow { Id = stale.Id, LastContactAt = now, Status = "open" };
        check(TaskRuleEngine.GenerationKey(db.CurrentTenantId, coldRule.Id, contactConfig, row)
            == TaskRuleEngine.GenerationKey(db.CurrentTenantId, coldRule.Id, contactConfig with { DeduplicationFields = ["status", "lastContact"] }, row),
            "Field ordering does not change the generated key.");
        var invalid = false;
        try { TaskRuleEngine.Validate(contactConfig with { DeduplicationFields = ["contractEnd"] }); } catch (ArgumentException) { invalid = true; }
        check(invalid, "Server rejects fields incompatible with the selected source.");
        var reactivationRule = definitions["DEFAULT-REACTIVATION"];
        reactivationRule.ParametersJson = JsonSerializer.Serialize(contactConfig);
        work.Single(w => w.SourceRuleCode == reactivationRule.Code).Status = "completed";
        stale.LastContactAt = now.AddDays(-95);
        await db.SaveChangesAsync();
        check(await TaskRuleEngine.MaterializeAsync(db, now, default, new HashSet<string> { reactivationRule.Code }) == 1,
            "A configurable last-contact/status combination produces a new contact case independently of contract renewals.");
        foreach (var task in await db.SalesWorkItems.Where(w => w.SourceRuleCode == reactivationRule.Code).ToArrayAsync()) task.Status = "completed";
        await db.SaveChangesAsync();
        check(await TaskRuleEngine.MaterializeAsync(db, now, default, new HashSet<string> { reactivationRule.Code }) == 0,
            "Completed contact cases also suppress repeated generation.");
        var duplicate = new SalesWorkItem { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, WorkItemChainId = Guid.NewGuid(),
            Title = "Duplicate", Status = "open", WorkItemType = "custom-task:TEST", GenerationKey = firstRenewal.GenerationKey };
        db.Add(duplicate);
        var rejectedDuplicate = false;
        try { await db.SaveChangesAsync(); } catch (DbUpdateException) { rejectedDuplicate = true; db.Entry(duplicate).State = EntityState.Detached; }
        check(rejectedDuplicate, "Database uniqueness prevents duplicate case keys even outside the regular generation loop.");
    }
}

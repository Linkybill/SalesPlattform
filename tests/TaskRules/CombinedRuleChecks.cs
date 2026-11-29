using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Services;

internal static class CombinedRuleChecks
{
    internal static async Task Run(SalesPlattformDbContext db, Action<bool, string> check)
    {
        var tenant = db.CurrentTenantId; var now = DateTimeOffset.UtcNow;
        var owner = new SalesOwner { Id = Guid.NewGuid(), TenantId = tenant, DisplayName = "CRM owner" };
        var customer = new SalesCustomer { Id = Guid.NewGuid(), TenantId = tenant, Name = "Bestand", OwnerId = owner.Id, LastContactAt = now.AddDays(-40) };
        var prospect = new SalesCustomer { Id = Guid.NewGuid(), TenantId = tenant, Name = "Akquise", LastContactAt = now.AddDays(-40) };
        var pipeline = new SalesPipeline { Id = Guid.NewGuid(), TenantId = tenant, Key = "test", Name = "Test" };
        var otherPipeline = new SalesPipeline { Id = Guid.NewGuid(), TenantId = tenant, Key = "other", Name = "Other" };
        var won = new SalesDeal { Id = Guid.NewGuid(), TenantId = tenant, Name = "Won", CustomerId = customer.Id, PipelineId = otherPipeline.Id, Status = "won" };
        var open = new SalesDeal { Id = Guid.NewGuid(), TenantId = tenant, Name = "Open", CustomerId = customer.Id, PipelineId = pipeline.Id, Status = "open" };
        var lead = new SalesLead { Id = Guid.NewGuid(), TenantId = tenant, Name = "Contact", CustomerId = customer.Id, Phone = "123" };
        db.AddRange(owner, customer, prospect, pipeline, otherPipeline, won, open, lead);
        await db.SaveChangesAsync();
        var combined = new TaskRuleConfiguration("customer", "customer", 90,
            [[new("lastContact", "olderThan", "30", "customer"), new("pipeline", "eq", pipeline.Id.ToString(), "deal"), new("status", "eq", "open", "deal"), new("phone", "present", "", "lead")]]);
        check((await TaskRuleEngine.Query(db, combined, now).Select(r => r.Id).ToArrayAsync()).SequenceEqual([customer.Id]), "Customer + related deal + related lead filters execute together in PostgreSQL.");
        var wrongRow = combined with { Groups = [[new("pipeline", "eq", pipeline.Id.ToString(), "deal"), new("status", "eq", "won", "deal")]] };
        check(!await TaskRuleEngine.Query(db, wrongRow, now).AnyAsync(), "Pipeline and status must match the same related deal, not different deals.");
        var all = combined with { Groups = [[new("lastContact", "present", "")], [new("status", "neq", "impossible")]] };
        check((await TaskRuleEngine.Query(db, all, now).Select(r => r.Id).ToArrayAsync()).SequenceEqual([customer.Id]), "OR groups cannot bypass the mandatory customer scope.");
        check((await TaskRuleEngine.Query(db, all with { Scope = "acquisition" }, now).Select(r => r.Id).ToArrayAsync()).SequenceEqual([prospect.Id]), "A won deal excludes the entire customer from acquisition despite another open deal.");
        check(!await TaskRuleEngine.Query(db, combined with { Scope = "acquisition", Source = "lead" }, now).AnyAsync(), "Customer classification follows lead linkage too.");
        var saved = await TaskRuleService.SaveToDatabaseAsync(db, null, new("Kontakt überfällig", 0, combined, "Kundenkontakt und Pipeline kombinieren"), "test", default);
        var serialized = JsonSerializer.Serialize(saved, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        check(serialized.Contains("\"displayName\"") && !serialized.Contains("\"category\"") && !serialized.Contains("\"taskTitle\""), "Rule API has only displayName and no separate category/title.");
        var rule = await db.SalesRuleDefinitions.SingleAsync(r => r.Id == saved.Id); rule.IsEnabled = true; await db.SaveChangesAsync();
        check(!await db.SalesTaskGoalPlans.AnyAsync(), "Care generation fixture has no plans.");
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now, default) == 1, "Customer rule generates and persists assignment without profiles, quotas or schedules.");
        var member = Guid.NewGuid();
        await CustomerOwnershipService.ReconcileAsync(db, [new(owner.Id, member, "primary")], now, default);
        var assignment = await db.SalesTaskAssignments.SingleAsync();
        check(assignment.MembershipId == member && assignment.CustomerId == customer.Id && assignment.RuleScope == "customer" && assignment.RuleCode == saved.Code, "Care assignment persists the mapped CRM customer owner and originating rule.");
        check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now, default) == 0, "Repeated customer generation does not duplicate tasks.");
        check(!(await TaskRuleGoals.OptionsAsync(db, default)).Any(r => r.Key == saved.Code), "Customer rules are excluded from quota choices.");
        var rejected = false;
        try { await TaskRuleGoals.ValidateAsync(db, [new(saved.Code, 10)], default); } catch (ArgumentException) { rejected = true; }
        check(rejected, "Server rejects care-rule quotas, not just the UI.");
        won.Status = "lost"; await db.SaveChangesAsync();
        await CustomerOwnershipService.ReconcileAsync(db, [new(owner.Id, member, "primary")], now, default);
        await TaskRuleEngine.MaterializeAsync(db, now, default);
        check((await db.SalesWorkItems.SingleAsync(w => w.Id == assignment.WorkItemId)).Status == "resolved", "Open care assignment is retired when the customer no longer has a won deal.");
        var legacy = new SalesRuleDefinition { Code = "legacy", Name = "Legacy", AutomationMode = TaskRuleEngine.Mode, ParametersJson = "{\"Source\":\"work-item\",\"Category\":\"renewal-conversation\",\"TaskTitle\":\"Old\",\"Priority\":70,\"Groups\":[[{\"Field\":\"status\",\"Operator\":\"eq\",\"Value\":\"open\"}]]}" };
        check(TaskRuleEngine.Read(legacy).Scope == "customer" && TaskRuleEngine.Read(legacy).Groups[0][0].Entity == "target", "Old stored definitions migrate semantically without losing conditions.");
    }
}

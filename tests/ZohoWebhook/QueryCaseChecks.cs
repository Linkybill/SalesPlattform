using System.Text.Json;
using IdentityPlatform.Shared.Database;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Services;

internal static class QueryCaseChecks
{
    internal static async Task Run(Action<bool, string> check)
    {
        var now = new DateTimeOffset(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);
        var tenant = Guid.NewGuid(); var filter = Guid.NewGuid(); var customerId = Guid.NewGuid();
        var root = new TaskRuleGraph.Row("customer", customerId, new() { ["id"] = customerId });
        TaskRuleGraph.Row Contract(string status, int days) => new("contract", Guid.NewGuid(), new() {
            ["customerId"] = customerId, ["status"] = status, ["endAt"] = now.AddDays(days) });
        var first = Contract("active", 10); var second = Contract("active", 20); var excluded = Contract("closed", 30);
        var graph = new TaskRuleGraph(); graph.Rows["customer"] = [root]; graph.Rows["contract"] = [first, second, excluded]; graph.Rows["deal"] = [];
        var config = new TaskRuleConfiguration("customer", "acquisition", 50, [[new("status", "eq", "active", "contracts")]]) {
            SchemaVersion = 2, Bindings = [new("contracts", "contract", "target", "customerId", true)],
            DeduplicationFields = ["contracts.endAt"] };
        TaskRuleGraphValidation.Validate(config);
        string Key(TaskRuleConfiguration? c = null) => TaskRuleGraphEngine.Key(tenant, filter, c ?? config, root, graph, now);
        var original = Key();
        check(graph.Match(config, now, default).Length == 1 && graph.CaseValues(config, root, "contracts.endAt", now).Length == 2,
            "Query case contains only the matching linked contracts.");
        graph.Rows["contract"] = [excluded, second, first];
        check(Key() == original, "Database result ordering cannot change the case key.");
        excluded.Values["endAt"] = now.AddYears(1); root.Values["name"] = "Renamed";
        check(Key() == original, "Unmatched records and unselected fields cannot change the case key.");
        check(Key(config with { Groups = [config.Groups[0], config.Groups[0]] }) == original,
            "Duplicate OR groups do not duplicate witnesses or change the case.");
        first.Values["endAt"] = now.AddDays(11);
        check(Key() != original, "A selected value on a linked source changes the case.");
        first.Values["endAt"] = now.AddDays(10);
        graph.Rows["contract"] = [second, excluded];
        check(Key() != original, "Removing a matching linked record changes the aggregate case.");
        graph.Rows["contract"] = [first, second, excluded];
        var negative = config with { Bindings = [config.Bindings[0] with { Quantifier = "none" }] };
        var rejected = false;
        try { TaskRuleGraphValidation.Validate(negative); } catch (ArgumentException) { rejected = true; }
        check(rejected, "No-match relationships cannot be used as case-value sources.");
        rejected = false;
        try { TaskRuleGraphValidation.Validate(config with { DeduplicationFields = ["unknown.endAt"] }); }
        catch (ArgumentException) { rejected = true; }
        check(rejected, "Unknown aliases are rejected rather than becoming a constant null key.");
        var unchanged = config with { DeduplicationFields = ["id"] };
        check(Key(unchanged) == TaskRuleGraphEngine.Key(tenant, filter, unchanged, root),
            "Existing root-only keys remain byte-for-byte compatible.");

        var product = new TaskRuleGraph.Row("product", Guid.NewGuid(), new() { ["name"] = "Relevant" });
        var otherProduct = new TaskRuleGraph.Row("product", Guid.NewGuid(), new() { ["name"] = "Other" });
        graph.Rows["product"] = [product, otherProduct];
        first.Values["productId"] = otherProduct.Id; second.Values["productId"] = product.Id;
        var nested = config with { Bindings = [config.Bindings[0], new("product", "product", "contracts", "productId")],
            DeduplicationFields = ["product.name"], Groups = [[new("status", "eq", "active", "contracts"), new("name", "eq", "Relevant", "product")]] };
        TaskRuleGraphValidation.Validate(nested);
        var nestedValues = graph.CaseValues(nested, root, "product.name", now);
        check(nestedValues.Length == 1 && nestedValues[0].Contains(second.Id.ToString()) && !nestedValues[0].Contains(first.Id.ToString()),
            "Nested case values preserve correlation with the parent record that actually matches.");
        check(graph.CaseValues(config with { Groups = [[new("status", "eq", "missing-root-value"), config.Groups[0][0]]] }, root, "contracts.endAt", now).Length == 0,
            "A failed root condition excludes otherwise matching child witnesses.");

        await using var db = new SalesPlattformDbContext(new DbContextOptionsBuilder<SalesPlattformDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        ((IPlatformTenantDbContext)db).SetPlatformTenant(tenant, true);
        var customer = new SalesCustomer { Id = customerId, TenantId = tenant, Name = "Customer", Status = "active" };
        var contract = new SalesContract { Id = first.Id, TenantId = tenant, CustomerId = customerId, Status = "active", EndAt = now.AddDays(10) };
        var rule = new SalesRuleDefinition { Id = filter, TenantId = tenant, Code = "QUERY-CASE", Name = "Contract case",
            AutomationMode = TaskRuleEngine.Mode, IsEnabled = true, Version = 1, ParametersJson = JsonSerializer.Serialize(config) };
        db.AddRange(customer, contract, rule); await db.SaveChangesAsync();
        check(await TaskRuleEngine.MaterializeAsync(db, now, default) == 1, "Create a query-wide rule case.");
        var task = await db.SalesWorkItems.SingleAsync();
        check(await TaskRuleEngine.MaterializeAsync(db, now.AddMinutes(5), default) == 0,
            "A repeated evaluation does not duplicate the same query case.");
        contract.EndAt = now.AddDays(20); await db.SaveChangesAsync();
        var updatedGraph = await TaskRuleGraph.LoadAsync(db, now, default);
        check(TaskRuleGraphEngine.Available(rule, config, updatedGraph.Match(config, now, default), [task], updatedGraph, now).Length == 1,
            "Preview recognizes a replacement case even while the former case is open.");
        check(await TaskRuleEngine.MaterializeAsync(db, now.AddMinutes(10), default) == 1 && task.Status == "resolved",
            "Changed linked value closes the old case and creates one replacement.");
        contract.Status = "closed"; await db.SaveChangesAsync();
        check(await TaskRuleEngine.MaterializeAsync(db, now.AddMinutes(15), default) == 0
            && await db.SalesWorkItems.AllAsync(w => w.Status == "resolved"),
            "A vanished query match closes the case regardless of unchanged selected values.");

        var old = new TaskRuleConfiguration("deal", "acquisition", 50, [[new("status", "eq", "lost"),
            new("lossReason", "contains", "budget"), new("effectiveLostAt", "olderThan", "90")]]) {
            SchemaVersion = 2, DeduplicationFields = ["effectiveLostAt"], DueField = "effectiveLostAt" };
        var upgraded = TaskRuleArtifact.Current.Rules.Single(r => r.Code == "MIG-R-14-deal-acquisition").Configuration;
        check(upgraded.DeduplicationFields.SequenceEqual(["reactivationAnchorAt"])
            && upgraded.Groups[0].Any(c => c.Field == "reactivationAnchorAt"), "Artifact reactivation uses the same contact-aware date for identity and condition.");
        var deal = new SalesDeal { Id = Guid.NewGuid(), TenantId = tenant, CustomerId = customerId, Name = "Lost deal",
            Status = "lost", LossReason = "budget", ClosingAt = now.AddDays(-120) };
        db.Add(deal); customer.LastContactAt = now.AddDays(-100); await db.SaveChangesAsync();
        var before = await TaskRuleGraph.LoadAsync(db, now, default);
        check(before.Match(upgraded, now, default).Length == 1, "Old loss and old contact satisfy the reactivation waiting period.");
        customer.LastContactAt = now; await db.SaveChangesAsync();
        var after = await TaskRuleGraph.LoadAsync(db, now, default);
        check(after.Match(upgraded, now, default).Length == 0, "A new customer contact ends reactivation even when ClosingAt is unchanged.");
        check(after.Match(upgraded, now.AddDays(91), default).Length == 1,
            "Reactivation is possible again after the configured contact pause.");
    }
}

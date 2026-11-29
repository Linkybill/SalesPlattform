using System.Text.Json;
using IdentityPlatform.Shared.Database;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Services;

internal static class IndependentRuleChecks
{
    internal static async Task Run(Action<bool, string> check)
    {
        foreach (var version in new[] { 1, 2 })
        {
            await using var db = new SalesPlattformDbContext(new DbContextOptionsBuilder<SalesPlattformDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
            var tenant = Guid.NewGuid(); var now = DateTimeOffset.UtcNow;
            ((IPlatformTenantDbContext)db).SetPlatformTenant(tenant, true);
            var customer = new SalesCustomer { Id = Guid.NewGuid(), TenantId = tenant, Name = "Same customer", Status = "active" };
            db.AddRange(customer, new SalesDeal { Id = Guid.NewGuid(), TenantId = tenant, CustomerId = customer.Id, Name = "Won", Status = "won" });
            var config = new TaskRuleConfiguration("customer", "customer", 50, [[new("lastContact", "missing", "")]]) { SchemaVersion = version };
            var first = new SalesRuleDefinition { Id = Guid.NewGuid(), TenantId = tenant, Code = "RULE-A", Name = "First",
                AutomationMode = TaskRuleEngine.Mode, IsEnabled = true, Version = 1, ParametersJson = JsonSerializer.Serialize(config) };
            var second = new SalesRuleDefinition { Id = Guid.NewGuid(), TenantId = tenant, Code = "RULE-B", Name = "Second",
                AutomationMode = TaskRuleEngine.Mode, IsEnabled = true, Version = 1, ParametersJson = JsonSerializer.Serialize(config with { Priority = 90 }) };
            db.AddRange(first, second); await db.SaveChangesAsync();
            check(await TaskRuleEngine.MaterializeAsync(db, now, default) == 2,
                $"Schema {version}: both matching rules create their own task for the same customer.");
            var tasks = await db.SalesWorkItems.ToArrayAsync();
            check(tasks.Select(t => t.GenerationKey).Distinct().Count() == 2 && tasks.All(t => t.Status == "open"),
                "Rule IDs keep independent case keys distinct without closing either task.");
            check(await SalesTaskPlanningService.GenerateCustomerTasksAsync(db, now, default) == 2,
                "Both independent tasks can be assigned on the same day.");
            check(await TaskRuleEngine.MaterializeAsync(db, now.AddMinutes(5), default) == 0
                && await SalesTaskPlanningService.GenerateCustomerTasksAsync(db, now, default) == 0,
                "Repeated runs duplicate neither cases nor assignments.");
            var third = new SalesRuleDefinition { Id = Guid.NewGuid(), TenantId = tenant, Code = "RULE-C", Name = "Third",
                AutomationMode = TaskRuleEngine.Mode, IsEnabled = true, Version = 1, ParametersJson = JsonSerializer.Serialize(config) };
            db.Add(third); await db.SaveChangesAsync();
            check(await TaskRuleEngine.MaterializeAsync(db, now.AddMinutes(10), default) == 1
                && await SalesTaskPlanningService.GenerateCustomerTasksAsync(db, now.AddMinutes(10), default) == 1,
                "Existing assigned tasks do not reserve the customer against another rule.");
        }
    }
}

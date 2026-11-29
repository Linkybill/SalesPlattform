using System.Text.Json;
using IdentityPlatform.Shared.Database;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Services;
using SalesPlattform.Backend.Integrations.Abstractions;
using SalesPlattform.Backend.Integrations.Repositories;

internal static class RuleTaskLifecycleChecks
{
    internal static async Task Run(Action<bool, string> check)
    {
        foreach (var schemaVersion in new[] { 1, 2 })
        {
        var now = DateTimeOffset.UtcNow;
        var tenant = Guid.NewGuid();
        await using var db = new SalesPlattformDbContext(new DbContextOptionsBuilder<SalesPlattformDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        ((IPlatformTenantDbContext)db).SetPlatformTenant(tenant, true);
        var lead = new SalesLead { Id = Guid.NewGuid(), TenantId = tenant, Name = "Lifecycle", Phone = "123", Status = "open" };
        var config = new TaskRuleConfiguration("lead", "acquisition", 50, [[new("phone", "present", "")]])
            { SchemaVersion = schemaVersion, DeduplicationFields = ["status"] };
        var rule = new SalesRuleDefinition { Id = Guid.NewGuid(), TenantId = tenant, Code = "LIFECYCLE", Name = "Test rule",
            IsEnabled = true, Version = 1, AutomationMode = TaskRuleEngine.Mode, ParametersJson = JsonSerializer.Serialize(config) };
        db.AddRange(lead, rule); await db.SaveChangesAsync();
        check(await TaskRuleEngine.MaterializeAsync(db, now, default) == 1, "Create initial case.");
        var first = await db.SalesWorkItems.SingleAsync();
        var assignment = new SalesTaskAssignment { Id = Guid.NewGuid(), TenantId = tenant, WorkItemId = first.Id,
            TargetType = "lead", TargetId = lead.Id, TaskType = "test", Title = first.Title, RuleScope = "acquisition",
            MembershipId = Guid.NewGuid(), AssignedOn = DateOnly.FromDateTime(now.Date) };
        var activity = new SalesActivity { Id = Guid.NewGuid(), TenantId = tenant, ActivityType = "task", Subject = first.Title, OccurredAt = now };
        db.AddRange(assignment, activity, new IntegrationEntityLink { Id = Guid.NewGuid(), TenantId = tenant,
            ProviderKey = "test", ConnectionKey = "default", EntityType = "activity", ExternalId = "task-1",
            InternalEntityType = "activity", InternalEntityId = activity.Id, WorkItemId = first.Id });
        await db.SaveChangesAsync();
        var repository = new SalesCrmRepositoryFactory().Create(db);
        var inbound = new CrmCanonicalActivity("test", "default", "task-1", JsonSerializer.SerializeToElement(new { }), now,
            now.AddMinutes(1), "task", "CRM changed title", now, null, null, null, null, null, "Completed", null, []);
        await repository.UpsertAsync(inbound, Guid.NewGuid(), 20, default); await db.SaveChangesAsync();
        check(first.Status == "open" && assignment.CrmCompletedAt == null && activity.Subject == first.Title,
            "CRM completion and title changes cannot modify a rule-owned task or assignment.");
        check(await TaskRuleEngine.MaterializeAsync(db, now.AddMinutes(1), default) == 0 && first.Status == "open",
            "Same key remains open without duplication.");
        lead.Status = "contacted"; await db.SaveChangesAsync();
        check(await TaskRuleEngine.MaterializeAsync(db, now.AddMinutes(2), default) == 1,
            "A changed case key closes the assigned old occurrence and creates the new occurrence.");
        check(first.Status == "resolved" && first.CompletedAt != null && first.Reason!.Contains("Schlüsselfelder"),
            "Automatic closure records its cause even for assigned tasks.");
        var second = await db.SalesWorkItems.SingleAsync(w => w.Status == "open");
        check(first.GenerationKey != second.GenerationKey, "Different cases have different stable keys.");
        lead.Phone = null; await db.SaveChangesAsync();
        await TaskRuleEngine.MaterializeAsync(db, now.AddMinutes(3), default);
        check(second.Status == "resolved" && second.Reason!.Contains("phone") && second.Reason.Contains("nicht erfüllt"),
            "Failed rule conditions are explained generically in the closure note.");
        var events = await db.SalesWorkItemEvents.CountAsync(e => e.EventType == "resolved");
        await TaskRuleEngine.MaterializeAsync(db, now.AddMinutes(4), default);
        check(await db.SalesWorkItemEvents.CountAsync(e => e.EventType == "resolved") == events,
            "Repeated evaluations do not duplicate closure events.");
        lead.Phone = "123"; await db.SaveChangesAsync();
        check(await TaskRuleEngine.MaterializeAsync(db, now.AddMinutes(5), default) == 0,
            "A previously closed generation key cannot be recreated.");
        lead.Status = "third"; await db.SaveChangesAsync();
        await TaskRuleEngine.MaterializeAsync(db, now.AddMinutes(6), default);
        var third = await db.SalesWorkItems.SingleAsync(w => w.Status == "open");
        if (schemaVersion == 2)
        {
            var invalid = new SalesRuleDefinition { Id = Guid.NewGuid(), TenantId = tenant, Code = "INVALID", Name = "Invalid rule",
                IsEnabled = true, Version = 1, AutomationMode = TaskRuleEngine.Mode,
                ParametersJson = JsonSerializer.Serialize(config with { Groups = [[new("nonexistent", "present", "")]] }) };
            lead.Phone = null;
            db.Add(invalid); await db.SaveChangesAsync();
            var rejected = false;
            try { await TaskRuleEngine.MaterializeAsync(db, now.AddMinutes(7), default); }
            catch (ArgumentException) { rejected = true; }
            check(rejected && third.Status == "open", "Invalid evaluations must not close existing cases.");
            db.Remove(invalid); lead.Phone = "123"; await db.SaveChangesAsync();
        }
        rule.IsEnabled = false; await db.SaveChangesAsync();
        await TaskRuleEngine.MaterializeAsync(db, now.AddMinutes(7), default);
        check(third.Status == "resolved" && third.Reason!.Contains("deaktiviert"), "Disabled rules have a distinct closure cause.");
        }
    }
}

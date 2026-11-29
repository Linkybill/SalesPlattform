using System.Text.Json;
using IdentityPlatform.Shared.Database;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Services;
using SalesPlattform.Backend.Integrations.Abstractions;
using SalesPlattform.Backend.Integrations.Repositories;
using SalesPlattform.Backend.Integrations.Zoho;

internal static class RuleTaskResetChecks
{
    internal static async Task Run(Action<bool, string> check)
    {
        check(new ZohoOptions { Scopes = "ZohoCRM.modules.READ" }.GetScopes().Contains("ZohoCRM.modules.tasks.DELETE"),
            "OAuth also requests task deletion when an older scope override is configured.");
        var tenant = Guid.NewGuid(); var otherTenant = Guid.NewGuid(); var now = DateTimeOffset.UtcNow;
        await using var db = new SalesPlattformDbContext(new DbContextOptionsBuilder<SalesPlattformDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        ((IPlatformTenantDbContext)db).SetPlatformTenant(tenant, true);
        SalesWorkItem Work(string origin) => new() { Id = Guid.NewGuid(), TenantId = tenant, Origin = origin,
            WorkItemType = "test", Status = "open", Title = "Task", CreatedAt = now };
        var rule = Work("rule"); var crm = Work("crm"); var local = Work("rule"); var foreign = Work("rule");
        var activity = new SalesActivity { Id = Guid.NewGuid(), TenantId = tenant, ActivityType = "task", OccurredAt = now };
        var link = new IntegrationEntityLink { Id = Guid.NewGuid(), TenantId = tenant, ProviderKey = "zoho", EntityType = "activity",
            ExternalId = "Tasks:123", InternalEntityType = "activity", InternalEntityId = activity.Id, WorkItemId = rule.Id };
        var assignment = new SalesTaskAssignment { Id = Guid.NewGuid(), TenantId = tenant, WorkItemId = rule.Id,
            MembershipId = Guid.NewGuid(), RuleScope = "acquisition", TaskType = "test", Title = "Task",
            TargetType = "activity", TargetId = activity.Id, AssignedOn = DateOnly.FromDateTime(now.Date) };
        db.AddRange(rule, crm, local, activity, link, assignment); await db.SaveChangesAsync();
        ((IPlatformTenantDbContext)db).SetPlatformTenant(otherTenant, true);
        foreign.TenantId = otherTenant; db.Add(foreign); await db.SaveChangesAsync();
        ((IPlatformTenantDbContext)db).SetPlatformTenant(tenant, true);
        var calls = 0;
        Task Delete(IntegrationEntityLink l, CancellationToken ct) { calls++; return Task.CompletedTask; }
        check(!await RuleTaskResetJob.DeleteOneAsync(db, crm.Id, Delete, default) && calls == 0,
            "Reset leaves non-rule tasks untouched without a CRM call.");
        check(!await RuleTaskResetJob.DeleteOneAsync(db, foreign.Id, Delete, default) && calls == 0,
            "Reset cannot delete another tenant's rule task.");
        var failed = false;
        try { await RuleTaskResetJob.DeleteOneAsync(db, rule.Id, (_, _) => throw new InvalidOperationException("CRM denied"), default); }
        catch (InvalidOperationException) { failed = true; }
        check(failed && await db.SalesWorkItems.AnyAsync(w => w.Id == rule.Id) && link.WorkItemId == rule.Id
            && link.TaskResetDeletedAt is null && await db.SalesTaskAssignments.AnyAsync(),
            "CRM failure retains local task, assignment and link for retry.");
        check(await RuleTaskResetJob.DeleteOneAsync(db, rule.Id, Delete, default) && calls == 1,
            "Reset deletes the exact linked CRM task before removing its local rule task.");
        check(!await db.SalesWorkItems.AnyAsync(w => w.Id == rule.Id) && !await db.SalesTaskAssignments.AnyAsync()
            && link.WorkItemId is null && link.TaskResetDeletedAt is not null && activity.SourceDeletedAt is not null,
            "Successful reset removes assignment and retains a deleted CRM tombstone.");
        check(!await RuleTaskResetJob.DeleteOneAsync(db, rule.Id, Delete, default) && calls == 1,
            "Repeated reset does not delete an already removed task again.");
        check(await RuleTaskResetJob.DeleteOneAsync(db, local.Id, Delete, default) && calls == 1,
            "Rule tasks never exported to CRM are removed locally without CRM calls.");
        var inbound = new CrmCanonicalActivity("zoho", "default", link.ExternalId, JsonSerializer.SerializeToElement(new { }), now, now,
            "task", "Delayed CRM event", now, null, null, null, null, null, "Not Started", null, []);
        var repository = new SalesCrmRepository(db);
        await repository.UpsertAsync(inbound, Guid.NewGuid(), 20, default); await db.SaveChangesAsync();
        await CrmImportedTaskService.ReconcileAsync(db, [], now, default);
        check(activity.SourceDeletedAt is not null && link.TaskResetDeletedAt is not null && link.WorkItemId is null
            && !await db.SalesWorkItems.AnyAsync(w => w.Origin == "rule"),
            "Delayed CRM events cannot resurrect tasks deleted by reset.");
        foreach (var (status, code, message, id, expected) in new[] {
            (200, "SUCCESS", "record deleted", "123", true),
            (400, "INVALID_DATA", "record not deleted", "123", true),
            (207, "NO_PERMISSION", "denied", "123", false),
            (200, "SUCCESS", "record deleted", "456", false),
            (401, "INVALID_DATA", "record not deleted", "123", false),
            (400, "INVALID_DATA", "invalid record", "123", false) })
        {
            var response = JsonSerializer.SerializeToElement(new { data = new[] { new { code, message,
                status = code == "SUCCESS" ? "success" : "error", details = new { id } } } });
            check(ZohoCrmAdapter.IsConfirmedTaskDeletion(response, "123", status) == expected,
                $"DELETE validates per-record outcome and identity: {status}/{code}/{id}/{message}.");
        }
    }
}

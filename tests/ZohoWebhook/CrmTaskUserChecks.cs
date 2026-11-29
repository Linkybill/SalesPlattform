using System.Text.Json;
using IdentityPlatform.Shared.Database;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Integrations.Abstractions;
using SalesPlattform.Backend.Services;

internal static class CrmTaskUserChecks
{
    internal static async Task Run(Action<bool, string> check)
    {
        await using var db = new SalesPlattformDbContext(new DbContextOptionsBuilder<SalesPlattformDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var tenant = Guid.NewGuid(); var foreign = Guid.NewGuid();
        ((IPlatformTenantDbContext)db).SetPlatformTenant(tenant, true);
        CrmCanonicalOwner User(string id, bool active = true) => new("zoho", "default", id,
            JsonSerializer.SerializeToElement(new { id }), null, null, "User " + id, id + "@example.test", active);
        await CrmTaskUserRefresh.StoreAsync(db, "zoho", [User("123"), User("456")], default);
        var link = await db.IntegrationEntityLinks.SingleAsync(l => l.ExternalId == "123");
        var ownerId = link.InternalEntityId;
        var owner = await db.SalesOwners.SingleAsync(o => o.Id == ownerId);
        check(owner.DisplayName == "User 123" && link.ExternalId == "123",
            "User refresh stores CRM user ID as an external link, separate from the local GUID.");
        ((IPlatformTenantDbContext)db).SetPlatformTenant(foreign, true);
        await CrmTaskUserRefresh.StoreAsync(db, "zoho", [User("789")], default);
        ((IPlatformTenantDbContext)db).SetPlatformTenant(tenant, true);
        await CrmTaskUserRefresh.StoreAsync(db, "zoho", [User("123", false)], default);
        check(!owner.IsActive && (await db.IntegrationEntityLinks.SingleAsync(l => l.ExternalId == "123")).InternalEntityId == ownerId,
            "Refresh updates active status while preserving existing Sales assignments and owner IDs.");
        check(!await db.SalesOwners.AnyAsync(o => o.IsActive), "Users absent from the fresh list become inactive locally.");
        link.SourceDeletedAt = DateTimeOffset.UtcNow; owner.SourceDeletedAt = DateTimeOffset.UtcNow; await db.SaveChangesAsync();
        await CrmTaskUserRefresh.StoreAsync(db, "zoho", [User("123")], default);
        check(owner.IsActive && owner.SourceDeletedAt is null && link.SourceDeletedAt is null,
            "A returned active user restores the existing owner link.");
        ((IPlatformTenantDbContext)db).SetPlatformTenant(foreign, true);
        check(await db.SalesOwners.AnyAsync(o => o.IsActive), "User refresh never deactivates another tenant's users.");
        var active = new HashSet<string> { "123" };
        check(CrmTaskMirrorService.HasValidOwner(ownerId, "123", active), "Export accepts a freshly verified active CRM user ID.");
        check(!CrmTaskMirrorService.HasValidOwner(ownerId, ownerId.ToString(), active), "Export rejects local GUIDs as CRM user IDs.");
        check(!CrmTaskMirrorService.HasValidOwner(ownerId, "456", active), "Export rejects missing or inactive CRM users.");
        check(!CrmTaskMirrorService.HasValidOwner(ownerId, null, active), "Missing owner links cannot silently assign a different CRM owner.");
        check(CrmTaskMirrorService.HasValidOwner(null, null, active), "An intentionally unassigned task still exports without a user ID.");
    }
}

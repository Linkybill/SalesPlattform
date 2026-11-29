using IdentityPlatform.Shared.Database;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Integrations;
using SalesPlattform.Backend.Integrations.Abstractions;
using SalesPlattform.Backend.Integrations.Repositories;

namespace SalesPlattform.Backend.Services;

public sealed record CrmTaskUsers(string ProviderKey, int Count, IReadOnlySet<string> ActiveIds);

public sealed class CrmTaskUserRefresh(PlatformTenantDbContextFactory<SalesPlattformDbContext> factory,
    CrmAdapterRegistry adapters, IEnumerable<ICrmRecordMapper> mappers)
{
    public async Task<CrmTaskUsers> RefreshAsync(CancellationToken ct)
    {
        var adapter = await adapters.ResolveCurrentAsync(ct);
        var mapper = mappers.Single(m => m.ProviderKey == adapter.ProviderKey);
        // Fetch all pages first. Never export with a partial or stale list after a failed request.
        var records = await adapter.GetRecordsAsync("Users", mapper.GetPreferredFields("Users"), cancellationToken: ct);
        var owners = records.Select(r => mapper.Map(r) as CrmCanonicalOwner
            ?? throw new InvalidOperationException("CRM-Benutzer konnte nicht zugeordnet werden.")).ToArray();
        await using var session = await factory.OpenAsync(ct);
        await using var transaction = await SalesTaskPlanningService.LockAsync(session.Context, ct);
        await StoreAsync(session.Context, adapter.ProviderKey, owners, ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return new(adapter.ProviderKey, owners.Length,
            owners.Where(o => o.IsActive).Select(o => o.ExternalId).ToHashSet(StringComparer.Ordinal));
    }

    internal static async Task StoreAsync(SalesPlattformDbContext db, string provider,
        IReadOnlyCollection<CrmCanonicalOwner> owners, CancellationToken ct)
    {
        if (owners.Any(o => o.ProviderKey != provider || o.ConnectionKey != "default" || string.IsNullOrWhiteSpace(o.ExternalId))
            || owners.Select(o => o.ExternalId).Distinct().Count() != owners.Count)
            throw new InvalidOperationException("Der CRM-Benutzerbestand enthält ungültige oder doppelte IDs.");
        var repository = new SalesCrmRepository(db);
        foreach (var owner in owners) await repository.UpsertOwnerAsync(owner, ct);
        var ids = owners.Select(o => o.ExternalId).ToArray();
        var missing = await db.IntegrationEntityLinks.Where(l => l.ProviderKey == provider && l.ConnectionKey == "default"
            && l.EntityType == CrmEntityTypes.Owner && !ids.Contains(l.ExternalId))
            .Select(l => l.InternalEntityId).ToArrayAsync(ct);
        foreach (var owner in await db.SalesOwners.Where(o => missing.Contains(o.Id)).ToArrayAsync(ct))
            owner.IsActive = false;
        await db.SaveChangesAsync(ct);
    }
}

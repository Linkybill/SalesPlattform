using System.Net.Mail;
using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using IdentityPlatform.Shared.ApplicationSettings;
using IdentityPlatform.Shared.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SalesPlattform.Backend.Authorization;
using SalesPlattform.Backend.Data;

namespace SalesPlattform.Backend.Services;

public sealed record OwnerMappingCurrentUser(
    string? Subject,
    string? Email,
    string? DisplayName);

public sealed record CrmOwnerOption(
    Guid Id,
    string DisplayName,
    string? Email,
    bool IsActive);

public sealed record OwnerMappingDto(
    string? PlatformUserSubject,
    string PlatformUserEmail,
    Guid CrmOwnerId,
    string CrmOwnerName,
    string? CrmOwnerEmail,
    DateTimeOffset UpdatedAt,
    string? UpdatedBy,
    Guid? MembershipId = null,
    string? Role = null);

public sealed record OwnerMappingResponse(
    OwnerMappingCurrentUser CurrentUser,
    IReadOnlyCollection<CrmOwnerOption> CrmOwners,
    IReadOnlyCollection<OwnerMappingDto> Mappings);

public sealed record SaveOwnerMappingRequest(
    string PlatformUserEmail,
    Guid? CrmOwnerId = null,
    string? PlatformUserSubject = null,
    Guid[]? CrmOwnerIds = null,
    string? Role = null,
    string? PreviousPlatformUserEmail = null,
    Guid? PreviousCrmOwnerId = null);

/// <summary>
/// Stores the tenant-specific mapping between an Identity Platform account and
/// the corresponding CRM owner in the existing tenant application-settings
/// store. The CRM owner itself remains owned by the CRM synchronization.
/// </summary>
public sealed class OwnerMappingService(
    PlatformTenantDbContextFactory<SalesPlattformDbContext> dbFactory,
    IApplicationSettingsStore settingsStore,
    IOptions<ApplicationSettingsOptions> settingsOptions,
    TenantAdminAccessService tenantAdminAccess,
    SalesTeamDirectory directory)
{
    public const string SettingKey = "crm.ownerMappings";

    private static readonly Regex EmailPattern = new(
        @"^[^\s@]+@[^\s@]+\.[^\s@]+$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };

    public async Task<OwnerMappingResponse> GetAsync(
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default)
    {
        await EnsureTenantAdminAsync(user, cancellationToken);
        var currentUser = CurrentUser(user);
        var mappings = await LoadMappingsAsync(user, cancellationToken);

        await using var session = await dbFactory.OpenReadOnlyAsync(cancellationToken);
        var owners = await session.Context.SalesOwners
            .AsNoTracking()
            .OrderBy(owner => owner.DisplayName)
            .Select(owner => new CrmOwnerOption(
                owner.Id,
                owner.DisplayName,
                owner.Email,
                owner.IsActive && owner.SourceDeletedAt == null))
            .ToArrayAsync(cancellationToken);

        var ownerById = owners.ToDictionary(owner => owner.Id);
        var ownerByEmail = owners
            .Where(owner => !string.IsNullOrWhiteSpace(owner.Email))
            .GroupBy(owner => NormalizeEmail(owner.Email) ?? owner.Email!.Trim(), StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() == 1)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        var responseMappings = mappings
            .Select(mapping => ResolveOwner(mapping, ownerById, ownerByEmail) is { } owner
                ? new OwnerMappingDto(
                    mapping.PlatformUserSubject,
                    mapping.PlatformUserEmail,
                    owner.Id,
                    owner.DisplayName,
                    owner.Email,
                    mapping.UpdatedAt,
                    mapping.UpdatedBy, mapping.MembershipId, mapping.Role)
                : null)
            .Where(mapping => mapping is not null)
            .Cast<OwnerMappingDto>()
            .OrderBy(mapping => mapping.PlatformUserEmail)
            .ToArray();

        return new OwnerMappingResponse(currentUser, owners, responseMappings);
    }

    public async Task<OwnerMappingResponse> SaveAsync(
        SaveOwnerMappingRequest request,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default)
    {
        await EnsureTenantAdminAsync(user, cancellationToken);
        var email = NormalizeEmail(request.PlatformUserEmail);
        if (email is null)
            throw new ArgumentException("Bitte eine gültige Plattform-E-Mail-Adresse hinterlegen.", nameof(request));

        var requestedIds = request.CrmOwnerIds ?? (request.CrmOwnerId is Guid selected ? [selected] : []);
        if (requestedIds.Length is < 1 or > 100 || requestedIds.Contains(Guid.Empty))
            throw new ArgumentException("Bitte 1 bis 100 CRM-Besitzer auswählen.", nameof(request));
        requestedIds = requestedIds.Distinct().ToArray();
        if (request.Role is not (null or "primary" or "representative"))
            throw new ArgumentException("Bitte Verantwortlich oder Vertretung auswählen.");
        var members = (await directory.GetAsync(user, cancellationToken))
            .Where(m => string.Equals(m.Email, email, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (members.Length != 1)
            throw new ArgumentException("Die E-Mail muss genau einem aktiven Sales-Benutzer dieses Mandanten gehören.");

        await using var session = await dbFactory.OpenAsync(cancellationToken);
        await using var transaction = await SalesTaskPlanningService.LockAsync(session.Context, cancellationToken);
        var owners = await session.Context.SalesOwners
            .AsNoTracking()
            .Where(candidate => requestedIds.Contains(candidate.Id) && candidate.IsActive && candidate.SourceDeletedAt == null).ToArrayAsync(cancellationToken);
        if (owners.Length != requestedIds.Length)
            throw new ArgumentException("Mindestens ein ausgewählter CRM-Besitzer ist nicht vorhanden oder nicht aktiv.", nameof(request));

        var mappings = await LoadMappingsAsync(user, cancellationToken);
        var subject = NormalizeSubject(request.PlatformUserSubject);
        if (request.PreviousPlatformUserEmail is not null || request.PreviousCrmOwnerId is not null)
        {
            var previousEmail = NormalizeEmail(request.PreviousPlatformUserEmail);
            if (previousEmail is null || request.PreviousCrmOwnerId is null || requestedIds.Length != 1)
                throw new ArgumentException("Zum Bearbeiten bitte genau eine bestehende Zuordnung auswählen.");
            var previous = mappings.SingleOrDefault(m => m.CrmOwnerId == request.PreviousCrmOwnerId
                && string.Equals(m.PlatformUserEmail, previousEmail, StringComparison.OrdinalIgnoreCase));
            if (previous is null) throw new ArgumentException("Die Zuordnung existiert nicht mehr. Bitte die Übersicht aktualisieren.");
            if (mappings.Any(m => m != previous && m.CrmOwnerId == requestedIds[0]
                && string.Equals(m.PlatformUserEmail, email, StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException("Diese Zuordnung existiert bereits. Bitte die vorhandene Zeile bearbeiten.");
            mappings.Remove(previous);
        }
        foreach (var owner in owners)
        {
            var assigned = mappings.Where(m => m.CrmOwnerId == owner.Id).ToArray();
            if (assigned.Length > 1 || assigned.Any(m => !string.Equals(m.PlatformUserEmail, email, StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException($"CRM-Benutzer '{owner.DisplayName}' ist bereits zugeordnet. Bitte die bestehende Zuordnung bearbeiten oder löschen.");
            var existing = mappings.FirstOrDefault(mapping =>
                mapping.CrmOwnerId == owner.Id && string.Equals(mapping.PlatformUserEmail, email, StringComparison.OrdinalIgnoreCase));

            if (existing is null)
            {
                existing = new PersistedOwnerMapping(
                    subject,
                    email,
                    owner.Id,
                    DateTimeOffset.UtcNow,
                    ActorName(user),
                    owner.Email);
                mappings.Add(existing);
            }
            else
            {
                existing.PlatformUserSubject = subject ?? existing.PlatformUserSubject;
                existing.PlatformUserEmail = email;
                existing.CrmOwnerId = owner.Id;
                existing.CrmOwnerEmail = owner.Email;
                existing.UpdatedAt = DateTimeOffset.UtcNow;
                existing.UpdatedBy = ActorName(user);
            }
            existing.MembershipId = members[0].Id;
            existing.Role = "primary";
        }

        await SaveMappingsAsync(user, mappings, cancellationToken);
        await CustomerOwnershipService.RequestAsync(session.Context, cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return await GetAsync(user, cancellationToken);
    }

    public async Task<OwnerMappingResponse> DeleteAsync(
        string platformUserEmail,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default,
        Guid? crmOwnerId = null)
    {
        await EnsureTenantAdminAsync(user, cancellationToken);
        var email = NormalizeEmail(platformUserEmail)
            ?? throw new ArgumentException("Bitte eine gültige Plattform-E-Mail-Adresse hinterlegen.", nameof(platformUserEmail));
        await using var session = await dbFactory.OpenAsync(cancellationToken);
        await using var transaction = await SalesTaskPlanningService.LockAsync(session.Context, cancellationToken);
        var mappings = await LoadMappingsAsync(user, cancellationToken);
        if (crmOwnerId is null && mappings.Count(m => string.Equals(m.PlatformUserEmail, email, StringComparison.OrdinalIgnoreCase)) > 1)
            throw new ArgumentException("Bitte die konkrete CRM-Zuordnung auswählen, die entfernt werden soll.");
        mappings.RemoveAll(mapping => string.Equals(mapping.PlatformUserEmail, email, StringComparison.OrdinalIgnoreCase)
            && (crmOwnerId is null || mapping.CrmOwnerId == crmOwnerId));
        await SaveMappingsAsync(user, mappings, cancellationToken);
        await CustomerOwnershipService.RequestAsync(session.Context, cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return await GetAsync(user, cancellationToken);
    }

    public async Task<Guid[]> ResolveOwnerIdsAsync(
        ClaimsPrincipal user,
        SalesPlattformDbContext db,
        CancellationToken cancellationToken = default)
    {
        var email = NormalizeEmail(UserEmail(user));
        var subject = NormalizeSubject(user.FindFirstValue("sub"));
        var allMappings = await LoadMappingsAsync(user, cancellationToken);
        var mappings = allMappings.Where(candidate =>
            !string.IsNullOrWhiteSpace(candidate.PlatformUserSubject)
                ? subject is not null && candidate.PlatformUserSubject == subject
                : email is not null && string.Equals(candidate.PlatformUserEmail, email, StringComparison.OrdinalIgnoreCase)).ToArray();
        var owners = await db.SalesOwners.AsNoTracking().ToArrayAsync(cancellationToken);
        var active = owners.Where(o => o.IsActive && o.SourceDeletedAt == null).ToArray();
        Guid? UniqueEmailOwner(string? value)
        {
            var normalized = NormalizeEmail(value);
            if (normalized is null) return null;
            var matches = active.Where(o => NormalizeEmail(o.Email) == normalized).Select(o => o.Id).ToArray();
            return matches.Length == 1 ? matches[0] : null;
        }
        if (mappings.Length == 0)
            return UniqueEmailOwner(email) is Guid fallback && !allMappings.Any(m => m.CrmOwnerId == fallback) ? [fallback] : [];

        var result = new HashSet<Guid>();
        foreach (var mapping in mappings)
        {
            if (allMappings.Count(m => m.CrmOwnerId == mapping.CrmOwnerId) != 1) continue;
            var owner = owners.SingleOrDefault(o => o.Id == mapping.CrmOwnerId);
            if (owner is not null)
            {
                if (owner.IsActive && owner.SourceDeletedAt == null) result.Add(owner.Id);
            }
            else if (UniqueEmailOwner(mapping.CrmOwnerEmail) is Guid recovered) result.Add(recovered);
        }
        return result.ToArray();
    }

    private async Task EnsureTenantAdminAsync(
        ClaimsPrincipal user,
        CancellationToken cancellationToken)
    {
        if (!await tenantAdminAccess.IsCurrentTenantAdminAsync(user, cancellationToken))
            throw new UnauthorizedAccessException("Nur Tenant-Administratoren dürfen CRM-Benutzerzuordnungen verwalten.");
    }

    internal async Task<OwnershipMapping[]> RoutingAsync(Guid tenant, CancellationToken ct)
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim("tenant_id", tenant.ToString())]));
        return (await LoadMappingsAsync(user, ct)).Select(m => new OwnershipMapping(
            m.CrmOwnerId, m.MembershipId, m.Role)).ToArray();
    }

    private async Task<List<PersistedOwnerMapping>> LoadMappingsAsync(
        ClaimsPrincipal user,
        CancellationToken cancellationToken)
    {
        var context = SettingsContext(user);
        var value = (await settingsStore.LoadAsync(context, cancellationToken))
            .FirstOrDefault(item => string.Equals(item.Key, SettingKey, StringComparison.OrdinalIgnoreCase)
                && string.Equals(item.Scope, ApplicationSettingScopes.TenantApp, StringComparison.OrdinalIgnoreCase));
        if (value is null)
            return [];

        List<PersistedOwnerMapping> mappings;
        try
        {
            if (value.Value.ValueKind == JsonValueKind.String)
            {
                var legacyJson = value.Value.GetString();
                mappings = string.IsNullOrWhiteSpace(legacyJson)
                    ? []
                    : JsonSerializer.Deserialize<List<PersistedOwnerMapping>>(legacyJson, JsonOptions) ?? [];
            }
            else mappings = value.Value.Deserialize<List<PersistedOwnerMapping>>(JsonOptions) ?? [];
        }
        catch (JsonException)
        {
            throw new InvalidOperationException(
                $"Die Einstellung '{SettingKey}' enthält kein gültiges Mapping-JSON.");
        }
        // Resolve legacy email-only IDs before uniqueness checks and access evaluation.
        await using var session = await dbFactory.OpenReadOnlyAsync(cancellationToken);
        var owners = await session.Context.SalesOwners.AsNoTracking().ToArrayAsync(cancellationToken);
        foreach (var mapping in mappings.Where(m => !owners.Any(o => o.Id == m.CrmOwnerId)))
        {
            var email = NormalizeEmail(mapping.CrmOwnerEmail);
            var matches = email is null ? [] : owners.Where(o => NormalizeEmail(o.Email) == email).ToArray();
            if (matches.Length == 1) mapping.CrmOwnerId = matches[0].Id;
        }
        return mappings;
    }

    private async Task SaveMappingsAsync(
        ClaimsPrincipal user,
        IReadOnlyCollection<PersistedOwnerMapping> mappings,
        CancellationToken cancellationToken)
    {
        var context = SettingsContext(user);
        using var document = JsonDocument.Parse(JsonSerializer.Serialize(mappings, JsonOptions));
        await settingsStore.SetAsync(
            context,
            SettingKey,
            ApplicationSettingScopes.TenantApp,
            document.RootElement.Clone(),
            ActorName(user),
            cancellationToken);
    }

    private static CrmOwnerOption? ResolveOwner(
        PersistedOwnerMapping mapping,
        IReadOnlyDictionary<Guid, CrmOwnerOption> ownerById,
        IReadOnlyDictionary<string, CrmOwnerOption> ownerByEmail)
    {
        if (mapping.CrmOwnerId != Guid.Empty && ownerById.TryGetValue(mapping.CrmOwnerId, out var ownerByIdValue))
            return ownerByIdValue;

        return !string.IsNullOrWhiteSpace(mapping.CrmOwnerEmail)
            && ownerByEmail.TryGetValue(mapping.CrmOwnerEmail, out var ownerByEmailValue)
            ? ownerByEmailValue
            : null;
    }

    private ApplicationSettingsContext SettingsContext(ClaimsPrincipal user)
        => new(
            settingsOptions.Value.ApplicationKey,
            TenantId(user),
            Guid.Empty,
            user.FindFirstValue("sub") ?? "system:owner-mapping");

    private static OwnerMappingCurrentUser CurrentUser(ClaimsPrincipal user)
        => new(
            user.FindFirstValue("sub"),
            UserEmail(user),
            user.FindFirstValue("name")
                ?? user.FindFirstValue(ClaimTypes.Name)
                ?? UserEmail(user));

    private static string? UserEmail(ClaimsPrincipal user)
        => user.FindFirstValue(ClaimTypes.Email)
            ?? user.FindFirstValue("email")
            ?? user.FindFirstValue("preferred_username");

    private static string? NormalizeEmail(string? email)
    {
        var value = email?.Trim();
        if (string.IsNullOrWhiteSpace(value) || !EmailPattern.IsMatch(value))
            return null;
        try
        {
            return new MailAddress(value).Address.ToLowerInvariant();
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static string? NormalizeSubject(string? subject)
        => string.IsNullOrWhiteSpace(subject) ? null : subject.Trim();

    private static string? ActorName(ClaimsPrincipal user)
        => user.FindFirstValue("email")
            ?? user.FindFirstValue(ClaimTypes.Email)
            ?? user.FindFirstValue("preferred_username")
            ?? user.FindFirstValue("sub");

    private static Guid TenantId(ClaimsPrincipal user)
        => Guid.TryParse(user.FindFirstValue("tenant_id"), out var tenantId) && tenantId != Guid.Empty
            ? tenantId
            : throw new InvalidOperationException("Der Access Token enthält keine gültige tenant_id.");

    private sealed class PersistedOwnerMapping(
        string? platformUserSubject,
        string platformUserEmail,
        Guid crmOwnerId,
        DateTimeOffset updatedAt,
        string? updatedBy,
        string? crmOwnerEmail = null)
    {
        public string? PlatformUserSubject { get; set; } = platformUserSubject;
        public string PlatformUserEmail { get; set; } = platformUserEmail;
        public Guid CrmOwnerId { get; set; } = crmOwnerId;
        public string? CrmOwnerEmail { get; set; } = crmOwnerEmail;
        public DateTimeOffset UpdatedAt { get; set; } = updatedAt;
        public string? UpdatedBy { get; set; } = updatedBy;
        public Guid? MembershipId { get; set; }
        public string? Role { get; set; }
    }
}

using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using IdentityPlatform.Shared.Database;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Authorization;
using SalesPlattform.Backend.Data;

namespace SalesPlattform.Backend.Services;

public sealed record TaskRuleActivation(int Version, string? PreviewToken);
public sealed record TaskRulePipeline(Guid Id, string Name);
public sealed record TaskRuleStage(Guid Id, string Name, Guid PipelineId);
public sealed record TaskRuleCatalog(TaskRuleDto[] Rules, TaskRulePipeline[] Pipelines, TaskRuleStage[] Stages)
{
    public TaskRuleDataCatalog.Source[] Sources => TaskRuleDataCatalog.Sources;
    public TaskRuleDataCatalog.Link[] Links => TaskRuleDataCatalog.Links;
}
public sealed record TaskRulePreview(int Matches, int Available, TaskRuleRow[] Examples, string PreviewToken,
    DateTimeOffset EvaluatedAt, string Explanation);

public sealed class TaskRuleService(PlatformTenantDbContextFactory<SalesPlattformDbContext> factory,
    TenantAdminAccessService authorization, IDataProtectionProvider protection, SalesApplicationSettingsService? settings = null)
{
    private async Task RequireAdmin(ClaimsPrincipal user, CancellationToken ct)
    {
        if (!await authorization.IsCurrentTenantAdminAsync(user, ct)) throw new UnauthorizedAccessException();
    }

    public async Task<TaskRuleCatalog> ListAsync(ClaimsPrincipal user, CancellationToken ct, bool initializeDefaults = true)
    {
        await RequireAdmin(user, ct);
        await using var session = initializeDefaults ? await factory.OpenAsync(ct) : await factory.OpenReadOnlyAsync(ct);
        var db = session.Context;
        if (initializeDefaults)
        {
            await using var transaction = await SalesTaskPlanningService.LockAsync(db, ct);
            await TaskRuleDefaults.EnsureAsync(db, ct);
            if (settings is not null) await TaskRuleLegacyMigration.EnsureAsync(db,
                await settings.GetRuleConfigurationAsync(db.CurrentTenantId, user.FindFirstValue("sub"), ct), DateTimeOffset.UtcNow, ct);
            if (transaction is not null) await transaction.CommitAsync(ct);
        }
        var rules = await db.SalesRuleDefinitions.AsNoTracking().Where(r => r.AutomationMode == TaskRuleEngine.Mode)
            .OrderBy(r => r.Name).ToArrayAsync(ct);
        return new(rules.Select(TaskRuleEngine.Describe).ToArray(),
            await db.SalesPipelines.Where(p => p.IsActive).OrderBy(p => p.Name).Select(p => new TaskRulePipeline(p.Id, p.Name)).ToArrayAsync(ct),
            await db.SalesPipelineStages.Where(s => s.IsActive && s.Pipeline!.IsActive).OrderBy(s => s.SortOrder)
                .Select(s => new TaskRuleStage(s.Id, s.Name, s.PipelineId)).ToArrayAsync(ct));
    }

    public async Task<TaskRuleDto> GetAsync(Guid id, ClaimsPrincipal user, CancellationToken ct)
    {
        await RequireAdmin(user, ct);
        await using var session = await factory.OpenReadOnlyAsync(ct);
        return TaskRuleEngine.Describe(await Find(session.Context, id, ct));
    }

    public async Task<TaskRuleDto> SaveAsync(Guid? id, TaskRuleInput input, ClaimsPrincipal user, CancellationToken ct, Guid? creationId = null)
    {
        await RequireAdmin(user, ct);
        await using var session = await factory.OpenAsync(ct);
        await using var transaction = await SalesTaskPlanningService.LockAsync(session.Context, ct);
        var result = await SaveToDatabaseAsync(session.Context, id, input, user.FindFirstValue("sub"), ct, creationId);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return result;
    }

    public static async Task<TaskRuleDto> SaveToDatabaseAsync(SalesPlattformDbContext db, Guid? id,
        TaskRuleInput input, string? actor, CancellationToken ct, Guid? creationId = null)
    {
        if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Length > 200)
            throw new ArgumentException("Bitte einen Regelnamen mit höchstens 200 Zeichen eingeben.");
        if (input.Description?.Length > 2000) throw new ArgumentException("Die Beschreibung darf höchstens 2000 Zeichen enthalten.");
        await TaskRuleEngine.ValidateReferencesAsync(db, input.Configuration, ct);
        SalesRuleDefinition rule;
        if (id is Guid key)
        {
            rule = await Find(db, key, ct);
            CheckVersion(rule, input.Version);
        }
        else
        {
            var keyId = creationId ?? Guid.NewGuid();
            if (await db.SalesRuleDefinitions.AnyAsync(r => r.Id == keyId, ct))
                throw new TaskRuleConflictException("Dieser Regelvorschlag wurde bereits gespeichert. Bitte die vorhandene Regel laden.");
            rule = new SalesRuleDefinition { Id = keyId, TenantId = db.CurrentTenantId,
                Code = $"USR-{keyId:N}", Name = "", AutomationMode = TaskRuleEngine.Mode, Version = 0 };
            db.SalesRuleDefinitions.Add(rule);
        }
        rule.Name = input.Name.Trim();
        rule.Description = input.Description?.Trim();
        rule.ParametersJson = JsonSerializer.Serialize(input.Configuration);
        rule.IsEnabled = false;
        rule.Version++;
        rule.UpdatedAt = DateTimeOffset.UtcNow;
        rule.UpdatedBy = actor;
        await db.SaveChangesAsync(ct);
        await CustomerOwnershipService.RequestAsync(db, ct);
        return TaskRuleEngine.Describe(rule);
    }

    public async Task<TaskRulePreview> PreviewAsync(Guid id, ClaimsPrincipal user, CancellationToken ct)
    {
        await RequireAdmin(user, ct);
        await using var session = await factory.OpenReadOnlyAsync(ct);
        var db = session.Context;
        var rule = await Find(db, id, ct);
        return await EvaluateAsync(db, rule, user, ct);
    }

    public async Task<TaskRulePreview> PreviewDraftAsync(Guid? id, TaskRuleInput input, ClaimsPrincipal user, CancellationToken ct)
    {
        await RequireAdmin(user, ct);
        TaskRuleEngine.Validate(input.Configuration);
        if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Length > 200 || input.Description?.Length > 2000)
            throw new ArgumentException("Regelname oder Beschreibung ist ungültig.");
        await using var session = await factory.OpenReadOnlyAsync(ct);
        var db = session.Context;
        var existing = id is Guid key ? await Find(db, key, ct) : null;
        if (existing is not null)
        {
            CheckVersion(existing, input.Version);
        }
        var draft = new SalesRuleDefinition { Id = id ?? Guid.Empty, TenantId = db.CurrentTenantId,
            Code = existing?.Code ?? "PREVIEW", Name = input.Name.Trim(), Description = input.Description?.Trim(),
            AutomationMode = TaskRuleEngine.Mode, Version = input.Version,
            ParametersJson = JsonSerializer.Serialize(input.Configuration) };
        var preview = await EvaluateAsync(db, draft, user, ct);
        // Unsaved definitions never grant activation of a stored rule.
        return preview with { PreviewToken = "" };
    }

    private async Task<TaskRulePreview> EvaluateAsync(SalesPlattformDbContext db, SalesRuleDefinition rule, ClaimsPrincipal user, CancellationToken ct)
    {
        var config = TaskRuleEngine.Read(rule);
        await TaskRuleEngine.ValidateReferencesAsync(db, config, ct);
        var now = DateTimeOffset.UtcNow;
        int matchCount, availableCount;
        TaskRuleRow[] examples;
        HashSet<Guid> availableIds;
        if (config.SchemaVersion == 2)
        {
            var graph = await TaskRuleGraph.LoadAsync(db, now, ct);
            var matches = graph.Match(config, now, ct);
            var existing = await db.SalesWorkItems.AsNoTracking().Include(w => w.Relations).ToArrayAsync(ct);
            matchCount = matches.Length;
            availableIds = TaskRuleGraphEngine.Available(rule, config, matches, existing).Select(r => r.Id).ToHashSet();
            availableCount = availableIds.Count;
            var matchedGroups = config.Groups.Select((group, index) => new { Index = index + 1,
                Ids = graph.Match(config with { Groups = [group] }, now, ct).Select(r => r.Id).ToHashSet() }).ToArray();
            examples = matches.OrderBy(r => r.Name).ThenBy(r => r.Id).Take(20)
                .Select(row => TaskRuleGraphEngine.Describe(row, matchedGroups.Where(g => g.Ids.Contains(row.Id)).Select(g => g.Index).ToArray())).ToArray();
        }
        else if (config.Source == "work-item")
        {
            var rows = await SalesTaskPlanningService.PreviewAssignmentRuleAsync(db, config, now, ct);
            matchCount = availableCount = rows.Length;
            availableIds = rows.Select(r => r.Id).ToHashSet();
            examples = rows.OrderBy(r => r.Name).ThenBy(r => r.Id).Take(20).ToArray();
        }
        else
        {
            var matches = TaskRuleEngine.Query(db, config, now);
            matchCount = await matches.CountAsync(ct);
            availableIds = await TaskRuleEngine.Available(db, rule, config, now).Select(r => r.Id).ToHashSetAsync(ct);
            availableCount = availableIds.Count;
            examples = await matches.OrderBy(r => r.Name).ThenBy(r => r.Id).Take(20).ToArrayAsync(ct);
        }
        if (config.Source != "work-item" && config.SchemaVersion == 1)
        {
            var groups = examples.ToDictionary(e => e.Id, _ => new List<int>());
            var ids = groups.Keys.ToArray();
            for (var index = 0; index < config.Groups.Length; index++)
                foreach (var id in await TaskRuleEngine.Query(db, config with { Groups = [config.Groups[index]] }, now)
                    .Where(r => ids.Contains(r.Id)).Select(r => r.Id).ToArrayAsync(ct)) groups[id].Add(index + 1);
            foreach (var example in examples) example.MatchingGroups = groups[example.Id].ToArray();
        }
        var exampleIds = examples.Select(e => e.Id).ToArray();
        var exampleLinks = await db.IntegrationEntityLinks.AsNoTracking()
            .Where(l => l.InternalEntityType == config.Source && exampleIds.Contains(l.InternalEntityId) && l.SourceDeletedAt == null && l.ExternalUrl != null)
            .OrderByDescending(l => l.LastSeenAt).ToArrayAsync(ct);
        var openTargets = await db.SalesWorkItems.AsNoTracking()
            .Where(w => w.Origin != "crm" && (w.Status == "open" || w.Status == "scheduled" || w.Status == "snoozed"))
            .SelectMany(w => w.Relations.Where(r => r.RelationRole == "primary" && r.TargetType == config.Source && exampleIds.Contains(r.TargetId)))
            .Select(r => r.TargetId).ToHashSetAsync(ct);
        foreach (var example in examples)
        {
            example.CanCreate = config.Source != "work-item" && availableIds.Contains(example.Id);
            example.CreationStatus = config.Source == "work-item" ? "Altdefinition: erzeugt keine neuen Aufgaben"
                : example.CanCreate == true ? "Neuer Aufgabenfall verfügbar"
                : openTargets.Contains(example.Id) ? "Bereits eine offene Filteraufgabe an diesem Datensatz"
                : "Aufgabenfall bereits vorhanden oder Datensatz bereits reserviert";
            var url = exampleLinks.FirstOrDefault(l => l.InternalEntityId == example.Id)?.ExternalUrl;
            example.ExternalUrl = Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps ? url : null;
        }
        var proof = new PreviewProof(db.CurrentTenantId, user.FindFirstValue("sub") ?? throw new UnauthorizedAccessException(),
            rule.Id, rule.Version, Fingerprint(rule), now.AddMinutes(10));
        return new(matchCount, availableCount,
            examples,
            protection.CreateProtector("Sales.TaskRules.Preview.v1").Protect(JsonSerializer.Serialize(proof)), now,
            config.Source == "work-item"
                ? "Die Vorschau zeigt verfügbare, noch nicht zugewiesene Arbeitsvorgänge. Es werden keine neuen Vorgänge erzeugt. Höher priorisierte Zuordnungsregeln, Tagesziele und Branchenfilter können die tatsächliche Zuweisung begrenzen. Fälligkeit, Freigaben und Zielverfügbarkeit bleiben Bestandteil der Auswahl."
                : "Treffer erfüllen mindestens eine ODER-Gruppe vollständig. Innerhalb jeder Gruppe gelten alle UND-Bedingungen. Bereits vorhandene Aufgabenfälle einschließlich erledigter Aufgaben sowie offene Aufgaben am selben Datensatz reduzieren die Anzahl. Aufgabenfall: " + TaskRuleEngine.DescribeCase(config) + "." + " Geänderte Feldwerte erlauben neue Fälle, wenn keine Aufgabe mehr offen ist. Historische Aufgaben ohne gespeicherten Feldstand bleiben gesperrt. Die Vorschau erzeugt keine Aufgaben; Daten und überlappende Filter können die Anzahl bis zum nächsten Lauf verändern.");
    }

    public async Task<TaskRuleDto> SetActiveAsync(Guid id, TaskRuleActivation input, bool enabled, ClaimsPrincipal user, CancellationToken ct)
    {
        await RequireAdmin(user, ct);
        await using var session = await factory.OpenAsync(ct);
        var db = session.Context;
        await using var transaction = await SalesTaskPlanningService.LockAsync(db, ct);
        var rule = await Find(db, id, ct);
        CheckVersion(rule, input.Version);
        if (enabled)
        {
            ValidateProof(input.PreviewToken, rule, db.CurrentTenantId, user.FindFirstValue("sub"), DateTimeOffset.UtcNow);
            await TaskRuleEngine.ValidateReferencesAsync(db, TaskRuleEngine.Read(rule), ct);
        }
        rule.IsEnabled = enabled;
        rule.Version++;
        rule.UpdatedAt = DateTimeOffset.UtcNow;
        rule.UpdatedBy = user.FindFirstValue("sub");
        await db.SaveChangesAsync(ct);
        await CustomerOwnershipService.RequestAsync(db, ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return TaskRuleEngine.Describe(rule);
    }

    public async Task<int> DeleteAsync(Guid id, int version, ClaimsPrincipal user, CancellationToken ct)
    {
        await RequireAdmin(user, ct);
        await using var session = await factory.OpenAsync(ct);
        var db = session.Context;
        await using var transaction = await SalesTaskPlanningService.LockAsync(db, ct);
        var rule = await Find(db, id, ct);
        CheckVersion(rule, version);
        var removed = await TaskRuleReferences.RemoveAsync(db, [rule.Code], ct);
        // Keep the original ID/code for historical tasks and prevent default seeding from recreating it.
        rule.AutomationMode = "deleted-task-filter";
        rule.IsEnabled = false;
        rule.Version++;
        rule.UpdatedAt = DateTimeOffset.UtcNow;
        rule.UpdatedBy = user.FindFirstValue("sub");
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return removed;
    }

    public void ValidateProof(string? token, SalesRuleDefinition rule, Guid tenant, string? subject, DateTimeOffset now)
    {
        try
        {
            var proof = JsonSerializer.Deserialize<PreviewProof>(protection.CreateProtector("Sales.TaskRules.Preview.v1").Unprotect(token ?? ""));
            if (proof is null || proof.Tenant != tenant || proof.Subject != subject || proof.Id != rule.Id
                || proof.Version != rule.Version || proof.Hash != Fingerprint(rule) || proof.Expires <= now)
                throw new CryptographicException();
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException or ArgumentException)
        { throw new TaskRuleConflictException("Bitte die gespeicherte Regel erneut in der Vorschau prüfen und anschließend aktivieren."); }
    }

    private static string Fingerprint(SalesRuleDefinition rule) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rule.Name + "\n" + rule.Description + "\n" + rule.ParametersJson)));
    private sealed record PreviewProof(Guid Tenant, string Subject, Guid Id, int Version, string Hash, DateTimeOffset Expires);
    private static async Task<SalesRuleDefinition> Find(SalesPlattformDbContext db, Guid id, CancellationToken ct)
        => await db.SalesRuleDefinitions.SingleOrDefaultAsync(r => r.Id == id && r.AutomationMode == TaskRuleEngine.Mode, ct) ?? throw new KeyNotFoundException();
    private static void CheckVersion(SalesRuleDefinition rule, int version)
    {
        if (rule.Version != version) throw new TaskRuleConflictException("Die Regel wurde inzwischen geändert. Bitte neu laden.");
    }
}

public static class TaskRuleEndpoints
{
    public static void MapTaskRuleEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/task-rules").RequireAuthorization("sales-access");
        group.AddEndpointFilter(async (invocation, next) =>
        {
            try { return await next(invocation); }
            catch (UnauthorizedAccessException) { return Results.Forbid(); }
            catch (KeyNotFoundException) { return Results.NotFound(); }
            catch (ArgumentException ex) { return Results.BadRequest(new { message = ex.Message }); }
            catch (TaskRuleConflictException ex) { return Results.Conflict(new { message = ex.Message }); }
        });
        group.MapGet("/", async (ClaimsPrincipal user, TaskRuleService service, CancellationToken ct) => Results.Ok(await service.ListAsync(user, ct)));
        group.MapPost("/", async (TaskRuleInput input, ClaimsPrincipal user, TaskRuleService service, CancellationToken ct) => Results.Ok(await service.SaveAsync(null, input, user, ct)));
        group.MapPut("/{id:guid}", async (Guid id, TaskRuleInput input, ClaimsPrincipal user, TaskRuleService service, CancellationToken ct) => Results.Ok(await service.SaveAsync(id, input, user, ct)));
        group.MapPost("/{id:guid}/preview", async (Guid id, ClaimsPrincipal user, TaskRuleService service, CancellationToken ct) => Results.Ok(await service.PreviewAsync(id, user, ct)));
        group.MapPost("/{id:guid}/delete", async (Guid id, TaskRuleActivation input, ClaimsPrincipal user, TaskRuleService service, CancellationToken ct)
            => Results.Ok(new { removedReferences = await service.DeleteAsync(id, input.Version, user, ct) }));
        group.MapPost("/{id:guid}/activate", async (Guid id, TaskRuleActivation input, ClaimsPrincipal user, TaskRuleService service, CancellationToken ct) => Results.Ok(await service.SetActiveAsync(id, input, true, user, ct)));
        group.MapPost("/{id:guid}/deactivate", async (Guid id, TaskRuleActivation input, ClaimsPrincipal user, TaskRuleService service, CancellationToken ct) => Results.Ok(await service.SetActiveAsync(id, input, false, user, ct)));
    }
}

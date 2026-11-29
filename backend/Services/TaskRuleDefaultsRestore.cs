using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;

namespace SalesPlattform.Backend.Services;

public sealed record RestoreTaskRuleDefaults(string PreviewToken);
public sealed record TaskRuleArtifactEntry(Guid Id, string Code, string DisplayName, string? Description,
    bool Enabled, TaskRuleConfiguration Configuration, string CaseExplanation, int ExportedVersion);
public sealed record TaskRuleArtifact(int SchemaVersion, Guid TenantId, string Revision, string Description, TaskRuleArtifactEntry[] Rules)
{
    private static readonly Lazy<TaskRuleArtifact> Loaded = new(() => {
        var assembly = typeof(TaskRuleArtifact).Assembly;
        using var stream = assembly.GetManifestResourceStream(assembly.GetManifestResourceNames()
            .Single(n => n.EndsWith("RuleArtifacts.task-rules.defaults.json", StringComparison.Ordinal)))!;
        var artifact = JsonSerializer.Deserialize<TaskRuleArtifact>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidOperationException("Regeldatei ist leer.");
        Validate(artifact);
        return artifact;
    });
    public static TaskRuleArtifact Current => Loaded.Value;

    internal static void Validate(TaskRuleArtifact artifact)
    {
        if (artifact.SchemaVersion != 1 || artifact.TenantId == Guid.Empty || string.IsNullOrWhiteSpace(artifact.Revision)
            || artifact.Rules.Length == 0 || artifact.Rules.Select(r => r.Id).Distinct().Count() != artifact.Rules.Length
            || artifact.Rules.Select(r => r.Code).Distinct().Count() != artifact.Rules.Length)
            throw new ArgumentException("Ungültige Regeldatei oder doppelte Regelkennungen.");
        foreach (var rule in artifact.Rules)
        {
            if (rule.Id == Guid.Empty || string.IsNullOrWhiteSpace(rule.Code) || rule.Code.Length > 50
                || string.IsNullOrWhiteSpace(rule.DisplayName) || rule.DisplayName.Length > 200 || rule.Description?.Length > 2000)
                throw new ArgumentException("Ungültiger Regeleintrag in der Datei.");
            TaskRuleEngine.Validate(rule.Configuration);
            if (rule.Enabled && rule.Configuration.Source == "work-item")
                throw new ArgumentException("Historische Vorgangsfilter dürfen nicht aktiviert werden.");
        }
    }
}

public sealed partial class TaskRuleService
{
    private sealed record RestoreProof(Guid Tenant, string? Actor, string State, string Artifact, DateTimeOffset ExpiresAt);
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    internal static string RuleState(IEnumerable<SalesRuleDefinition> rules) => Hash(JsonSerializer.Serialize(rules.OrderBy(r => r.Id)
        .Select(r => new { r.Id, r.Code, r.Name, r.Description, r.IsEnabled, r.AutomationMode, r.Version, r.ParametersJson })));
    private static bool IsVisibleRule(SalesRuleDefinition rule) => rule.AutomationMode is TaskRuleEngine.Mode or "deleted-task-filter";

    public async Task<object> PreviewDefaultsAsync(ClaimsPrincipal user, CancellationToken ct)
    {
        await RequireAdmin(user, ct);
        await using var session = await factory.OpenReadOnlyAsync(ct);
        var db = session.Context;
        var artifact = TaskRuleArtifact.Current;
        if (artifact.TenantId != db.CurrentTenantId) throw new ArgumentException("Für diesen Mandanten liegt keine Regeldatei vor.");
        var rules = (await db.SalesRuleDefinitions.AsNoTracking().ToArrayAsync(ct)).Where(IsVisibleRule).ToArray();
        var proof = new RestoreProof(db.CurrentTenantId, user.FindFirstValue("sub"), RuleState(rules),
            Hash(JsonSerializer.Serialize(artifact)), DateTimeOffset.UtcNow.AddMinutes(10));
        return new { artifact.Revision, Rules = artifact.Rules.Select(r => new { r.Code, r.DisplayName, r.Enabled, r.CaseExplanation }),
            AdditionalRulesToDeactivate = rules.Where(r => r.IsEnabled && !artifact.Rules.Any(a => a.Code == r.Code)).Select(r => r.Name).ToArray(),
            PreviewToken = protection.CreateProtector("Sales.TaskRules.Restore.v1").Protect(JsonSerializer.Serialize(proof)) };
    }

    public async Task<object> RestoreDefaultsAsync(RestoreTaskRuleDefaults input, ClaimsPrincipal user, CancellationToken ct)
    {
        await RequireAdmin(user, ct);
        await using var session = await factory.OpenAsync(ct);
        var db = session.Context;
        await using var transaction = await SalesTaskPlanningService.LockAsync(db, ct);
        RestoreProof? proof;
        try { proof = JsonSerializer.Deserialize<RestoreProof>(protection.CreateProtector("Sales.TaskRules.Restore.v1").Unprotect(input.PreviewToken)); }
        catch (Exception ex) when (ex is CryptographicException or JsonException or ArgumentException)
        { throw new TaskRuleConflictException("Bitte die Wiederherstellung erneut prüfen und bestätigen."); }
        var rules = (await db.SalesRuleDefinitions.ToArrayAsync(ct)).Where(IsVisibleRule).ToArray();
        var artifact = TaskRuleArtifact.Current;
        if (proof is null || proof.Tenant != db.CurrentTenantId || artifact.TenantId != db.CurrentTenantId
            || proof.Actor != user.FindFirstValue("sub") || proof.ExpiresAt < DateTimeOffset.UtcNow
            || proof.State != RuleState(rules) || proof.Artifact != Hash(JsonSerializer.Serialize(artifact)))
            throw new TaskRuleConflictException("Der Regelbestand oder die Datei hat sich geändert. Bitte Vorschau erneut öffnen.");
        var changed = await ApplyDefaultsAsync(db, artifact, user.FindFirstValue("sub"), ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return new { changed, artifact.Revision };
    }

    internal static async Task<int> ApplyDefaultsAsync(SalesPlattformDbContext db, TaskRuleArtifact artifact, string? actor, CancellationToken ct)
    {
        TaskRuleArtifact.Validate(artifact);
        if (artifact.TenantId != db.CurrentTenantId) throw new UnauthorizedAccessException();
        var rules = await db.SalesRuleDefinitions.ToArrayAsync(ct);
        // Validate references and collisions before mutating any tracked definition.
        foreach (var entry in artifact.Rules)
        {
            if (entry.Configuration.Source != "work-item")
                await TaskRuleEngine.ValidateReferencesAsync(db, entry.Configuration, ct);
            if (rules.Any(r => r.Id == entry.Id && r.Code != entry.Code)
                || rules.Count(r => r.Code == entry.Code) > 1
                || rules.Any(r => r.Code == entry.Code && !IsVisibleRule(r)))
                throw new TaskRuleConflictException("Eine Regelkennung kollidiert mit einem bestehenden Datensatz.");
        }
        var now = DateTimeOffset.UtcNow;
        var changed = 0;
        foreach (var entry in artifact.Rules)
        {
            var rule = rules.SingleOrDefault(r => r.Code == entry.Code);
            var json = JsonSerializer.Serialize(entry.Configuration);
            if (rule is not null && rule.Name == entry.DisplayName && rule.Description == entry.Description
                && rule.IsEnabled == entry.Enabled && rule.AutomationMode == TaskRuleEngine.Mode
                && JsonSerializer.Serialize(TaskRuleEngine.Read(rule)) == json) continue;
            if (rule is null)
            {
                rule = new SalesRuleDefinition { Id = entry.Id, TenantId = db.CurrentTenantId, Code = entry.Code,
                    Name = entry.DisplayName, AutomationMode = TaskRuleEngine.Mode };
                db.SalesRuleDefinitions.Add(rule);
            }
            rule.Name = entry.DisplayName; rule.Description = entry.Description; rule.IsEnabled = entry.Enabled;
            rule.AutomationMode = TaskRuleEngine.Mode; rule.ParametersJson = json; rule.Version++;
            rule.UpdatedAt = now; rule.UpdatedBy = actor ?? "admin:restore-rules"; changed++;
        }
        foreach (var rule in rules.Where(r => IsVisibleRule(r) && r.IsEnabled && !artifact.Rules.Any(e => e.Code == r.Code)))
        {
            rule.IsEnabled = false; rule.Version++; rule.UpdatedAt = now; rule.UpdatedBy = actor ?? "admin:restore-rules"; changed++;
        }
        await db.SaveChangesAsync(ct);
        return changed;
    }
}

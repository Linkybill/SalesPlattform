using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;

namespace SalesPlattform.Backend.Services;

public static class TaskRuleDefaults
{
    public sealed record Default(string Code, string Title, string Description, TaskRuleConfiguration Configuration);
    public static IReadOnlyList<Default> Definitions { get; } = [
        new("DEFAULT-RENEWAL", "Verlängerungsgespräch",
            "Ordnet Vertragsvorgänge aus R-06 ohne anderen offenen Folgeschritt der Vertragsverlängerung zu. Aktive, nicht abgelaufene Verträge werden bereits vor Fälligkeit berücksichtigt.",
            new("work-item", "renewal-conversation", "Verlängerungsgespräch", 100,
                [[new("targetType", "eq", "contract"), new("sourceRule", "eq", "R-06"), new("otherStep", "eq", "false")]])),
        new("DEFAULT-REACTIVATION", "Lead-Reaktivierungsanruf",
            "Ordnet Reaktivierungsvorgänge zu Leads mit dokumentiertem Kontakt und Telefonnummer zu. Ein anderer offener Folgeschritt verhindert die Zuweisung; die Kontaktpause bestimmt weiterhin R-07.",
            new("work-item", "lead-reactivation-call", "Lead-Reaktivierungsanruf", 90,
                [[new("targetType", "eq", "lead"), new("workType", "eq", "lead-reactivation"), new("lastContact", "present", ""), new("phone", "present", ""), new("otherStep", "eq", "false")]])),
        new("DEFAULT-COLD-CALL", "Kaltakquise-Anruf",
            "Lead-Erstreaktion, Anruf-Folgeaktion oder Anruf-Langläufer ohne dokumentierten letzten Kontakt, mit Telefonnummer und ohne anderen offenen Folgeschritt. Die vorhandenen Arbeitsvorgänge behalten ihre Identität und Fälligkeit.",
            new("work-item", "cold-call", "Kaltakquise-Anruf", 80,
                new[] { "lead-first-response", "call-follow-up", "call-long-runner" }.Select(type => new TaskRuleCondition[] {
                    new("targetType", "eq", "lead"), new("workType", "eq", type), new("lastContact", "missing", ""), new("phone", "present", ""), new("otherStep", "eq", "false") }).ToArray())),
        new("DEFAULT-FOLLOW-UP", "Wiedervorlage bearbeiten",
            "Folgeschritte mit Vorgänger sowie Angebots-/Anruf-Folgeaktionen ohne ausstehende Freigabe. Bei Vorgängen ohne Vorgänger darf kein anderer offener Folgeschritt vorliegen. Die höher priorisierten Kategorien werden zuerst geprüft.",
            new("work-item", "follow-up", "Wiedervorlage bearbeiten", 70,
                new TaskRuleCondition[][] { [new("previousStep", "eq", "true"), new("requiresApproval", "eq", "false")] }
                    .Concat(new[] { "offer-follow-up", "call-follow-up", "call-long-runner" }.Select(type => new TaskRuleCondition[] {
                        new("workType", "eq", type), new("requiresApproval", "eq", "false"), new("otherStep", "eq", "false") })).ToArray()))
    ];

    // Callers share the tenant planning lock. Never overwrite an operator's changes.
    public static async Task EnsureAsync(SalesPlattformDbContext db, CancellationToken ct)
    {
        var codes = Definitions.Select(d => d.Code).ToArray();
        var existing = await db.SalesRuleDefinitions.Where(r => codes.Contains(r.Code)).Select(r => r.Code).ToHashSetAsync(ct);
        foreach (var definition in Definitions.Where(d => !existing.Contains(d.Code)))
            db.SalesRuleDefinitions.Add(new SalesRuleDefinition {
                Id = new Guid(MD5.HashData(Encoding.UTF8.GetBytes($"{db.CurrentTenantId}:task-default:{definition.Code}"))),
                TenantId = db.CurrentTenantId, Code = definition.Code, Name = definition.Title, Description = definition.Description,
                AutomationMode = TaskRuleEngine.Mode, IsEnabled = true, Version = 1,
                ParametersJson = JsonSerializer.Serialize(definition.Configuration), UpdatedAt = DateTimeOffset.UtcNow, UpdatedBy = "system:task-rule-defaults"
            });
        // Upgrade legacy JSON shape without replacing the operator's filters or active state.
        foreach (var rule in await db.SalesRuleDefinitions.Where(r => r.AutomationMode == TaskRuleEngine.Mode).ToArrayAsync(ct))
        {
            using var json = JsonDocument.Parse(rule.ParametersJson!);
            if (!json.RootElement.EnumerateObject().Any(p => p.Name.Equals("category", StringComparison.OrdinalIgnoreCase)
                || p.Name.Equals("taskTitle", StringComparison.OrdinalIgnoreCase))) continue;
            rule.ParametersJson = JsonSerializer.Serialize(TaskRuleEngine.Read(rule));
            rule.Version++;
            rule.UpdatedAt = DateTimeOffset.UtcNow;
        }
        await db.SaveChangesAsync(ct);
    }
}

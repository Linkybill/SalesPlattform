using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;

namespace SalesPlattform.Backend.Services;

public static class TaskRuleDefaults
{
    public sealed record Default(string Code, string Title, string Description, TaskRuleConfiguration Configuration);
    public static IReadOnlyList<Default> LegacyDefinitions { get; } = [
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

    // Stable codes retain profile quantities, navigation links and historical assignments.
    public static IReadOnlyList<Default> Definitions { get; } = [
        new("DEFAULT-RENEWAL", "Verlängerungsgespräch",
            "Erzeugt eine Aufgabe für aktive Verträge von Bestandskunden, deren Vertragsende in den nächsten 90 Tagen liegt. Die Aufgabe geht an den zugeordneten CRM-Kundenbesitzer. Die Frist ist im Filter editierbar.",
            new TaskRuleConfiguration("contract", "renewal-conversation", "Verlängerungsgespräch", 100, [[new("contractEnd", "withinDays", "90")]]) { DeduplicationFields = ["contractEnd"] }),
        new("DEFAULT-REACTIVATION", "Lead-Reaktivierungsanruf",
            "Erzeugt eine Aufgabe für aktive Leads mit Telefonnummer, deren letzter dokumentierter Kontakt mindestens 90 Tage zurückliegt. Kunden mit gewonnenem Deal sind ausgeschlossen. Die Kontaktpause ist im Filter editierbar.",
            new("lead", "lead-reactivation-call", "Lead-Reaktivierungsanruf", 90, [[new("lastContact", "olderThan", "90"), new("phone", "present", "")]])),
        new("DEFAULT-COLD-CALL", "Kaltakquise-Anruf",
            "Erzeugt eine Aufgabe für aktive Leads mit Telefonnummer ohne dokumentierten letzten Kontakt. Kunden mit gewonnenem Deal sind ausgeschlossen. Ein vorhandener Arbeitsvorgang ist keine Voraussetzung.",
            new("lead", "cold-call", "Kaltakquise-Anruf", 80, [[new("lastContact", "missing", ""), new("phone", "present", "")]])),
        LegacyDefinitions.Single(d => d.Code == "DEFAULT-FOLLOW-UP")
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
                AutomationMode = TaskRuleEngine.Mode, IsEnabled = definition.Configuration.Source != "work-item", Version = 1,
                ParametersJson = JsonSerializer.Serialize(definition.Configuration), UpdatedAt = DateTimeOffset.UtcNow, UpdatedBy = "system:task-rule-defaults"
            });
        // Upgrade legacy JSON shape without replacing the operator's filters or active state.
        foreach (var rule in await db.SalesRuleDefinitions.Where(r => r.AutomationMode == TaskRuleEngine.Mode).ToArrayAsync(ct))
        {
            var current = TaskRuleEngine.Read(rule);
            if (current.Source == "work-item")
            {
                var legacy = LegacyDefinitions.FirstOrDefault(d => d.Code == rule.Code);
                var replacement = Definitions.FirstOrDefault(d => d.Code == rule.Code && d.Configuration.Source != "work-item");
                // Only translate known, unchanged filters. Individual filter edits stay available for manual conversion.
                if (replacement is not null && legacy is not null
                    && current.Scope == legacy.Configuration.Scope
                    && JsonSerializer.Serialize(current.Groups) == JsonSerializer.Serialize(legacy.Configuration.Groups))
                {
                    rule.ParametersJson = JsonSerializer.Serialize(replacement.Configuration with { Priority = current.Priority });
                    if (rule.Description == legacy.Description) rule.Description = replacement.Description;
                    rule.Version++;
                    rule.UpdatedAt = DateTimeOffset.UtcNow;
                    rule.UpdatedBy = "system:task-filter-generation";
                }
                else if (rule.IsEnabled)
                {
                    rule.IsEnabled = false;
                    rule.Version++;
                    rule.UpdatedAt = DateTimeOffset.UtcNow;
                    rule.UpdatedBy = "system:legacy-filter-disabled";
                }
            }
            using var json = JsonDocument.Parse(rule.ParametersJson!);
            if (!json.RootElement.EnumerateObject().Any(p => p.Name.Equals("category", StringComparison.OrdinalIgnoreCase)
                || p.Name.Equals("taskTitle", StringComparison.OrdinalIgnoreCase))
                && json.RootElement.EnumerateObject().Any(p => p.Name.Equals("deduplicationFields", StringComparison.OrdinalIgnoreCase))) continue;
            rule.ParametersJson = JsonSerializer.Serialize(TaskRuleEngine.Read(rule));
            rule.Version++;
            rule.UpdatedAt = DateTimeOffset.UtcNow;
        }
        await db.SaveChangesAsync(ct);
    }
}

using System.Globalization;
namespace SalesPlattform.Backend.Services;

internal static class TaskRuleGraphValidation
{
    internal static void Validate(TaskRuleConfiguration config)
    {
        var sources = TaskRuleDataCatalog.Sources.ToDictionary(s => s.Key);
        if (!sources.ContainsKey(config.Source)) throw new ArgumentException("Unbekannte fachliche Datenquelle.");
        if (config.Scope is not ("customer" or "acquisition")) throw new ArgumentException("Bitte Bestandskunden oder Nichtbestandskunden auswählen.");
        if (config.Priority is < 0 or > 100 || config.Groups is null || config.Groups.Length is < 1 or > 8
            || config.Groups.Any(g => g is null || g.Length is < 1 or > 10) || config.Groups.Sum(g => g.Length) > 40)
            throw new ArgumentException("Ungültige Priorität oder Filtergruppen; maximal 8 Gruppen, 10 Bedingungen je Gruppe, 40 insgesamt.");
        if (config.Bindings is null || config.Bindings.Length > 16) throw new ArgumentException("Höchstens 16 verknüpfte Quellen sind zulässig.");
        var aliases = new Dictionary<string, string> { ["target"] = config.Source };
        foreach (var b in config.Bindings)
        {
            if (string.IsNullOrWhiteSpace(b.Alias) || b.Alias.Length > 80 || b.Alias.Contains('.') || aliases.ContainsKey(b.Alias)
                || !aliases.TryGetValue(b.From, out var parent) || b.Quantifier is not ("any" or "none")
                || !TaskRuleDataCatalog.Links.Any(l => l.From == parent && l.To == b.Source && l.ForeignKey == b.ForeignKey && l.Reverse == b.Reverse))
                throw new ArgumentException("Quellen müssen über eine gültige Beziehung mit einem vorherigen Alias verbunden werden. Zyklen und freie Kreuzprodukte sind nicht erlaubt.");
            aliases.Add(b.Alias, b.Source);
        }
        foreach (var c in config.Groups.SelectMany(g => g))
        {
            if (c is null || c.Value is null || c.Value.Length > 200 || !aliases.TryGetValue(c.Entity, out var source))
                throw new ArgumentException("Ungültige Bedingung oder unbekannter Quellalias.");
            var field = sources[source].Fields.FirstOrDefault(f => f.Key == c.Field);
            if (field is null || !field.Operators.Contains(c.Operator)) throw new ArgumentException("Feld und Operator mit dem gemeinsamen Quellenkatalog abgleichen.");
            if (c.Operator is "present" or "missing") continue;
            var valid = c.Operator is "olderThan" or "withinDays" or "afterDays"
                ? decimal.TryParse(c.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var days) && days is >= 0 and <= 36500
                : field.Kind switch {
                    "number" => decimal.TryParse(c.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out _),
                    "date" => DateTimeOffset.TryParse(c.Value, CultureInfo.InvariantCulture, DateTimeStyles.None, out _),
                    "boolean" => bool.TryParse(c.Value, out _), "id" => Guid.TryParse(c.Value, out var id) && id != Guid.Empty,
                    _ => !string.IsNullOrWhiteSpace(c.Value)
                };
            if (!valid) throw new ArgumentException($"Ungültiger Wert für {c.Field}.");
        }
        if (config.NotificationAudience is not ("none" or "owner" or "management")) throw new ArgumentException("Ungültige Benachrichtigungsart.");
        if (config.Escalation is { } escalation) {
            if (escalation.Conditions is null || escalation.Conditions.Any(c => c.Entity != "target"))
                throw new ArgumentException("Eskalationskriterien beziehen sich auf die Aufgabenquelle.");
            Validate(config with { Groups = [escalation.Conditions], Bindings = [], Escalation = null,
                DeduplicationFields = [], Priority = escalation.Priority, NotificationAudience = escalation.NotificationAudience });
        }
        if (config.DueOffsetDays is < -36500 or > 36500 || config.DueField is not null
            && !sources[config.Source].Fields.Any(f => f.Key == config.DueField && f.Kind == "date"))
            throw new ArgumentException("Fälligkeit muss ein Datumsfeld der Aufgabenquelle mit gültigem Tagesversatz verwenden.");
        bool ValidCaseField(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return false;
            var parts = key.Split('.');
            var alias = parts.Length == 1 ? "target" : parts[0];
            var field = parts[^1];
            if (parts.Length > 2 || !aliases.TryGetValue(alias, out var source)
                || !sources[source].Fields.Any(f => f.Key == field && f.CanDefineCase)) return false;
            while (alias != "target")
            {
                var binding = config.Bindings.Single(b => b.Alias == alias);
                if (binding.Quantifier != "any") return false;
                alias = binding.From;
            }
            return true;
        }
        if (config.DeduplicationFields is null || config.DeduplicationFields.Length > 8
            || config.DeduplicationFields.Distinct().Count() != config.DeduplicationFields.Length
            || config.DeduplicationFields.Any(key => !ValidCaseField(key)))
            throw new ArgumentException("Höchstens acht verschiedene Fallfelder aus der Aufgabenquelle oder positiv verknüpften Quellen (alias.feld). Kein Treffer-Beziehungen besitzen keine Fallwerte.");
    }
}

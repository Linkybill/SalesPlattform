using System.Text.Json;

namespace SalesPlattform.Backend.Integrations.Zoho;

internal static class ZohoHookRecordDiagnostic
{
    // Deliberately show identifying business fields, never entire provider payloads or tokens.
    internal static string Describe(string? module, string? id, string? operation,
        string? json, string source)
    {
        var fields = new List<string>();
        if (json is not null)
        {
            try
            {
                using var document = JsonDocument.Parse(json);
                if (document.RootElement.ValueKind == JsonValueKind.Object)
                    foreach (var key in new[] { "Subject", "Event_Title", "Full_Name", "First_Name", "Last_Name",
                        "Account_Name", "Deal_Name", "Product_Name", "Start_DateTime", "End_DateTime" })
                        if (document.RootElement.TryGetProperty(key, out var value)
                            && value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString()))
                            fields.Add($"{key}: {Clean(value.GetString()!)}");
            }
            catch (JsonException) { }
        }
        var content = fields.Count > 0
            ? $"Inhalt ({source}): {string.Join("; ", fields)}"
            : "Kein Datensatzinhalt verfügbar; der Hook enthält nur Datensatzreferenzen.";
        return $"Zoho {Clean(module ?? "unbekannt")}/{Clean(id ?? "unbekannt")} "
            + $"({Clean(operation ?? "unbekannt")}): {content}";
    }

    private static string Clean(string value)
        => new string(value.Where(c => !char.IsControl(c)).Take(160).ToArray());
}

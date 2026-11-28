using System.ComponentModel;
using Microsoft.Extensions.AI;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace SalesPlattform.Backend.Strategy;

internal sealed partial class SalesOperationsTools
{
    private const string ModelInfo = "sales_model_info";
    private const string ModelInfoDescription = "Liest das Fachmodell und Arbeitsabläufe nach Thema: overview, filters, task_cases, distribution, assignments, tasks. Vor entsprechenden Arbeiten abrufen. Keine Kundendaten oder Schreibwirkung. Aktuelle Felder/IDs separat über sales_rule_options laden.";

    [McpServerTool(Name = ModelInfo, ReadOnly = true), Description(ModelInfoDescription)]
    public object GetModelInfo([Description("Thema: overview, filters, task_cases, distribution, assignments oder tasks.")] string topic)
    {
        _ = Http; // Same verified tenant boundary as all other agent tools.
        var content = topic switch
        {
            "overview" => Section("DATEN UND BEGRIFFE", "AUFGABENFILTER, VERTEILREGEL, ZEITRAUM, ZUWEISUNG"),
            "filters" => SalesChatSkills.RuleInstructions + "\n\n" + Section("ABLAUF", null),
            "task_cases" => Section("GRENZEN UND ARBEITSWEISE", "ABLAUF") + "\n\n" + CaseRecommendations,
            "distribution" => Section("AUFGABENFILTER, VERTEILREGEL, ZEITRAUM, ZUWEISUNG", "GRENZEN UND ARBEITSWEISE") + "\n\n" + SalesChatSkills.DailyPlanInstructions,
            "assignments" => Section("DATEN UND BEGRIFFE", "AUFGABENFILTER, VERTEILREGEL, ZEITRAUM, ZUWEISUNG") + "\n\n" + SalesChatSkills.AssignmentInstructions,
            "tasks" => SalesChatSkills.TaskInstructions,
            _ => throw new McpException("Unbekanntes Thema. Erlaubt: overview, filters, task_cases, distribution, assignments, tasks.")
        };
        return new { version = "2026-11-28.2", topic, content,
            fieldCatalogTool = "sales_rule_options", distributionCatalogTool = "sales_daily_plan_options",
            topics = new[] { "overview", "filters", "task_cases", "distribution", "assignments", "tasks" } };
    }

    private const string CaseRecommendations = """
        AUFGABENFALL AKTIV EMPFEHLEN
        Die Datenstruktur zeigt mögliche Wiederholungen, nicht die fachliche Absicht. Empfiehl anhand
        des Benutzerauftrags und sales_rule_options.deduplication die kleinste passende Feldauswahl.
        Stelle einen konkreten Vorschlag mit Begründung zur Bestätigung, statt technische Schlüssel abzufragen.
        - Vertragsverlängerung: contractEnd. Vorschlag: einmal je Vertrag und Vertragsende; bei neuem
          Vertragsende erneut, sobald der Vertrag wieder im gewählten Fristfenster liegt.
        - Regelmäßige Kundenpflege: lastContact. Nach neu dokumentiertem Kontakt beginnt ein neuer Fall;
          eine Aufgabe entsteht erst, wenn die Kontaktfrist wieder erreicht ist. Erledigen ohne aktualisierten
          CRM-Kontakt erzeugt keinen neuen Fall. Bei source lead ist dies der Lead-Kontakt, sonst Kundenkontakt.
        - Einmalige Erstansprache: leere Liste, einmal je Lead. Nicht pauschal lastContact hinzufügen.
        - Bearbeitung je Deal-Stufe: stage nur vorschlagen, wenn jede andere Stufe einen eigenen Fall
          begründen soll. Pipeline/Status nur bei entsprechender fachlicher Bedeutung ergänzen.
          Rückkehr zur schon bearbeiteten gleichen Wertekombination erzeugt keinen weiteren Fall;
          stage ist keine Ereignis-ID. Wiederholten Stufeneintritt nicht versprechen.
        Kein automatisches Übernehmen aller Filterfelder: Filterkriterien bestimmen Treffer, Fallfelder
        bestimmen deren Identität. Keine IDs/Termine erfinden, keine Felder verwandter Entitäten als
        frei wählbare Fallfelder behaupten; es gelten die Quellen im Katalog.
        Für jede Empfehlung kurz erklären: erste Erstellung bei passendem Filter; erneute Erstellung
        erst bei neuer Feldkombination UND weiterhin passendem Filter UND ohne offene Aufgabe am Ziel.
        Gleiche Kombination bleibt auch nach Erledigung gesperrt. Reiner Zeitablauf genügt nicht.
        Wenn fachlich unklar, eine gezielte Frage mit empfohlener Option stellen. Bei Änderungen vorhandene
        deduplicationFields erhalten, sofern keine Änderung der Wiederholung beauftragt ist.
        Die Empfehlung darf als klar beschriebener Entwurf vorbereitet werden. Speichern und Aktivieren
        benötigen die bestehenden Bestätigungen; kein zusätzlicher technischer Freigabeschritt.
        """;

    private static string Section(string start, string? end)
    {
        var text = SalesChatDomain.Instructions;
        var first = text.IndexOf(start, StringComparison.Ordinal);
        var last = end is null ? text.Length : text.IndexOf(end, first + start.Length, StringComparison.Ordinal);
        return text[first..last].Trim();
    }
}

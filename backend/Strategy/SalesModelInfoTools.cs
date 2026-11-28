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
            "task_cases" => Section("GRENZEN UND ARBEITSWEISE", "ABLAUF"),
            "distribution" => Section("AUFGABENFILTER, VERTEILREGEL, ZEITRAUM, ZUWEISUNG", "GRENZEN UND ARBEITSWEISE") + "\n\n" + SalesChatSkills.DailyPlanInstructions,
            "assignments" => Section("DATEN UND BEGRIFFE", "AUFGABENFILTER, VERTEILREGEL, ZEITRAUM, ZUWEISUNG") + "\n\n" + SalesChatSkills.AssignmentInstructions,
            "tasks" => SalesChatSkills.TaskInstructions,
            _ => throw new McpException("Unbekanntes Thema. Erlaubt: overview, filters, task_cases, distribution, assignments, tasks.")
        };
        return new { version = "2026-11-28.1", topic, content,
            fieldCatalogTool = "sales_rule_options", distributionCatalogTool = "sales_daily_plan_options",
            topics = new[] { "overview", "filters", "task_cases", "distribution", "assignments", "tasks" } };
    }

    private static string Section(string start, string? end)
    {
        var text = SalesChatDomain.Instructions;
        var first = text.IndexOf(start, StringComparison.Ordinal);
        var last = end is null ? text.Length : text.IndexOf(end, first + start.Length, StringComparison.Ordinal);
        return text[first..last].Trim();
    }
}

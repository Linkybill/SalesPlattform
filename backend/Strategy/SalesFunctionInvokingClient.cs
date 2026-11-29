using Microsoft.Extensions.AI;
using System.Text.Json;

namespace SalesPlattform.Backend.Strategy;

// Keep the SDK's dispatch and approval handling. Only improve unknown-tool feedback.
internal sealed class SalesFunctionInvokingClient(IChatClient inner, string[] availableTools)
    : FunctionInvokingChatClient(inner)
{
    protected override IList<ChatMessage> CreateResponseMessages(ReadOnlySpan<FunctionInvocationResult> results)
    {
        var messages = base.CreateResponseMessages(results);
        foreach (var result in results)
        {
            var unknown = result.Status == FunctionInvocationStatus.NotFound;
            var invalidArguments = result.Status == FunctionInvocationStatus.Exception && HasJsonError(result.Exception);
            if (!unknown && !invalidArguments) continue;
            foreach (var message in messages)
                for (var i = 0; i < message.Contents.Count; i++)
                    if (message.Contents[i] is FunctionResultContent content && content.CallId == result.CallContent.CallId)
                        message.Contents[i] = new FunctionResultContent(content.CallId, new
                        {
                            error = unknown ? "unknown_sales_tool" : "invalid_tool_arguments",
                            availableTools,
                            nextStep = unknown
                                ? "Kein Werkzeug wurde ausgeführt. Rufe eine der angebotenen Sales-Funktionen direkt auf; es gibt keinen tool_manager. Bei Filteranlage zuerst sales_rule_options: enthält Anleitung, Aufgabenfälle und Feldkatalog gemeinsam. Behalte den ursprünglichen Benutzerauftrag und bereits genannte Kriterien bei. Frage nicht erneut, was der Benutzer erreichen möchte. Keine technischen Rückfragen an den Benutzer."
                                : "Die Argumente passen nicht zum Werkzeugschema; kein gültiger Vorschlag wurde erzeugt. Korrigiere die JSON-Struktur selbst und rufe dasselbe Werkzeug erneut auf. configuration.groups ist ein Array von Arrays: [[{entity:'customer',field:'lastContact',operator:'olderThan',value:'28'}]]. Werte sind Zeichenketten; deduplicationFields ist ein Array von Feldnamen. Bewahre die fachlichen Kriterien des Auftrags. Für Korrektur, Vorschau und Vorbereitung keine zusätzliche Erlaubnis erfragen; Speichern bleibt bestätigungspflichtig."
                        });
        }
        return messages;
    }

    private static bool HasJsonError(Exception? error)
        => error is JsonException || error?.InnerException is { } inner && HasJsonError(inner);
}

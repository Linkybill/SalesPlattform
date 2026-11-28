using Microsoft.Extensions.AI;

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
            if (result.Status != FunctionInvocationStatus.NotFound) continue;
            foreach (var message in messages)
                for (var i = 0; i < message.Contents.Count; i++)
                    if (message.Contents[i] is FunctionResultContent content && content.CallId == result.CallContent.CallId)
                        message.Contents[i] = new FunctionResultContent(content.CallId, new
                        {
                            error = "unknown_sales_tool",
                            availableTools,
                            nextStep = "Kein Werkzeug wurde ausgeführt. Rufe eine der angebotenen Sales-Funktionen direkt auf; es gibt keinen tool_manager. Bei Filteranlage zuerst sales_model_info mit topic=filters, danach sales_rule_options. Behalte den ursprünglichen Benutzerauftrag und bereits genannte Kriterien bei. Frage nicht erneut, was der Benutzer erreichen möchte. Keine technischen Rückfragen an den Benutzer."
                        });
        }
        return messages;
    }
}

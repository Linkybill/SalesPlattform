using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;

namespace SalesPlattform.Backend.Strategy;

// A prose proposal is not the confirmation card that this application can save.
internal sealed partial class SalesDraftCompletionClient(IChatClient inner, Func<bool> hasPreparedChange)
    : DelegatingChatClient(inner)
{
    private int repairs;

    public override async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default) => (await RespondAsync(messages, options, false, cancellationToken)).Response;

    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        // Buffer one model turn so an unsupported save prompt is not shown before correction.
        var response = await RespondAsync(messages, options, true, cancellationToken);
        foreach (var update in response.Updates ?? response.Response.ToChatResponseUpdates().ToList()) yield return update;
    }

    private async Task<ModelTurn> RespondAsync(IEnumerable<ChatMessage> messages, ChatOptions? options, bool streaming,
        CancellationToken token)
    {
        var history = messages.ToList();
        var response = await RequestAsync(history, options, streaming, token);
        if (!hasPreparedChange() && !response.Response.Messages.SelectMany(m => m.Contents).OfType<FunctionCallContent>().Any()
            && SavePrompt().IsMatch(response.Response.Text) && repairs++ == 0)
        {
            history.AddRange(response.Response.Messages);
            history.Add(new ChatMessage(ChatRole.System,
                "Es existiert noch keine Bestätigungskarte. Dein Textvorschlag kann nicht gespeichert werden. " +
                "Setze den ursprünglichen Auftrag mit den vorhandenen Kriterien fort: Für Filter fehlende Fachinformationen gesammelt über sales_rule_options laden; bereits geladene Informationen verwenden, " +
                "bei einem beauftragten Filter sales_preview_rule und anschließend sales_prepare_rule verwenden. " +
                "Diese Werkzeuge speichern nicht; sie benötigen keine zusätzliche Zustimmung. Erst die resultierende Karte fragt nach Zustimmung. " +
                "Keine neuen fachlichen Kriterien oder Zustimmung erfinden. Falls wirklich eine fachliche Angabe fehlt, frage nur danach. " +
                "Behaupte keine Speicherung oder Aktivierung ohne erfolgreichen Werkzeugnachweis."));
            response = await RequestAsync(history, options, streaming, token);
        }
        return response;
    }

    private sealed record ModelTurn(ChatResponse Response, List<ChatResponseUpdate>? Updates);

    private async Task<ModelTurn> RequestAsync(IEnumerable<ChatMessage> messages, ChatOptions? options, bool streaming, CancellationToken token)
    {
        if (!streaming) return new(await base.GetResponseAsync(messages, options, token), null);
        var updates = new List<ChatResponseUpdate>();
        await foreach (var update in base.GetStreamingResponseAsync(messages, options, token)) updates.Add(update);
        return new(updates.ToChatResponse(), updates);
    }

    [GeneratedRegex(@"(?:möchtest|soll\b|bitte bestätig)[\s\S]{0,180}(?:speicher|aktivier|vorschlag|entwurf)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SavePrompt();
}

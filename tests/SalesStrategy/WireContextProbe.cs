using System.Text.Json;
using Microsoft.AspNetCore.Http;

internal static class WireContextProbe
{
    internal static bool Enabled;
    internal static bool Live;
    internal static Uri? Endpoint;
    internal static int Requests;
    internal static string? LastPreparedArguments;
    internal static readonly SalesPlattform.Backend.Strategy.SalesChatTurn[] History =
        [new("user", "Vorheriger Benutzerauftrag als Kontextmarker."), new("assistant", "Vorherige Assistentenantwort als Kontextmarker.")];
    internal const string Question = "ich brauche eine neue regel für bestandskunden, die aufgaben erstellt: Es sollen zu bestandskunden neue aufgaben erstellt werden, wenn der letzte Kontakt per EMail oder Telefon länger als 4 Wochen zurückliegt. Titel soll heissen: Bestandskunden kontaktieren: Mit Titel des Kunden.";

    internal static async Task RespondAsync(HttpContext context)
    {
        using var document = await JsonDocument.ParseAsync(context.Request.Body);
        var request = document.RootElement;
        var messages = request.GetProperty("messages").EnumerateArray().ToArray();
        var step = Requests++;
        var roles = string.Join(",", messages.Select(m => m.GetProperty("role").GetString()));
        Console.WriteLine($"Wire iteration {step}: roles={roles}");
        if (!messages.Any(m => m.GetProperty("role").GetString() is "system" or "developer"
                && m.GetProperty("content").ToString().Contains("sales_model_info"))
            || !messages.Any(m => m.GetProperty("role").GetString() == "user" && m.GetProperty("content").ToString().Contains(Question)))
            throw new InvalidOperationException("System instructions or original user message missing on wire.");
        if (!Live && History.Any(turn => !messages.Any(m => m.GetProperty("role").GetString() == turn.Role
                && m.GetProperty("content").ToString().Contains(turn.Text))))
            throw new InvalidOperationException("Previous user/assistant history must survive every iteration.");
        for (var i = 0; !Live && i < step; i++)
        {
            if (i == 2) continue; // This turn deliberately proposes saving without a tool.
            var id = "wire-" + i;
            if (!messages.Any(m => m.GetProperty("role").GetString() == "assistant"
                    && m.TryGetProperty("tool_calls", out var calls) && calls.EnumerateArray().Any(c => c.GetProperty("id").GetString() == id))
                || !messages.Any(m => m.GetProperty("role").GetString() == "tool" && m.GetProperty("tool_call_id").GetString() == id))
                throw new InvalidOperationException("Assistant tool call or correlated result missing on wire.");
        }
        if (Live)
        {
            foreach (var message in messages)
                if (message.TryGetProperty("tool_calls", out var calls))
                    foreach (var call in calls.EnumerateArray())
                        if (call.GetProperty("function").GetProperty("name").GetString() == "sales_prepare_rule")
                            LastPreparedArguments = call.GetProperty("function").GetProperty("arguments").GetString();
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(180) };
            using var outbound = new HttpRequestMessage(HttpMethod.Post, "http://127.0.0.1:11439/v1/chat/completions")
            { Content = new StringContent(request.GetRawText(), System.Text.Encoding.UTF8, "application/json") };
            using var response = await client.SendAsync(outbound, HttpCompletionOption.ResponseHeadersRead, context.RequestAborted);
            response.EnsureSuccessStatusCode();
            context.Response.ContentType = "text/event-stream";
            await using var stream = await response.Content.ReadAsStreamAsync();
            using var reader = new StreamReader(stream);
            while (await reader.ReadLineAsync(context.RequestAborted) is { } line)
            {
                if (line.StartsWith("data: {") && line.Contains("tool_calls")) Console.WriteLine("Live model tool event: " + line);
                await context.Response.WriteAsync(line + "\n", context.RequestAborted);
                await context.Response.Body.FlushAsync(context.RequestAborted);
            }
            return;
        }
        var model = request.GetProperty("model").GetString();
        var condition = "{\"entity\":\"customer\",\"field\":\"lastContact\",\"operator\":\"olderThan\",\"value\":\"28\"}";
        var rule = "{\"input\":{\"displayName\":\"Bestandskunden kontaktieren\",\"description\":\"Nach 28 Tagen erneut kontaktieren.\",\"version\":0,\"configuration\":{\"source\":\"customer\",\"scope\":\"customer\",\"priority\":50,\"deduplicationFields\":[\"lastContact\"],\"groups\":"
            + (step == 3 ? "[" + condition + "]" : "[[" + condition + "]]") + "}}}";
        if (step == 4 && !messages.Last(m => m.GetProperty("role").GetString() == "tool").GetProperty("content").ToString().Contains("invalid_tool_arguments"))
            throw new InvalidOperationException("JSON binding errors must provide actionable feedback.");
        var name = step switch { 0 => "sales_model_info", 1 => "sales_rule_options", 3 or 4 => "sales_preview_rule", _ => "sales_prepare_rule" };
        object delta = step == 2
            ? new { role = "assistant", content = "Möchtest du diesen Vorschlag so speichern?" }
            : step < 6
            ? new { role = "assistant", tool_calls = new[] { new { index = 0, id = "wire-" + step, type = "function",
                function = new { name, arguments = step == 0 ? "{\"topic\":\"filters\"}" : step == 1 ? "{}" : rule } } } }
            : new { role = "assistant", content = "Nachrichtenkontext geprüft." };
        if (!request.TryGetProperty("stream", out var streaming) || !streaming.GetBoolean())
        {
            await context.Response.WriteAsJsonAsync(new { id = "wire-response-" + step, @object = "chat.completion", created = 1, model,
                choices = new[] { new { index = 0, message = delta, finish_reason = step < 6 && step != 2 ? "tool_calls" : "stop" } } });
            return;
        }
        context.Response.ContentType = "text/event-stream";
        foreach (var part in new object[] {
            new { id = "wire-response-" + step, @object = "chat.completion.chunk", created = 1, model, choices = new[] { new { index = 0, delta, finish_reason = (string?)null } } },
            new { id = "wire-response-" + step, @object = "chat.completion.chunk", created = 1, model, choices = new[] { new { index = 0, delta = new { }, finish_reason = step < 6 && step != 2 ? "tool_calls" : "stop" } } }
        }) await context.Response.WriteAsync("data: " + JsonSerializer.Serialize(part) + "\n\n");
        await context.Response.WriteAsync("data: [DONE]\n\n");
    }
}

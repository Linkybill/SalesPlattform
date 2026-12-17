using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using IdentityPlatform.Shared.ApplicationSettings;
using IdentityPlatform.Shared.Authentication;
using IdentityPlatform.Shared.Database;
using IdentityPlatform.Shared.Tenant;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Client;
using SalesPlattform.Backend.Authorization;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Strategy;
using SalesPlattform.Backend.Services;

var now = DateTimeOffset.UtcNow;
var assigned = Work("call-follow-up", "Eigener Lead", 35, now);
var renewal = Work("contract-renewal-critical", "Vertrag · Muster GmbH", 100, now.AddDays(2));
var expired = Work("contract-renewal", "Abgelaufener Vertrag", 100, now.AddDays(-1));
var snoozed = Work("call-follow-up", "Später", 150, now) with { AvailableFrom = now.AddDays(1) };
var items = new[] { renewal, assigned, expired, snoozed };
var personal = new HashSet<Guid> { assigned.Id, snoozed.Id };
Check(SalesStrategyTools.SelectItems(items, personal, now, 10, false).SequenceEqual([assigned, renewal]),
    "open assignments rank first; expired renewals and future snoozes are excluded");
Check(SalesStrategyTools.SelectItems(items, personal, now, 10, true).SequenceEqual([renewal]),
    "renewal ranking uses active renewal candidates");
Check(SalesStrategyTools.SelectItems(items, personal, now, 10, false, search: "muster").SequenceEqual([renewal]),
    "evidence lookup filters by name");
Check(SalesStrategyAgent.IsNextCallQuestion("welchen kunden sollte ich heute als erstes anrufen?")
    && SalesStrategyAgent.IsNextCallQuestion("Wen soll ich als Nächstes anrufen und warum?")
    && !SalesStrategyAgent.IsNextCallQuestion("Wen soll ich zuerst anrufen und kannst du ihm Aufgaben zuweisen?")
    && !SalesStrategyAgent.IsNextCallQuestion("Wen aus Team Nord soll ich zuerst anrufen?"),
    "only simple next-call questions bypass model calls");
Check(SalesStrategyAgent.FormatNextCall(null).Contains("keinen passenden")
    && SalesStrategyAgent.FormatNextCall(new SalesStrategySignal(assigned.Id, assigned.Title, "Anruf",
        "Prioritätsgrund", now, "normal", true, null)).Contains("Prioritätsgrund"),
    "quick answer uses the displayed priority reason and handles an empty list");

var mappingOwners = new[] { new CrmOwnerOption(Guid.NewGuid(), "Müller, Anna", "crm@example.test", true),
    new CrmOwnerOption(Guid.NewGuid(), "Bert Beispiel", "bert@example.test", true),
    new CrmOwnerOption(Guid.NewGuid(), "Inaktiv", "anna@example.test", false) };
var mappingUsers = new[] { new SalesTeamUser(Guid.NewGuid(), "anna@example.test") { FirstName = "Anna", LastName = "Muller" },
    new SalesTeamUser(Guid.NewGuid(), "BERT@example.test") { FirstName = "Anderer", LastName = "Name" },
    new SalesTeamUser(Guid.NewGuid(), "partial@example.test") { FirstName = "Anna", LastName = "Anders" } };
var mappingState = new OwnerMappingResponse(new(null, null, null), mappingOwners, []);
var suggestions = OwnerMappingSuggestions.Build(mappingState, mappingUsers);
Check(suggestions.Length == 2 && suggestions[0].Candidates.Single().Email == "anna@example.test"
    && suggestions[0].Candidates[0].Reason.Contains("Vor- und Nachname") && !suggestions[0].Ambiguous,
    "Mapping suggestions match full normalized names, reversed order and accents, excluding inactive owners and partial names.");
Check(suggestions[1].Candidates.Single().Email == "BERT@example.test", "Exact email also proposes a match when names differ.");
Check(OwnerMappingSuggestions.Build(mappingState, [..mappingUsers,
    new SalesTeamUser(Guid.NewGuid(), "anna2@example.test") { FirstName = "Anna", LastName = "Müller" }])[0].Ambiguous,
    "Duplicate full names are marked ambiguous rather than automatically assigned.");
var duplicateOwner = new CrmOwnerOption(Guid.NewGuid(), "Anna Müller", null, true);
Check(OwnerMappingSuggestions.Build(mappingState with { CrmOwners = [mappingOwners[0], duplicateOwner] }, mappingUsers).All(s => s.Ambiguous),
    "One platform user matching two CRM owners is also ambiguous.");
var existingMapping = new OwnerMappingDto(null, "ANNA@example.test", mappingOwners[0].Id, "Anna Müller", null, DateTimeOffset.UtcNow, "test");
Check(OwnerMappingSuggestions.Build(mappingState with { Mappings = [existingMapping], CrmOwners = [..mappingOwners, duplicateOwner] }, mappingUsers)
    .All(s => s.CrmOwnerId != mappingOwners[0].Id || s.Candidates.All(c => c.Email != "anna@example.test"))
    && OwnerMappingSuggestions.Build(mappingState with { Mappings = [existingMapping], CrmOwners = [duplicateOwner] }, mappingUsers)
        .Single().Candidates.Any(c => c.Email == "anna@example.test"),
    "Only existing pairs are excluded; a mapped platform user can receive another CRM owner.");
Check(OwnerMappingSuggestions.Build(mappingState, [new SalesTeamUser(Guid.NewGuid(), "partial@example.test") { FirstName = "Anna" }])
    .All(s => s.Candidates.Length == 0), "Missing surnames cannot generate name-only proposals.");
var builder = WebApplication.CreateBuilder();
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Logging.ClearProviders();
builder.Logging.AddConsole().SetMinimumLevel(LogLevel.Critical).AddFilter("Microsoft.AspNetCore.SignalR", LogLevel.Error);
builder.Services.AddHttpContextAccessor();
builder.Services.AddAuthentication("test").AddScheme<AuthenticationSchemeOptions, SyntheticIdentity>("test", _ => { });
builder.Services.AddAuthorization(options => options.AddPolicy("sales-access", policy => policy.RequireRole("sales-user")));
builder.Services.AddSingleton<IApplicationSettingsStore, SyntheticSettings>();
builder.Services.AddSingleton<IApplicationSettingsSecretStore, SyntheticGatewaySecret>();
builder.Services.Configure<ApplicationSettingsOptions>(options =>
{
    options.ApplicationKey = "sales-plattform";
    options.PlatformApiUrl = "http://synthetic-platform";
});
builder.Services.Configure<PlatformTenantDatabaseOptions>(options =>
{
    options.ApplicationKey = "sales-plattform";
    options.PlatformApiUrl = "http://synthetic-platform";
    options.RegistrationSecret = "synthetic";
});
var dbConnection = Environment.GetEnvironmentVariable("SALES_CHAT_TEST_POSTGRES");
builder.Services.AddHttpClient(IdentityPlatformServiceAuthenticationDefaults.ServiceClientName)
    .ConfigurePrimaryHttpMessageHandler(() => new SyntheticPlatform(dbConnection));
builder.Services.AddHttpClient<PlatformTenantDatabaseBindingClient>()
    .ConfigurePrimaryHttpMessageHandler(() => new SyntheticPlatform(dbConnection));
builder.Services.AddScoped<PlatformTenantDbContextFactory<SalesPlattformDbContext>>();
builder.Services.AddScoped<SalesTeamService>();
builder.Services.AddScoped<SalesTeamDirectory>();
builder.Services.AddScoped<SalesTaskPlanningService>();
builder.Services.AddScoped<TaskGoalProfileService>();
builder.Services.AddScoped<TenantAdminAccessService>();
builder.Services.AddScoped<OwnerMappingService>();
builder.Services.AddScoped<CustomerOwnershipService>();
builder.Services.AddSalesStrategy();
builder.Services.AddSingleton<ISalesChatModelFactory, SyntheticModelFactory>();
builder.Configuration["SalesAi:CompatibleEndpoint"] = "https://test-provider.invalid/v1";
builder.Configuration["SalesAi:CompatibleKey"] = "synthetic-operator-secret";
builder.Configuration["SalesAi:OpenAiKey"] = "synthetic-openai-operator-secret";

await using var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapSalesStrategy();
var ownerTests = app.MapGroup("/test/owner-mappings").RequireAuthorization("sales-access");
ownerTests.AddEndpointFilter(async (context, next) => {
    try { return await next(context); }
    catch (UnauthorizedAccessException) { return Microsoft.AspNetCore.Http.Results.Forbid(); }
    catch (ArgumentException ex) { return Microsoft.AspNetCore.Http.Results.BadRequest(new { message = ex.Message }); }
});
ownerTests.MapPut("/", (SaveOwnerMappingRequest request, ClaimsPrincipal user, OwnerMappingService service, CancellationToken ct) => service.SaveAsync(request, user, ct));
ownerTests.MapPost("/reconcile", (CustomerOwnershipService service, CancellationToken ct) => service.RunAsync(false, ct));
ownerTests.MapGet("/mine", (ClaimsPrincipal user, SalesTaskPlanningService service, CancellationToken ct) => service.MineAsync(user, ct));
ownerTests.MapGet("/issues", (ClaimsPrincipal user, CustomerOwnershipService service, CancellationToken ct) => service.IssuesAsync(user, ct));
ownerTests.MapDelete("/", (string email, Guid? ownerId, ClaimsPrincipal user, OwnerMappingService service, CancellationToken ct) => service.DeleteAsync(email, user, ct, ownerId));
ownerTests.MapGet("/worklist", (ClaimsPrincipal user, OwnerMappingService service, PlatformTenantDbContextFactory<SalesPlattformDbContext> factory, CancellationToken ct) =>
    new WorklistService(factory, service, null!).GetAsync(user, false, ct));
ownerTests.MapPost("/snooze/{id:guid}", async (Guid id, ClaimsPrincipal user, OwnerMappingService service, PlatformTenantDbContextFactory<SalesPlattformDbContext> factory, CancellationToken ct) =>
    await new WorklistService(factory, service, null!).SnoozeAsync(id, new(DateTimeOffset.UtcNow.AddHours(1), false), user, ct) is not null);
app.MapPost("/wire/v1/chat/completions", WireContextProbe.RespondAsync);
app.MapPost("/v1/chat/completions", (JsonElement request) => new
{
    id = "synthetic-response",
    @object = "chat.completion",
    created = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
    model = request.GetProperty("model").GetString(),
    choices = new[] { new { index = 0, message = new { role = "assistant", content = "Lokale Ollama-Antwort." }, finish_reason = "stop" } }
});
await app.StartAsync();
var address = new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single());
using var http = new HttpClient { BaseAddress = address };
Check((await http.GetAsync("/api/strategy/status")).StatusCode == HttpStatusCode.Unauthorized, "status requires authentication");
Check((await http.PostAsync("/api/strategy/hub/negotiate?negotiateVersion=1", null)).StatusCode == HttpStatusCode.Unauthorized,
    "SignalR requires authentication");
Check((await http.PostAsync("/api/strategy/mcp", JsonContent.Create(new { }))).StatusCode == HttpStatusCode.Unauthorized, "MCP requires authentication");

http.DefaultRequestHeaders.Add("X-Test-Identity", "sales");
http.DefaultRequestHeaders.Add(IdentityPlatformTenantContext.Header, Guid.NewGuid().ToString());
Check((await http.GetAsync("/api/strategy/status")).StatusCode == HttpStatusCode.Forbidden, "status rejects tenant mismatch");
Check((await http.PostAsync("/api/strategy/hub/negotiate?negotiateVersion=1", null)).StatusCode == HttpStatusCode.Forbidden,
    "SignalR rejects tenant mismatch");
Check((await http.PostAsync("/api/strategy/mcp", JsonContent.Create(new { }))).StatusCode == HttpStatusCode.Forbidden, "MCP rejects tenant mismatch");
http.DefaultRequestHeaders.Remove(IdentityPlatformTenantContext.Header);
var status = await http.GetFromJsonAsync<JsonElement>("/api/strategy/status");
Check(status.GetProperty("available").GetBoolean() && status.GetProperty("model").GetString() == "synthetic-model"
    && !status.GetRawText().Contains("synthetic-operator-secret"), "status exposes model but no provider secret");

var endpoint = new Uri(address, "/api/strategy/mcp");
await using var mcp = await McpClient.CreateAsync(new HttpClientTransport(new()
{
    Endpoint = endpoint,
    AdditionalHeaders = new Dictionary<string, string> { ["X-Test-Identity"] = "sales" }
}));
var tools = await mcp.ListToolsAsync();
Check(tools.Select(tool => tool.Name).Order().SequenceEqual(new[] { "sales_model_info", "sales_apply_change", "sales_call_priorities",
    "sales_daily_plan_options", "sales_explain_priority", "sales_find_people", "sales_find_users", "sales_list_tasks", "sales_list_user_tasks", "sales_prepare_assignment",
    "sales_prepare_daily_plan", "sales_renewal_risks", "sales_rule_options", "sales_list_rules", "sales_get_rule", "sales_preview_rule",
    "sales_prepare_rule", "sales_prepare_rule_activation", "sales_prepare_rule_deactivation", "sales_list_distribution_rules", "sales_prepare_distribution_rule" }.Order()), "MCP lists analysis, task and rule tools");
var prompts = await mcp.ListPromptsAsync();
Check(prompts.Select(prompt => prompt.Name).Order().SequenceEqual(new[] { "sales_assignment", "sales_daily_plan", "sales_task_rules", "sales_tasks" }),
    "MCP exposes discoverable skills");
foreach (var prompt in prompts)
{
    var contract = await mcp.GetPromptAsync(prompt.Name);
    Check(JsonSerializer.Serialize(contract).Contains("sales_model_info") && !JsonSerializer.Serialize(contract).Contains("FACHMODELL DER SALESPLATTFORM"), "MCP workflows route to on-demand knowledge.");
}
foreach (var topic in new[] { "overview", "filters", "task_cases", "distribution", "assignments", "tasks" })
{
    var info = await mcp.CallToolAsync("sales_model_info", new Dictionary<string, object?> { ["topic"] = topic });
    var text = string.Join("\n", info.Content.OfType<ModelContextProtocol.Protocol.TextContentBlock>().Select(c => c.Text));
    using var document = JsonDocument.Parse(text);
    var knowledge = document.RootElement;
    if (topic == "task_cases")
        Check(knowledge.GetProperty("content").GetString()!.Contains("AUFGABENFALL AKTIV EMPFEHLEN")
            && knowledge.GetProperty("content").GetString()!.Contains("Erledigen ohne aktualisierten"),
            "Case guidance proposes recurrence and explains CRM update requirements.");
    Check(info.IsError != true && knowledge.GetProperty("topic").GetString() == topic
        && knowledge.GetProperty("content").GetString()!.Length < 10000
        && knowledge.GetProperty("version").GetString() == "2026-11-29.1", "Knowledge topic is readable and bounded: " + topic);
}
Check((await mcp.CallToolAsync("sales_model_info", new Dictionary<string, object?> { ["topic"] = "arbitrary-sql" })).IsError == true,
    "Unknown knowledge topics fail explicitly.");
var invalidEvidence = await mcp.CallToolAsync("sales_explain_priority", new Dictionary<string, object?>());
Check(invalidEvidence.IsError == true, "MCP dispatches and validates tool arguments");

using var response = await http.PostAsJsonAsync("/api/strategy/ask", new { question = "Wen soll ich anrufen?" });
response.EnsureSuccessStatusCode();
var result = await response.Content.ReadFromJsonAsync<JsonElement>();
Check(result.GetProperty("answer").GetString() == "Synthetische Antwort.", "Microsoft Agent Framework returns model output");
var streamed = await InvokeChatHubAsync(http, "Wen soll ich anrufen?");
Check(streamed.Progress.Any(p => p.GetProperty("kind").GetString() == "status")
    && streamed.Progress.Where(p => p.GetProperty("kind").GetString() == "text").Count() >= 2
    && streamed.Result.GetProperty("answer").GetString() == "Synthetische Antwort."
    && !JsonSerializer.Serialize(streamed.Progress).Contains("synthetisches internes Modellmaterial"),
    "SignalR delivers status and public answer fragments while omitting reasoning content");
using var invalidApproval = await http.PostAsJsonAsync("/api/strategy/changes/apply", new { approval = "synthetic-invalid" });
Check(invalidApproval.StatusCode == HttpStatusCode.BadRequest, "forged proposals cannot be applied");
var settings = (SyntheticSettings)app.Services.GetRequiredService<IApplicationSettingsStore>();
settings.Enabled = false;
Check(!(await http.GetFromJsonAsync<JsonElement>("/api/strategy/status")).GetProperty("enabled").GetBoolean(),
    "disabled tenant has no chat");
using var disabledAsk = await http.PostAsJsonAsync("/api/strategy/ask", new { question = "Wen soll ich anrufen?" });
Check(disabledAsk.StatusCode == HttpStatusCode.Forbidden, "disabled tenant cannot invoke chat");
using var disabledMcp = await http.PostAsJsonAsync("/api/strategy/mcp", new { });
Check(disabledMcp.StatusCode == HttpStatusCode.Forbidden, "disabled tenant cannot access MCP");
Check((await http.PostAsync("/api/strategy/hub/negotiate?negotiateVersion=1", null)).StatusCode == HttpStatusCode.Forbidden,
    "disabled tenant cannot access SignalR");
settings.Enabled = true;
settings.Provider = "openai";
var openAi = await http.GetFromJsonAsync<JsonElement>("/api/strategy/status");
Check(openAi.GetProperty("available").GetBoolean() && openAi.GetProperty("provider").GetString() == "openai"
    && !openAi.GetRawText().Contains("operator-secret"), "OpenAI uses an operator credential");
builder.Configuration["SalesAi:OpenAiKey"] = null;
openAi = await http.GetFromJsonAsync<JsonElement>("/api/strategy/status");
Check(openAi.GetProperty("available").GetBoolean() && !openAi.GetRawText().Contains("vault-credential"),
    "OpenAI can use the platform Vault credential");
settings.Provider = "openai-compatible";
if (dbConnection is not null)
    await CheckOperationsAsync(dbConnection, http, endpoint);
builder.Configuration["SalesAi:CompatibleKey"] = null;
var disabled = await http.GetFromJsonAsync<JsonElement>("/api/strategy/status");
Check(!disabled.GetProperty("available").GetBoolean(), "a tenant setting cannot replace a missing operator key");
builder.Configuration["SalesAi:OllamaEndpoint"] = new Uri(address, "/v1").AbsoluteUri;
settings.Provider = "ollama";
settings.Model = null;
var ollamaStatus = await http.GetFromJsonAsync<JsonElement>("/api/strategy/status");
Check(ollamaStatus.GetProperty("model").GetString() == SalesModelSettings.DefaultOllamaModel,
    "a local Ollama model uses the operator's gateway key");
foreach (var selectable in new[] { "gemma4:26b", "gpt-oss:20b" })
{
    settings.OllamaModel = selectable;
    ollamaStatus = await http.GetFromJsonAsync<JsonElement>("/api/strategy/status");
    Check(ollamaStatus.GetProperty("model").GetString() == selectable, "tenant can switch the Ollama model in the portal");
}
using var localChat = new OpenAiSalesChatModelFactory().Create(new SalesModelSelection(
    "ollama", "gemma4:26b", "ollama-local", new Uri(address, "/v1")));
var localResult = await localChat.GetResponseAsync([new ChatMessage(ChatRole.User, "Hallo")]);
Check(localResult.Text == "Lokale Ollama-Antwort.", "real model adapter uses the local OpenAI-compatible route");
builder.Configuration["SalesAi:OllamaEndpoint"] = "http://public.invalid/v1";
var insecureOllama = await http.GetFromJsonAsync<JsonElement>("/api/strategy/status");
Check(!insecureOllama.GetProperty("available").GetBoolean(), "untrusted cleartext endpoint is rejected");
using var badRequest = await http.PostAsJsonAsync("/api/strategy/ask", new { question = "  " });
Check(badRequest.StatusCode == HttpStatusCode.BadRequest, "blank prompt rejected");
Console.WriteLine("Sales Strategy: MCP transport, authorization, model settings and Agent Framework checks passed.");

static void Check(bool condition, string name)
{
    if (!condition) throw new InvalidOperationException(name);
}

static WorklistItemDto Work(string type, string title, decimal priority, DateTimeOffset dueAt)
    => new(Guid.NewGuid(), type, type, "open", title, null, null, null, dueAt, priority, "normal",
        null, type.StartsWith("contract-", StringComparison.Ordinal) ? "contract" : "lead", Guid.NewGuid(), null,
        null, dueAt, null, null, false);

static async Task<(JsonElement Result, List<JsonElement> Progress)> InvokeChatHubAsync(HttpClient http, string question, SalesChatTurn[]? history = null)
{
    using var timer = new CancellationTokenSource(TimeSpan.FromSeconds(WireContextProbe.Live ? 240 : 20));
    var ct = timer.Token;
    const string hub = "/api/strategy/hub";
    using var negotiate = await http.PostAsync(hub + "/negotiate?negotiateVersion=1", null, ct);
    negotiate.EnsureSuccessStatusCode();
    var connection = await negotiate.Content.ReadFromJsonAsync<JsonElement>(ct);
    var transport = hub + "?id=" + Uri.EscapeDataString(connection.GetProperty("connectionToken").GetString()!);
    using var connect = await http.GetAsync(transport, ct);
    connect.EnsureSuccessStatusCode();
    async Task SendAsync(object message)
    {
        using var posted = await http.PostAsync(transport,
            new StringContent(JsonSerializer.Serialize(message) + "\u001e", Encoding.UTF8, "text/plain"), ct);
        posted.EnsureSuccessStatusCode();
    }
    try
    {
        await SendAsync(new { protocol = "json", version = 1 });
        _ = await http.GetStringAsync(transport, ct);
        await SendAsync(new { type = 1, invocationId = "1", target = "Ask", arguments = new[] { new { question, history } } });
        var updates = new List<JsonElement>();
        while (true)
        {
            var batch = await http.GetStringAsync(transport, ct);
            foreach (var frame in batch.Split('\u001e', StringSplitOptions.RemoveEmptyEntries))
            {
                using var json = JsonDocument.Parse(frame);
                var message = json.RootElement;
                if (message.GetProperty("type").GetInt32() == 1 && message.GetProperty("target").GetString() == "Progress")
                    updates.Add(message.GetProperty("arguments")[0].Clone());
                if (message.GetProperty("type").GetInt32() == 3)
                    return message.TryGetProperty("result", out var result) ? (result.Clone(), updates)
                        : throw new InvalidOperationException(message.GetProperty("error").GetString());
            }
        }
    }
    finally
    {
        using var disconnected = await http.DeleteAsync(transport);
    }
}

static async Task CheckOperationsAsync(string connectionString, HttpClient http, Uri endpoint)
{
    var tenant = SyntheticPlatform.TenantId;
    var task = Guid.NewGuid();
    var availableTask = Guid.NewGuid();
    var lead = Guid.NewGuid();
    var team = Guid.NewGuid();
    var otherTenant = Guid.NewGuid();
    var foreignTask = Guid.NewGuid();
    await using var db = new SalesPlattformDbContext(new DbContextOptionsBuilder<SalesPlattformDbContext>().UseNpgsql(connectionString).Options);
    await db.Database.MigrateAsync();
    ((IPlatformTenantDbContext)db).SetPlatformTenant(tenant, true);
    db.SalesTeams.Add(new SalesTeam { Id = team, TenantId = tenant, Key = "quality", Name = "Team Qualitätsprüfung" });
    db.SalesTeamUserMembers.Add(new SalesTeamUserMember { TenantId = tenant, TeamId = team, MembershipId = SyntheticPlatform.First,
        Email = "first@example.test" });
    db.SalesWorkItems.Add(new SalesWorkItem { Id = task, TenantId = tenant, WorkItemChainId = task, Status = "open",
        WorkItemType = "call-follow-up", Title = "Musterfirma anrufen" });
    db.SalesTaskAssignments.Add(new SalesTaskAssignment { TenantId = tenant, WorkItemId = task, MembershipId = SyntheticPlatform.First,
        Title = "Musterfirma anrufen", TaskType = "follow-up", AssignedOn = SalesTaskPlanningService.LocalDay(DateTimeOffset.UtcNow),
        TargetId = Guid.NewGuid(), TargetType = "customer" });
    db.SalesLeads.Add(new SalesLead { Id = lead, TenantId = tenant, Name = "Neuer Kontakt", Phone = "123", Status = "new" });
    db.SalesWorkItems.Add(new SalesWorkItem { Id = availableTask, TenantId = tenant, WorkItemChainId = availableTask,
        Status = "open", WorkItemType = "custom-task:DEFAULT-COLD-CALL", SourceRuleCode = "DEFAULT-COLD-CALL", Title = "Neuen Kontakt anrufen", Relations =
            [new SalesWorkItemRelation { TenantId = tenant, TargetType = "lead", TargetId = lead, RelationRole = "primary" }] });
    await db.SaveChangesAsync();
    db.ChangeTracker.Clear();
    ((IPlatformTenantDbContext)db).SetPlatformTenant(otherTenant, true);
    db.SalesWorkItems.Add(new SalesWorkItem { Id = foreignTask, TenantId = otherTenant, WorkItemChainId = foreignTask, Status = "open",
        WorkItemType = "call-follow-up", Title = "Fremdmandant" });
    db.SalesTaskAssignments.Add(new SalesTaskAssignment { TenantId = otherTenant, WorkItemId = foreignTask, MembershipId = SyntheticPlatform.First,
        Title = "Fremdmandant", TaskType = "follow-up", AssignedOn = SalesTaskPlanningService.LocalDay(DateTimeOffset.UtcNow),
        TargetId = Guid.NewGuid(), TargetType = "customer" });
    await db.SaveChangesAsync();
    db.ChangeTracker.Clear();
    ((IPlatformTenantDbContext)db).SetPlatformTenant(tenant, true);

    async Task<McpClient> Connect(string identity) => await McpClient.CreateAsync(new HttpClientTransport(new()
    {
        Endpoint = endpoint, AdditionalHeaders = new Dictionary<string, string>
        { ["X-Test-Identity"] = identity, ["Authorization"] = identity == "sales-admin" ? "Bearer synthetic" : "Bearer member" }
    }));
    await using var member = await Connect("sales");
    await using var admin = await Connect("sales-admin");
    Check((await admin.CallToolAsync("sales_rule_options", new Dictionary<string, object?>())).IsError != true
        && !await db.SalesRuleDefinitions.AnyAsync(), "Rule catalog tool never seeds defaults into an empty tenant.");
    await TaskRuleDefaults.EnsureAsync(db, default);
    var mine = await member.CallToolAsync("sales_list_tasks", new Dictionary<string, object?>());
    Check(mine.IsError != true && JsonSerializer.Serialize(mine).Contains("Musterfirma")
        && !JsonSerializer.Serialize(mine).Contains("Fremdmandant"), "MCP shows only own tenant memberships and tasks");
    var denied = await member.CallToolAsync("sales_list_tasks", new Dictionary<string, object?> { ["teamId"] = team });
    Check(denied.IsError == true, "ordinary members cannot read other users through team filters");
    var teamTasks = await admin.CallToolAsync("sales_list_tasks", new Dictionary<string, object?> { ["teamId"] = team });
    Check(teamTasks.IsError != true && JsonSerializer.Serialize(teamTasks).Contains("first@example.test"), "admins can read team assignments");
    var byName = await admin.CallToolAsync("sales_list_user_tasks", new Dictionary<string, object?>
        { ["firstName"] = "Sina", ["lastName"] = "Muster" });
    Check(byName.IsError != true && byName.StructuredContent is { } named
        && named.GetProperty("users")[0].GetProperty("id").GetGuid() == SyntheticPlatform.First
        && named.GetProperty("tasks")[0].GetProperty("workItemId").GetGuid() == task,
        "tasks can be retrieved directly by real first and last name, independently of email");
    var ambiguous = await admin.CallToolAsync("sales_list_user_tasks", new Dictionary<string, object?> { ["lastName"] = "Muster" });
    Check(ambiguous.StructuredContent is { } choices && choices.GetProperty("users").GetArrayLength() == 2
        && choices.GetProperty("tasks").GetArrayLength() == 0, "shared last name returns choices before reading tasks");
    var privateLookup = await member.CallToolAsync("sales_find_users", new Dictionary<string, object?> { ["firstName"] = "Sina" });
    Check(privateLookup.IsError == true, "ordinary members cannot search the Sales user directory");
    var draft = await admin.CallToolAsync("sales_prepare_assignment", new Dictionary<string, object?>
        { ["workItemIds"] = new[] { task }, ["recipientId"] = SyntheticPlatform.Second });
    Check(draft.IsError != true && draft.StructuredContent.HasValue, "MCP previews assignment");
    var approval = draft.StructuredContent!.Value.GetProperty("approval").GetString();
    Check(await db.SalesTaskAssignments.AsNoTracking().Select(a => a.MembershipId).SingleAsync() == SyntheticPlatform.First,
        "preview does not change the assignee");
    var stolen = await member.CallToolAsync("sales_apply_change", new Dictionary<string, object?> { ["approval"] = approval });
    Check(stolen.IsError == true, "a different user cannot apply the draft");
    var saved = await admin.CallToolAsync("sales_apply_change", new Dictionary<string, object?> { ["approval"] = approval });
    Check(saved.IsError != true && await db.SalesTaskAssignments.AsNoTracking().Select(a => a.MembershipId).SingleAsync() == SyntheticPlatform.Second,
        "confirmation reassigns the task");
    var replay = await admin.CallToolAsync("sales_apply_change", new Dictionary<string, object?> { ["approval"] = approval });
    Check(replay.IsError == true, "stale approval cannot overwrite changed assignment");
    var available = await admin.CallToolAsync("sales_list_tasks", new Dictionary<string, object?>
        { ["onlyUnassigned"] = true });
    Check(available.IsError != true && JsonSerializer.Serialize(available).Contains("Neuen Kontakt")
        && !JsonSerializer.Serialize(available).Contains("Musterfirma"), "unassigned filter excludes existing assignments");
    var newDraft = await admin.CallToolAsync("sales_prepare_assignment", new Dictionary<string, object?>
        { ["workItemIds"] = new[] { availableTask }, ["recipientId"] = SyntheticPlatform.Second });
    var newApproval = newDraft.StructuredContent?.GetProperty("approval").GetString();
    var newSaved = await admin.CallToolAsync("sales_apply_change", new Dictionary<string, object?> { ["approval"] = newApproval });
    Check(newSaved.IsError != true && await db.SalesTaskAssignments.AnyAsync(a => a.WorkItemId == availableTask &&
        a.TaskType == "DEFAULT-COLD-CALL" && a.RuleCode == "DEFAULT-COLD-CALL" && a.RuleScope == "acquisition" && a.MembershipId == SyntheticPlatform.Second), "manual first assignment keeps the matching rule and its fixed scope");

    http.DefaultRequestHeaders.Remove("X-Test-Identity");
    http.DefaultRequestHeaders.Add("X-Test-Identity", "sales-admin");
    http.DefaultRequestHeaders.Add("Authorization", "Bearer synthetic");
    db.SalesTaskRoles.Add(new SalesTaskRole { Id = SyntheticPlatform.TaskRole, TenantId = tenant,
        Name = "Vertrieb", NormalizedName = "VERTRIEB" });
    await db.SaveChangesAsync();
    var liveDraft = await InvokeChatHubAsync(http, "Tagesprofil im Chat");
    var draftPlan = liveDraft.Result.GetProperty("changes").EnumerateArray().Single();
    Check(liveDraft.Progress.Any(p => p.GetProperty("kind").GetString() == "step"
        && p.GetProperty("text").GetString() == "Tagesprofil vorbereiten"),
        "SignalR shows the actual tool invoked for the chat");
    Check(!await db.SalesTaskGoalPlans.AnyAsync(), "a model tool call only drafts a plan");
    using var confirmation = await http.PostAsJsonAsync("/api/strategy/changes/apply",
        new { approval = draftPlan.GetProperty("approval").GetString() });
    confirmation.EnsureSuccessStatusCode();
    var plan = await db.SalesTaskGoalPlans.AsNoTracking().Include(p => p.Roles).SingleAsync();
    Check(plan.StartsOn == plan.EndsOn && plan.Roles.Select(role => role.RoleId).SequenceEqual([SyntheticPlatform.TaskRole]),
        "a confirmed chat draft saves today's plan for the selected task role");
    await CheckRuleOperationsAsync(db, http, admin, member);
    await CheckMultipleOwnersAsync(db, http);
}

static async Task CheckMultipleOwnersAsync(SalesPlattformDbContext db, HttpClient http)
{
    var owners = Enumerable.Range(1, 3).Select(n => new SalesOwner { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, DisplayName = $"Vertretung {n}", Email = $"owner{n}@example.test" }).ToArray();
    db.AddRange(owners);
    foreach (var owner in owners)
    {
        var workId = Guid.NewGuid();
        db.SalesWorkItems.Add(new SalesWorkItem { Id = workId, TenantId = db.CurrentTenantId, WorkItemChainId = workId,
            Title = owner.DisplayName, WorkItemType = "call-follow-up", Status = "open", OwnerId = owner.Id });
    }
    await db.SaveChangesAsync();
    var request = new SaveOwnerMappingRequest("first@example.test", null, "sales", owners.Take(2).Select(o => o.Id).ToArray());
    var saved = await http.PutAsJsonAsync("/test/owner-mappings/", request); saved.EnsureSuccessStatusCode();
    Check((await saved.Content.ReadFromJsonAsync<OwnerMappingResponse>())!.Mappings.Count == 2, "Multiple owners are saved in one confirmed operation.");
    saved = await http.PutAsJsonAsync("/test/owner-mappings/", request); saved.EnsureSuccessStatusCode();
    Check((await saved.Content.ReadFromJsonAsync<OwnerMappingResponse>())!.Mappings.Count == 2, "Repeated saves do not duplicate owner pairs.");
    var customer = new SalesCustomer { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, Name = "Zu betreuender Kunde", OwnerId = owners[0].Id };
    var pipeline = new SalesPipeline { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, Key = "care-test", Name = "Test" };
    var stage = new SalesPipelineStage { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, PipelineId = pipeline.Id, Key = "won", Name = "Gewonnen", StageType = "won" };
    var careWork = new SalesWorkItem { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, Title = "Eigene Kundenbetreuung",
        WorkItemChainId = Guid.NewGuid(), Status = "open", WorkItemType = "call-follow-up", OwnerId = owners[0].Id };
    db.AddRange(customer, pipeline, stage, careWork);
    db.Add(new SalesDeal { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, Name = "Abschluss", Status = "won", CustomerId = customer.Id,
        PipelineId = pipeline.Id, PipelineStageId = stage.Id });
    db.Add(new SalesTaskAssignment { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, WorkItemId = careWork.Id,
        MembershipId = SyntheticPlatform.First, Title = careWork.Title, TaskType = "follow-up", TargetType = "customer", TargetId = customer.Id,
        AssignedOn = SalesTaskPlanningService.LocalDay(DateTimeOffset.UtcNow) });
    await db.SaveChangesAsync();
    saved = await http.PutAsJsonAsync("/test/owner-mappings/", new SaveOwnerMappingRequest("second@example.test", owners[0].Id, Role: "primary"));
    Check(saved.StatusCode == HttpStatusCode.BadRequest, "An occupied CRM user cannot be mapped to another platform user.");
    Check((await http.PutAsJsonAsync("/test/owner-mappings/", new SaveOwnerMappingRequest("second@example.test", owners[0].Id, Role: "representative"))).StatusCode == HttpStatusCode.BadRequest,
        "Representation does not bypass exclusive CRM ownership.");
    saved = await http.PutAsJsonAsync("/test/owner-mappings/", new SaveOwnerMappingRequest("second@example.test", owners[0].Id, Role: "primary",
        PreviousPlatformUserEmail: "first@example.test", PreviousCrmOwnerId: owners[0].Id));
    saved.EnsureSuccessStatusCode();
    var roles = (await saved.Content.ReadFromJsonAsync<OwnerMappingResponse>())!.Mappings.Where(m => m.CrmOwnerId == owners[0].Id).ToArray();
    Check(roles.Length == 1 && roles[0].MembershipId == SyntheticPlatform.Second && roles[0].Role == "primary",
        "Editing transfers exclusive ownership without retaining a second mapping.");
    (await http.PostAsync("/test/owner-mappings/reconcile", null)).EnsureSuccessStatusCode();
    Check((await db.SalesTaskAssignments.AsNoTracking().SingleAsync(a => a.WorkItemId == careWork.Id)).MembershipId == SyntheticPlatform.Second,
        "Durable mapping request is consumed by the full job service and persists the new assignee.");
    var beforeTick = (await db.SalesOwnershipReconciliations.AsNoTracking().SingleAsync()).CheckedAt;
    (await http.PostAsync("/test/owner-mappings/reconcile", null)).EnsureSuccessStatusCode();
    Check((await db.SalesOwnershipReconciliations.AsNoTracking().SingleAsync()).CheckedAt == beforeTick, "Idle minute tick skips a completed recent scan.");
    await db.SalesOwnershipReconciliations.ExecuteUpdateAsync(s => s.SetProperty(x => x.CheckedAt, DateTimeOffset.UtcNow.AddHours(-2)));
    (await http.PostAsync("/test/owner-mappings/reconcile", null)).EnsureSuccessStatusCode();
    Check((await db.SalesOwnershipReconciliations.AsNoTracking().SingleAsync()).CheckedAt > beforeTick,
        "Hourly safety scan runs even without a new event.");
    var mine = await http.GetFromJsonAsync<AssignedSalesTask[]>("/test/owner-mappings/mine");
    Check(!mine!.Any(a => a.Title == careWork.Title), "The former mapped user no longer sees the transferred task.");
    (await http.DeleteAsync($"/test/owner-mappings/?email=second%40example.test&ownerId={owners[0].Id}")).EnsureSuccessStatusCode();
    (await http.PostAsync("/test/owner-mappings/reconcile", null)).EnsureSuccessStatusCode();
    Check((await http.GetStringAsync("/test/owner-mappings/issues")).Contains(careWork.Title), "Removing the primary surfaces the task in admin clarification.");
    mine = await http.GetFromJsonAsync<AssignedSalesTask[]>("/test/owner-mappings/mine");
    Check(!mine!.Any(a => a.Title == careWork.Title), "Unresolved tasks do not masquerade as personal assignments.");
    saved = await http.PutAsJsonAsync("/test/owner-mappings/", request with { Role = "primary" }); saved.EnsureSuccessStatusCode();
    (await http.PostAsync("/test/owner-mappings/reconcile", null)).EnsureSuccessStatusCode();
    http.DefaultRequestHeaders.Remove("X-Test-Identity"); http.DefaultRequestHeaders.Add("X-Test-Identity", "sales");
    http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "member");
    var worklist = await http.GetStringAsync("/test/owner-mappings/worklist");
    Check(worklist.Contains("Vertretung 1") && worklist.Contains("Vertretung 2") && !worklist.Contains("Vertretung 3"), "Personal worklist includes all mapped owners and excludes unrelated owners.");
    Check((await http.PutAsJsonAsync("/test/owner-mappings/", request)).StatusCode == HttpStatusCode.Forbidden, "Regular users cannot add representation mappings.");
    Check((await http.GetAsync("/test/owner-mappings/issues")).StatusCode == HttpStatusCode.Forbidden, "Clarification list is restricted to tenant admins.");
    http.DefaultRequestHeaders.Remove("X-Test-Identity"); http.DefaultRequestHeaders.Add("X-Test-Identity", "sales-admin");
    http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "synthetic");
    saved = await http.PutAsJsonAsync("/test/owner-mappings/", request with { CrmOwnerIds = [owners[2].Id] }); saved.EnsureSuccessStatusCode();
    Check((await saved.Content.ReadFromJsonAsync<OwnerMappingResponse>())!.Mappings.Count == 3, "Adding an owner preserves existing mappings.");
    Check((await http.PutAsJsonAsync("/test/owner-mappings/", request with { CrmOwnerIds = [owners[0].Id, Guid.NewGuid()] })).StatusCode == HttpStatusCode.BadRequest, "A batch containing an invalid owner is rejected.");
    Check((await http.DeleteAsync("/test/owner-mappings/?email=first%40example.test")).StatusCode == HttpStatusCode.BadRequest, "Legacy deletion cannot accidentally remove multiple mappings.");
    var removed = await http.DeleteAsync($"/test/owner-mappings/?email=first%40example.test&ownerId={owners[1].Id}"); removed.EnsureSuccessStatusCode();
    Check((await removed.Content.ReadFromJsonAsync<OwnerMappingResponse>())!.Mappings.Select(m => m.CrmOwnerId).ToHashSet().SetEquals([owners[0].Id, owners[2].Id]), "Pair deletion preserves all other CRM owner mappings.");
    owners[0].IsActive = false; await db.SaveChangesAsync();
    http.DefaultRequestHeaders.Remove("X-Test-Identity"); http.DefaultRequestHeaders.Add("X-Test-Identity", "sales");
    http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "member");
    worklist = await http.GetStringAsync("/test/owner-mappings/worklist");
    Check(!worklist.Contains("Vertretung 1") && !worklist.Contains("Vertretung 2") && worklist.Contains("Vertretung 3"), "Removed and inactive owner mappings no longer grant worklist visibility.");
    foreach (var owner in owners)
    {
        var workId = await db.SalesWorkItems.Where(w => w.OwnerId == owner.Id && w.Title == owner.DisplayName).Select(w => w.Id).SingleAsync();
        var access = await http.PostAsync($"/test/owner-mappings/snooze/{workId}", null); access.EnsureSuccessStatusCode();
        Check(await access.Content.ReadFromJsonAsync<bool>() == (owner.Id == owners[2].Id), "Single-item actions enforce the full current mapping set, including revocation.");
    }
    http.DefaultRequestHeaders.Remove("X-Test-Identity"); http.DefaultRequestHeaders.Add("X-Test-Identity", "sales-admin");
    http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "synthetic");
    var edit = new SaveOwnerMappingRequest("second@example.test", owners[1].Id, Role: "representative",
        PreviousPlatformUserEmail: "first@example.test", PreviousCrmOwnerId: owners[2].Id);
    Check((await http.PutAsJsonAsync("/test/owner-mappings/", edit with { CrmOwnerId = Guid.NewGuid() })).StatusCode == HttpStatusCode.BadRequest,
        "Invalid edit is rejected without deleting the original mapping.");
    var edited = await http.PutAsJsonAsync("/test/owner-mappings/", edit); edited.EnsureSuccessStatusCode();
    var editedMappings = (await edited.Content.ReadFromJsonAsync<OwnerMappingResponse>())!.Mappings;
    Check(editedMappings.Count == 2 && editedMappings.Any(m => m.PlatformUserEmail == "second@example.test" && m.CrmOwnerId == owners[1].Id
        && m.MembershipId == SyntheticPlatform.Second && m.Role == "primary")
        && !editedMappings.Any(m => m.PlatformUserEmail == "first@example.test" && m.CrmOwnerId == owners[2].Id),
        "Edit atomically replaces the selected pair and preserves unrelated mappings.");
    Check((await http.PutAsJsonAsync("/test/owner-mappings/", edit)).StatusCode == HttpStatusCode.BadRequest,
        "Editing a removed original pair fails rather than silently adding another mapping.");
    var raceOwner = new SalesOwner { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, DisplayName = "Concurrent mapping" };
    db.Add(raceOwner); await db.SaveChangesAsync();
    var races = await Task.WhenAll(
        http.PutAsJsonAsync("/test/owner-mappings/", new SaveOwnerMappingRequest("first@example.test", raceOwner.Id)),
        http.PutAsJsonAsync("/test/owner-mappings/", new SaveOwnerMappingRequest("second@example.test", raceOwner.Id)));
    Check(races.Count(r => r.IsSuccessStatusCode) == 1 && races.Count(r => r.StatusCode == HttpStatusCode.BadRequest) == 1,
        "Concurrent saves cannot create two mappings for the same CRM user.");
    var raceMappings = (await races.Single(r => r.IsSuccessStatusCode).Content.ReadFromJsonAsync<OwnerMappingResponse>())!.Mappings;
    Check(raceMappings.Count(m => m.CrmOwnerId == raceOwner.Id) == 1, "Exactly one mapping survives concurrent creation.");
    Console.WriteLine("Owner mappings: multi-save, editing, failed-edit preservation, pair deletion, admin access and multi-owner worklist passed against PostgreSQL.");
}

static async Task CheckRuleOperationsAsync(SalesPlattformDbContext db, HttpClient http, McpClient admin, McpClient member)
{
    var profileCount = await db.TaskGoalProfiles.CountAsync();
    var distribution = await admin.CallToolAsync("sales_prepare_distribution_rule", new Dictionary<string, object?> {
        ["name"] = "Akquise-Mix", ["filters"] = new[] { new DailyTaskGoal("DEFAULT-COLD-CALL", 12), new DailyTaskGoal("DEFAULT-REACTIVATION", 3) }
    });
    Check(distribution.IsError != true && await db.TaskGoalProfiles.CountAsync() == profileCount, "Preparing a named filter/quantity mapping does not write it.");
    var distributionApproval = distribution.StructuredContent!.Value.GetProperty("approval").GetString();
    Check((await member.CallToolAsync("sales_apply_change", new Dictionary<string, object?> { ["approval"] = distributionApproval })).IsError == true,
        "Distribution approval is bound to the initiating administrator.");
    Check((await admin.CallToolAsync("sales_apply_change", new Dictionary<string, object?> { ["approval"] = distributionApproval })).IsError != true,
        "Confirmed distribution proposal saves a reusable rule.");
    Check((await admin.CallToolAsync("sales_apply_change", new Dictionary<string, object?> { ["approval"] = distributionApproval })).IsError == true,
        "Replaying distribution creation cannot duplicate the rule.");
    var profile = await db.TaskGoalProfiles.AsNoTracking().Include(p => p.Items).SingleAsync(p => p.Name == "Akquise-Mix");
    Check(profile.Items.Count == 2 && profile.Items.Single(i => i.TaskType == "DEFAULT-COLD-CALL").DailyTarget == 12,
        "Distribution rule stores stable filter codes and independent numeric quantities.");
    Check((await admin.CallToolAsync("sales_list_distribution_rules", new Dictionary<string, object?>())).IsError != true,
        "Agent can load distribution IDs and revisions for editing.");
    var before = await db.SalesRuleDefinitions.CountAsync();
    WireContextProbe.Endpoint = new Uri(http.BaseAddress!, "/wire/v1");
    try
    {
        WireContextProbe.Enabled = true;
        var wire = await InvokeChatHubAsync(http, WireContextProbe.Question, WireContextProbe.History);
        Check(wire.Result.GetProperty("answer").GetString()!.Contains("Nachrichtenkontext geprüft")
            && WireContextProbe.Requests == 7
            && wire.Result.GetProperty("changes").GetArrayLength() == 1
            && !wire.Result.GetProperty("answer").GetString()!.Contains("Möchtest du diesen Vorschlag"), "Real OpenAI serialization preserves full context through streamed tool iterations.");
    }
    finally { WireContextProbe.Enabled = false; }
    try
    {
        WireContextProbe.Enabled = true;
        WireContextProbe.Requests = 0;
        using var reply = await http.PostAsJsonAsync("/api/strategy/ask", new { question = WireContextProbe.Question, history = WireContextProbe.History });
        reply.EnsureSuccessStatusCode();
        var answer = await reply.Content.ReadFromJsonAsync<JsonElement>();
        Check(WireContextProbe.Requests == 7 && answer.GetProperty("changes").GetArrayLength() == 1,
            "Non-streamed provider calls also preserve messages and repair an unbacked save prompt.");
    }
    finally { WireContextProbe.Enabled = false; }
    if (Environment.GetEnvironmentVariable("SALES_CHAT_LIVE_PROBE") == "1")
    {
        WireContextProbe.Enabled = true;
        WireContextProbe.Live = true;
        WireContextProbe.Requests = 0;
        try
        {
            var live = await InvokeChatHubAsync(http, WireContextProbe.Question);
            Console.WriteLine("Live model answer: " + live.Result.GetProperty("answer").GetString());
            Console.WriteLine("Live model prepared changes: " + live.Result.GetProperty("changes").GetArrayLength());
            Check(live.Result.GetProperty("changes").GetArrayLength() == 1, "Live model carries the original request through to a confirmation card.");
            using var proposal = JsonDocument.Parse(WireContextProbe.LastPreparedArguments ?? "{}");
            var proposed = proposal.RootElement.GetProperty("input");
            var config = proposed.GetProperty("configuration");
            Check(proposed.GetProperty("displayName").GetString() == "Bestandskunden kontaktieren"
                && config.GetProperty("source").GetString() == "customer" && config.GetProperty("scope").GetString() == "customer"
                && config.GetProperty("groups")[0][0].GetProperty("field").GetString() == "lastContact"
                && config.GetProperty("groups")[0][0].GetProperty("operator").GetString() == "olderThan"
                && config.GetProperty("groups")[0][0].GetProperty("value").GetString() == "28"
                && config.GetProperty("deduplicationFields").EnumerateArray().Any(f => f.GetString() == "lastContact"),
                "Live model preserves the requested customer scope, contact age, title and proposed recurrence.");
        }
        finally { WireContextProbe.Enabled = false; WireContextProbe.Live = false; }
    }

    var optionResult = await admin.CallToolAsync("sales_rule_options", new Dictionary<string, object?>());
    var optionText = string.Join("\n", optionResult.Content.OfType<ModelContextProtocol.Protocol.TextContentBlock>().Select(c => c.Text));
    using var optionDocument = JsonDocument.Parse(optionText);
    Check(optionDocument.RootElement.GetProperty("guidance").GetProperty("filters").GetProperty("topic").GetString() == "filters"
        && optionDocument.RootElement.GetProperty("guidance").GetProperty("taskCases").GetString()!.Contains("lastContact"),
        "One catalog call supplies filter instructions and recurrence guidance without extra model rounds.");
    Check(optionResult.IsError != true && JsonSerializer.Serialize(optionResult).Contains("pipeline"), "Rule fields and pipeline catalog are discoverable through MCP.");
    Check(JsonSerializer.Serialize(optionResult).Contains("sourceDetails") && JsonSerializer.Serialize(optionResult).Contains("unsupported"),
        "Rule options expose source meanings and unsupported features, not just field names.");
    foreach (var mistake in new[] { "scope", "source", "field", "unknown-tool" })
    {
        var repaired = await InvokeChatHubAsync(http, "Regelkorrektur " + mistake);
        Check(repaired.Result.GetProperty("changes").GetArrayLength() == 1
            && repaired.Result.GetProperty("answer").GetString() == "Der geprüfte Regelentwurf ist zur Bestätigung bereit.",
            "The agent can consume the catalog, receive a specific validation failure and prepare a corrected rule: " + mistake);
        Check(await db.SalesRuleDefinitions.CountAsync() == before, "Correcting a tool call never silently saves or activates the rule.");
    }
    Check((await member.CallToolAsync("sales_rule_options", new Dictionary<string, object?>())).IsError == true, "Rule tools enforce tenant administration.");
    Check((await member.CallToolAsync("sales_model_info", new Dictionary<string, object?> { ["topic"] = "filters" })).IsError != true,
        "Members can read generic model knowledge without gaining rule administration.");
    Check(await db.SalesRuleDefinitions.CountAsync() == before, "Reading tool catalogs performs no default seeding or other write.");
    var input = new TaskRuleInput("KI-Regel", 0, new TaskRuleConfiguration("lead", "cold-call", "Kontakt anrufen", 50,
        [[new("phone", "present", ""), new("lastContact", "missing", "")]]) { DeduplicationFields = ["lastContact"] }, "Kontakte ohne dokumentierten Erstkontakt.");
    var args = new Dictionary<string, object?> { ["input"] = JsonSerializer.SerializeToElement(input) };
    var preview = await admin.CallToolAsync("sales_preview_rule", args);
    Check(preview.IsError != true && !JsonSerializer.Serialize(preview).Contains("previewToken"), "Unsaved rule preview succeeds without exposing activation proof.");
    var draft = await admin.CallToolAsync("sales_prepare_rule", args);
    Check(draft.IsError != true && draft.StructuredContent.HasValue, "MCP prepares a concrete rule proposal.");
    var approval = draft.StructuredContent!.Value.GetProperty("approval").GetString();
    Check(await db.SalesRuleDefinitions.CountAsync() == before, "Preview and preparation do not save a rule.");
    Check((await member.CallToolAsync("sales_apply_change", new Dictionary<string, object?> { ["approval"] = approval })).IsError == true,
        "Another user cannot confirm a rule proposal.");
    var save = await admin.CallToolAsync("sales_apply_change", new Dictionary<string, object?> { ["approval"] = approval });
    Check(save.IsError != true, "Confirmed rule proposal is saved.");
    var rule = await db.SalesRuleDefinitions.AsNoTracking().SingleAsync(r => r.Name == input.Name);
    Check(TaskRuleEngine.Read(rule).DeduplicationFields.SequenceEqual(["lastContact"]), "AI confirmation persists the configured task case fields.");
    Check(!rule.IsEnabled && rule.Description == input.Description, "Confirmed save keeps the rule inactive and preserves description.");
    Check((await admin.CallToolAsync("sales_apply_change", new Dictionary<string, object?> { ["approval"] = approval })).IsError == true
        && await db.SalesRuleDefinitions.CountAsync() == before + 1, "Replay cannot create a duplicate rule.");
    var activate = await admin.CallToolAsync("sales_prepare_rule_activation", new Dictionary<string, object?> { ["ruleId"] = rule.Id });
    Check(activate.IsError != true && !await db.SalesRuleDefinitions.AnyAsync(r => r.Id == rule.Id && r.IsEnabled), "Activation preparation is read only.");
    var activationApproval = activate.StructuredContent!.Value.GetProperty("approval").GetString();
    var edit = await admin.CallToolAsync("sales_prepare_rule", new Dictionary<string, object?> { ["ruleId"] = rule.Id,
        ["input"] = JsonSerializer.SerializeToElement(input with { Version = rule.Version, Description = "Bearbeitet im Chat" }) });
    var editApproval = edit.StructuredContent!.Value.GetProperty("approval").GetString();
    Check((await admin.CallToolAsync("sales_apply_change", new Dictionary<string, object?> { ["approval"] = editApproval })).IsError != true,
        "Existing rules can be edited through a confirmed proposal.");
    Check((await admin.CallToolAsync("sales_apply_change", new Dictionary<string, object?> { ["approval"] = activationApproval })).IsError == true,
        "Editing invalidates an already prepared activation proposal.");
    activate = await admin.CallToolAsync("sales_prepare_rule_activation", new Dictionary<string, object?> { ["ruleId"] = rule.Id });
    activationApproval = activate.StructuredContent!.Value.GetProperty("approval").GetString();
    using var activated = await http.PostAsJsonAsync("/api/strategy/changes/apply", new { approval = activationApproval });
    activated.EnsureSuccessStatusCode();
    Check(await db.SalesRuleDefinitions.AnyAsync(r => r.Id == rule.Id && r.IsEnabled), "Separate confirmation activates the exact previewed rule.");
    var staleEdit = await admin.CallToolAsync("sales_prepare_rule", new Dictionary<string, object?> { ["ruleId"] = rule.Id, ["input"] = JsonSerializer.SerializeToElement(input with { Version = rule.Version }) });
    Check(staleEdit.IsError == true, "Stale rule versions cannot prepare an edit.");
    var deactivate = await admin.CallToolAsync("sales_prepare_rule_deactivation", new Dictionary<string, object?> { ["ruleId"] = rule.Id });
    var deactivationApproval = deactivate.StructuredContent!.Value.GetProperty("approval").GetString();
    Check((await admin.CallToolAsync("sales_apply_change", new Dictionary<string, object?> { ["approval"] = deactivationApproval })).IsError != true,
        "Deactivation uses the same confirmation contract.");
    Check(!await db.SalesRuleDefinitions.AnyAsync(r => r.Id == rule.Id && r.IsEnabled), "Confirmed deactivation is effective.");
    var chat = await InvokeChatHubAsync(http, "Regel im Chat");
    var chatChange = chat.Result.GetProperty("changes").EnumerateArray().Single();
    Check(chat.Progress.Any(p => p.GetProperty("text").GetString() == "Regelentwurf zur Bestätigung vorbereiten"), "Chat reports the rule tool it actually invokes.");
    Check(await db.SalesRuleDefinitions.CountAsync() == before + 1, "Model-created rule remains a proposal until human confirmation.");
    var chatDraftId = chatChange.GetProperty("draftId").GetGuid();
    var restoredDrafts = await http.GetFromJsonAsync<JsonElement[]>("/api/strategy/drafts");
    Check(restoredDrafts!.Any(d => d.GetProperty("change").GetProperty("draftId").GetGuid() == chatDraftId
        && d.GetProperty("question").GetString() == "Regel im Chat" && !d.GetProperty("expired").GetBoolean()),
        "A new authenticated request restores the same pending card and original question.");
    using var otherUser = new HttpClient { BaseAddress = http.BaseAddress };
    otherUser.DefaultRequestHeaders.Add("X-Test-Identity", "sales");
    var otherDrafts = await otherUser.GetFromJsonAsync<JsonElement[]>("/api/strategy/drafts");
    Check(!otherDrafts!.Any(d => d.GetProperty("change").GetProperty("draftId").GetGuid() == chatDraftId),
        "Another Sales user cannot read the pending approval.");
    using var foreignDiscard = await otherUser.DeleteAsync($"/api/strategy/drafts/{chatDraftId}");
    foreignDiscard.EnsureSuccessStatusCode();
    Check(await db.SalesChatDrafts.AnyAsync(d => d.Id == chatDraftId), "Another user cannot discard the pending card.");
    var expiredDraft = new SalesChatDraft { Id = Guid.NewGuid(), TenantId = SyntheticPlatform.TenantId,
        Subject = "sales-admin", Question = "Erneut prüfen", Title = "Abgelaufener Entwurf", ProtectedApproval = "invalid",
        CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-20) };
    db.SalesChatDrafts.Add(expiredDraft); await db.SaveChangesAsync();
    restoredDrafts = await http.GetFromJsonAsync<JsonElement[]>("/api/strategy/drafts");
    Check(restoredDrafts!.Any(d => d.GetProperty("change").GetProperty("draftId").GetGuid() == expiredDraft.Id
        && d.GetProperty("expired").GetBoolean() && d.GetProperty("change").GetProperty("approval").ValueKind == JsonValueKind.Null),
        "Expired or invalid approval retains its description but cannot be submitted.");
    using var discarded = await http.DeleteAsync($"/api/strategy/drafts/{expiredDraft.Id}");
    discarded.EnsureSuccessStatusCode();
    Check(!await db.SalesChatDrafts.AnyAsync(d => d.Id == expiredDraft.Id), "Discarded cards stay removed on reload.");
    using var confirmedChat = await http.PostAsJsonAsync("/api/strategy/changes/apply", new { approval = chatChange.GetProperty("approval").GetString() });
    confirmedChat.EnsureSuccessStatusCode();
    Check(!await db.SalesChatDrafts.AnyAsync(d => d.Id == chatDraftId), "Successful confirmation removes the persisted pending card.");
    Check(await db.SalesRuleDefinitions.AnyAsync(r => r.Name == "Regel aus Chat" && !r.IsEnabled), "SignalR model proposal can be confirmed as an inactive rule.");
    Console.WriteLine("Rule AI: MCP catalog/read/preview, create/edit, separate activation/deactivation, replay and conflict protection, permissions and SignalR confirmation passed against PostgreSQL.");
}

sealed class SyntheticIdentity(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logs, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logs, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var identity = Request.Headers["X-Test-Identity"].ToString();
        if (identity is not ("sales" or "sales-admin")) return Task.FromResult(AuthenticateResult.NoResult());
        var user = new ClaimsPrincipal(new ClaimsIdentity([
            new Claim("sub", identity), new Claim(ClaimTypes.Role, "sales-user"),
            new Claim(IdentityPlatformTenantContext.TenantClaim, SyntheticPlatform.TenantId.ToString())
        ], Scheme.Name));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(user, Scheme.Name)));
    }
}

sealed class SyntheticSettings : IApplicationSettingsStore
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<Guid, JsonElement> ownerMappings = new();
    public bool Enabled { get; set; } = true;
    public string Provider { get; set; } = "openai-compatible";
    public string? Model { get; set; } = "synthetic-model";
    public string? OllamaModel { get; set; }

    public Task<IReadOnlyCollection<ApplicationSettingValueRecord>> LoadAsync(ApplicationSettingsContext context, CancellationToken cancellationToken = default)
    {
        var values = new Dictionary<string, object>
        {
            ["sales.ai.enabled"] = Enabled,
            ["sales.ai.provider"] = WireContextProbe.Live ? "ollama" : Provider,
            ["sales.ai.openAiKey"] = "synthetic-openai-key",
            ["sales.ai.compatibleKey"] = "synthetic-tenant-key"
        };
        if (Model is not null) values["sales.ai.model"] = Model;
        if (OllamaModel is not null) values["sales.ai.ollamamodel"] = OllamaModel;
        if (context.TenantId is Guid tenant && ownerMappings.TryGetValue(tenant, out var mappings)) values[OwnerMappingService.SettingKey] = mappings;
        return Task.FromResult<IReadOnlyCollection<ApplicationSettingValueRecord>>(values.Select(pair =>
            new ApplicationSettingValueRecord(pair.Key, "tenantApp", context.TenantId, null, JsonSerializer.SerializeToElement(pair.Value),
                DateTimeOffset.UtcNow)).ToArray());
    }

    public Task SetAsync(ApplicationSettingsContext context, string key, string scope, JsonElement value, string? updatedBy, CancellationToken cancellationToken = default)
    {
        if (key != OwnerMappingService.SettingKey) throw new NotSupportedException();
        ownerMappings[context.TenantId] = value.Clone();
        return Task.CompletedTask;
    }

    public Task DeleteAsync(ApplicationSettingsContext context, string key, string scope, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();
}

sealed class SyntheticGatewaySecret : IApplicationSettingsSecretStore
{
    public Task<string?> GetAsync(ApplicationSettingsContext context, string key, string scope, CancellationToken cancellationToken = default)
        => Task.FromResult(scope == ApplicationSettingScopes.PlatformApp ? key switch
        {
            "sales.ai.ollamagatewaykey" => "synthetic-gateway-secret",
            "sales.ai.openaikey" => "synthetic-vault-credential",
            _ => null
        } : null);
    public Task SetAsync(ApplicationSettingsContext context, string key, string value, string scope, string? updatedBy = null,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task DeleteAsync(ApplicationSettingsContext context, string key, string scope, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();
}

sealed class SyntheticModelFactory : ISalesChatModelFactory
{
    public IChatClient Create(SalesModelSelection selection)
    {
        if (WireContextProbe.Live)
            return new OpenAiSalesChatModelFactory().Create(selection with { Endpoint = WireContextProbe.Endpoint });
        if (selection.Endpoint?.Host != "test-provider.invalid" || selection.Provider != "openai-compatible"
            || selection.Model != "synthetic-model" || selection.ApiKey != "synthetic-operator-secret")
            throw new InvalidOperationException("Incorrect model provider, endpoint or credential.");
        if (WireContextProbe.Enabled)
            return new OpenAiSalesChatModelFactory().Create(selection with { Endpoint = WireContextProbe.Endpoint,
                Model = selection.Model });
        return new SyntheticModel();
    }
}

sealed class SyntheticModel : IChatClient
{
    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        if (options?.MaxOutputTokens != 4096 || options.Tools?.OfType<AIFunction>().Count() != 20
            || options.Tools.OfType<AIFunction>().Any(f => f.Name == "sales_apply_change"))
            throw new InvalidOperationException("Agent tool bindings or output limit are incorrect.");
        var isRule = messages.Any(m => m.Text == "Regel im Chat");
        var instructions = options.Instructions + "\n" + string.Join("\n", messages.Where(m => m.Role == ChatRole.System).Select(m => m.Text));
        if (!instructions.Contains("sales_model_info") || !instructions.Contains("sales_rule_options")
            || instructions.Contains("Profilübernahme") || instructions.Contains("FACHMODELL DER SALESPLATTFORM")
            || instructions.Length > 2600)
            throw new InvalidOperationException("The agent must route to knowledge tools without injecting the full manual.");
        var ruleSchema = options.Tools.OfType<AIFunction>().Single(f => f.Name == "sales_prepare_rule").JsonSchema.GetRawText();
        if (!ruleSchema.Contains("deduplicationFields", StringComparison.OrdinalIgnoreCase) || !ruleSchema.Contains("displayName") || !ruleSchema.Contains("scope") || !ruleSchema.Contains("entity") || ruleSchema.Contains("\"category\"") || ruleSchema.Contains("\"taskTitle\""))
            throw new InvalidOperationException("The rule tool schema must distinguish the target, scope and related entity fields without obsolete categories.");
        var repair = messages.LastOrDefault(m => m.Role == ChatRole.User && m.Text?.StartsWith("Regelkorrektur ") == true)?.Text;
        if (repair is not null)
        {
            var last = messages.SelectMany(m => m.Contents).OfType<FunctionResultContent>().LastOrDefault();
            ChatResponse Call(string id, string tool, Dictionary<string, object?> args) => new(new ChatMessage(ChatRole.Assistant, [new FunctionCallContent(id, tool, args)]));
            if (last is null && repair.EndsWith("unknown-tool"))
                return Task.FromResult(Call("unknown", "tool_manager", new() { ["tool"] = "sales_rule_options" }));
            if (last?.CallId == "unknown")
            {
                var feedback = JsonSerializer.SerializeToElement(last.Result);
                if (feedback.GetProperty("error").GetString() != "unknown_sales_tool"
                    || !feedback.GetProperty("availableTools").EnumerateArray().Any(t => t.GetString() == "sales_model_info")
                    || feedback.GetProperty("availableTools").EnumerateArray().Any(t => t.GetString() == "sales_apply_change")
                    || !feedback.GetProperty("nextStep").GetString()!.Contains("ursprünglichen Benutzerauftrag"))
                    throw new InvalidOperationException("Unknown calls must receive safe actionable feedback without exposing approval tools.");
                return Task.FromResult(Call("knowledge", "sales_model_info", new() { ["topic"] = "filters" }));
            }
            if (last is null) return Task.FromResult(Call("knowledge", "sales_model_info", new() { ["topic"] = "filters" }));
            if (last.CallId == "knowledge")
            {
                var knowledge = JsonSerializer.SerializeToElement(last.Result).GetProperty("content").GetString()!;
                if (!knowledge.Contains("deduplicationFields") || !knowledge.Contains("scope customer")
                    || !knowledge.Contains("keine Skala von 1 bis 5")) throw new InvalidOperationException("Missing rule knowledge.");
                return Task.FromResult(Call("catalog", "sales_rule_options", []));
            }
            if (last.CallId == "corrected")
            {
                CheckApprovalHidden(JsonSerializer.SerializeToElement(last.Result));
                return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "Der geprüfte Regelentwurf ist zur Bestätigung bereit.")));
            }
            var config = new TaskRuleConfiguration("lead", "follow-up", "Kontakt nachfassen", 50,
                [[new("lastContact", "olderThan", "30"), new("phone", "present", "")]]);
            if (last.CallId == "catalog")
            {
                if (!JsonSerializer.Serialize(last.Result).Contains("sourceDetails")) throw new InvalidOperationException("Missing source capabilities.");
                config = repair.EndsWith("scope") ? config with { Scope = "unknown" }
                    : repair.EndsWith("source") ? config with { Source = "contact" }
                    : config with { Groups = [[new("lastContactDate", "olderThan", "30")]] };
            }
            else
            {
                var error = JsonSerializer.SerializeToElement(last.Result);
                if (error.GetProperty("error").GetString() != "rule_validation"
                    || !error.GetProperty("message").GetString()!.Contains(repair.EndsWith("scope") ? "scope" : repair.EndsWith("source") ? "source" : "lastContact"))
                    throw new InvalidOperationException("A specific safe validation message must reach the model for correction.");
            }
            return Task.FromResult(Call(last.CallId == "catalog" ? "invalid" : "corrected", "sales_prepare_rule",
                new() { ["input"] = JsonSerializer.SerializeToElement(new TaskRuleInput("Korrekturtest", 0, config, "Synthetischer Entwurf")) }));
        }
        if (!isRule && !messages.Any(m => m.Text == "Tagesprofil im Chat"))
            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "Synthetische Antwort.")));

        var toolResult = messages.SelectMany(m => m.Contents).OfType<FunctionResultContent>().LastOrDefault();
        if (toolResult is null)
            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant,
                [new FunctionCallContent("knowledge", "sales_model_info", new Dictionary<string, object?> { ["topic"] = isRule ? "filters" : "distribution" })])));
        if (toolResult.CallId != "knowledge")
        {
            var serialized = JsonSerializer.SerializeToElement(toolResult.Result);
            CheckApprovalHidden(serialized);
            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, isRule ? "Bitte bestätige den Regelentwurf." : "Bitte bestätige das Tagesprofil.")));
        }
        var args = new Dictionary<string, object?>
        {
            ["name"] = "Tagesprofil aus Chat",
            ["goals"] = JsonSerializer.SerializeToElement(TaskRuleDefaults.Definitions.Where(d => d.Configuration.Scope == "acquisition" && d.Configuration.Source != "work-item").Select(d => new DailyTaskGoal(d.Code, 2))),
            ["industries"] = JsonSerializer.SerializeToElement(Array.Empty<string>()),
            ["roleIds"] = new[] { SyntheticPlatform.TaskRole }
        };
        if (isRule) args = new Dictionary<string, object?> { ["ruleId"] = null,
            ["input"] = JsonSerializer.SerializeToElement(new TaskRuleInput("Regel aus Chat", 0,
                new("lead", "cold-call", "Anrufen", 50, [[new("phone", "present", "")]]), "Synthetischer Chatentwurf")) };
        return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant,
            [new FunctionCallContent("synthetic-change", isRule ? "sales_prepare_rule" : "sales_prepare_daily_plan", args)])));
    }

    private static void CheckApprovalHidden(JsonElement result)
    {
        if (result.ValueKind == JsonValueKind.Object && result.EnumerateObject().Any(p =>
            p.Name.Equals("approval", StringComparison.OrdinalIgnoreCase) && p.Value.ValueKind == JsonValueKind.String))
            throw new InvalidOperationException("The model must never receive an approval token.");
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var answer = await GetResponseAsync(messages, options, cancellationToken);
        yield return new ChatResponseUpdate(ChatRole.Assistant, [new TextReasoningContent("synthetisches internes Modellmaterial")]);
        foreach (var content in answer.Messages.SelectMany(m => m.Contents))
        {
            if (content is TextContent text && text.Text.Length > 10)
            {
                yield return new ChatResponseUpdate(ChatRole.Assistant, text.Text[..10]);
                await Task.Delay(30, cancellationToken);
                yield return new ChatResponseUpdate(ChatRole.Assistant, text.Text[10..]);
            }
            else
            {
                yield return new ChatResponseUpdate(ChatRole.Assistant, [content]);
            }
        }
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;
    public void Dispose() { }
}

sealed class SyntheticPlatform(string? connectionString) : HttpMessageHandler
{
    internal static readonly Guid TenantId = Guid.NewGuid();
    internal static readonly Guid First = Guid.NewGuid();
    internal static readonly Guid Second = Guid.NewGuid();
    internal static readonly Guid TaskRole = Guid.NewGuid();

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var uri = request.RequestUri!;
        object body = uri.AbsolutePath switch
        {
            "/api/database/bindings/sales-plattform/backend" => new PlatformTenantDatabaseBinding(TenantId,
                PlatformTenantDatabaseStrategy.SharedDatabase, connectionString ?? "", "sales_chat", null, "Current", null),
            "/api/application-context/sales-plattform/tenants" => new[] { new { id = TenantId, isTenantAdmin = true } },
            "/api/tenant-portal/tenants" => new[] { new { id = TenantId, membership = new { id = First } } },
            _ when uri.AbsolutePath.EndsWith("/members/by-name") => new[]
            {
                new TeamDirectoryMember(First, "first@example.test", "TenantAdmin", "Active", [new("sales-plattform", true)])
                    { FirstName = "Sina", LastName = "Muster" },
                new TeamDirectoryMember(Second, "second@example.test", "Member", "Active", [new("sales-plattform", true)])
                    { FirstName = "Tom", LastName = "Muster" }
            }.Where(m => !uri.Query.Contains("firstName=") || uri.Query.Contains("firstName=" + m.FirstName)).ToArray(),
            _ when uri.AbsolutePath.EndsWith("/members") => new[]
            {
                new TeamDirectoryMember(First, "first@example.test", "TenantAdmin", "Active", [new("sales-plattform", true)]),
                new TeamDirectoryMember(Second, "second@example.test", "TenantMember", "Active", [new("sales-plattform", true)])
            },
            _ => throw new InvalidOperationException($"Unexpected test URL: {uri.AbsolutePath}")
        };
        if (uri.AbsolutePath == "/api/application-context/sales-plattform/tenants" &&
            request.Headers.Authorization?.Parameter == "member")
            body = new[] { new { id = TenantId, isTenantAdmin = false } };
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(body) });
    }
}

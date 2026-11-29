using System.ComponentModel;
using Microsoft.Extensions.AI;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using SalesPlattform.Backend.Services;

namespace SalesPlattform.Backend.Strategy;

internal sealed partial class SalesOperationsTools
{
    private const string RuleOptions = "sales_rule_options";
    private const string ListRules = "sales_list_rules";
    private const string GetRule = "sales_get_rule";
    private const string PreviewRule = "sales_preview_rule";
    private const string PrepareRule = "sales_prepare_rule";
    private const string ActivateRule = "sales_prepare_rule_activation";
    private const string DeactivateRule = "sales_prepare_rule_deactivation";
    private const string RuleOptionsInfo = "Liefert gemeinsam Filteranleitung, Empfehlungen für Aufgabenfälle, erlaubte Aufgabenziele, Regelbereiche, kombinierbare Filterquellen, Felder und Operatoren und echte Pipeline-/Stufen-IDs für Aufgabenfilter. search filtert Pipeline- oder Stufennamen; offset blättert. Nur Mandantenadministratoren. Keine Schreibwirkung.";
    private const string ListRulesInfo = "Listet gespeicherte Aufgabenfilter nach Name/Beschreibung, mit IDs, Version und Aktivstatus. Keine Schreibwirkung; offset blättert.";
    private const string GetRuleInfo = "Lädt die vollständige gespeicherte Aufgabenfilter samt Beschreibung, Filterdefinition und Version. Vor einer Änderung verwenden.";
    private const string PreviewRuleInfo = "Prüft eine vollständige Regeldefinition ohne sie zu speichern. Für Änderungen ruleId und gelesene Version angeben; neue Regeln mit Version 0. Liefert Trefferzahl und höchstens fünf Beispiele mit Treffergründen.";
    private const string PrepareRuleInfo = "Bereitet ausschließlich eine Aufgabenfilter zur Erzeugung aus CRM-Daten vor: displayName, Beschreibung, Aufgabenziel, Regelbereich, Priorität 0–100 und Bedingungen. Keine Team-/Personenzuweisung, Aufgabenmenge oder Zeitplanung; diese nicht für die Regelanlage abfragen. Für Änderungen ruleId und aktuelle Version verwenden. Speichern erst nach Bestätigung; gespeicherte Regeln sind danach inaktiv. Aktivierung ist eine separate Aktion.";
    private const string ActivateRuleInfo = "Prüft eine gespeicherte Regel erneut und bereitet ihre Aktivierung mit konkreter Definition und Trefferzahl zur ausdrücklichen Bestätigung vor. Speichert oder aktiviert selbst nichts.";
    private const string DeactivateRuleInfo = "Bereitet die Deaktivierung einer gespeicherten Regel zur ausdrücklichen Bestätigung vor. Bestehende Zuweisungen bleiben erhalten.";

    private AIFunction[] AsRuleTools(List<SalesPreparedChange> changes) => [
        AIFunctionFactory.Create(RuleOptionsAsync, RuleOptions, RuleOptionsInfo),
        AIFunctionFactory.Create(ListRulesAsync, ListRules, ListRulesInfo),
        AIFunctionFactory.Create(GetRuleAsync, GetRule, GetRuleInfo),
        AIFunctionFactory.Create(PreviewRuleAsync, PreviewRule, PreviewRuleInfo),
        AIFunctionFactory.Create(async (TaskRuleInput input, CancellationToken ct, Guid? ruleId = null) =>
            await Capture(changes, await PrepareRuleAsync(input, ct, ruleId)), PrepareRule, PrepareRuleInfo),
        AIFunctionFactory.Create(async (Guid ruleId, CancellationToken ct) =>
            await Capture(changes, await PrepareRuleActivationAsync(ruleId, ct)), ActivateRule, ActivateRuleInfo),
        AIFunctionFactory.Create(async (Guid ruleId, CancellationToken ct) =>
            await Capture(changes, await PrepareRuleDeactivationAsync(ruleId, ct)), DeactivateRule, DeactivateRuleInfo)
    ];

    private sealed record Field(string Key, string[] Sources, string[] Operators, string Meaning);
    private static readonly Field[] RuleFields = [
        new("pipeline", ["deal"], ["eq", "neq"], "Pipeline-ID aus dem Katalog"),
        new("stage", ["deal"], ["eq", "neq"], "Stufen-ID aus dem Katalog; PipelineId der Stufe beachten"),
        new("industry", ["customer", "deal", "lead", "contract"], ["eq", "neq"], "Exakter Branchenname, ohne Beachtung der Groß-/Kleinschreibung"),
        new("status", ["customer", "deal", "lead", "contract"], ["eq", "neq"], "Exakter Status des jeweiligen Quellobjekts; keine Arbeitsvorgangsstatus verwenden"),
        new("lastContact", ["customer", "deal", "lead", "contract"], ["olderThan", "present", "missing"], "olderThan: Tage als Zeichenkette 1–36500, mindestens so alt; fehlender Kontakt zählt nicht als alt. Bei customer, deal und contract Kundenkontakt aus importierten E-Mails oder Anrufen mit CountsAsConversation=true; keine bloßen Anrufversuche oder Aufgabenabschlüsse. Bei lead Lead-Kontakt einschließlich CRM-Quellkontakt. Kalendermonate werden nicht unterstützt; 90 Tage sind nur eine Näherung für drei Monate."),
        new("phone", ["lead"], ["present", "missing"], "Telefonnummer des Lead-Ziels; value bei present/missing leer lassen"),
        new("contractEnd", ["contract"], ["withinDays"], "Vertragsende ab heute innerhalb der nächsten 1–36500 Tage; Zahl als Zeichenkette")
    ];

    [McpServerTool(Name = RuleOptions, ReadOnly = true), Description(RuleOptionsInfo)]
    public async Task<object> RuleOptionsAsync(CancellationToken cancellationToken, string? search = null, int offset = 0, string? source = null)
    {
        var catalog = await rules.ListAsync(User, cancellationToken);
        search = Search(search);
        offset = Math.Clamp(offset, 0, 1000000);
        var pipelines = catalog.Pipelines.Where(p => search is null || p.Name.Contains(search, StringComparison.OrdinalIgnoreCase)).ToArray();
        var stages = catalog.Stages.Where(s => search is null || s.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
            || catalog.Pipelines.Any(p => p.Id == s.PipelineId && p.Name.Contains(search, StringComparison.OrdinalIgnoreCase))).ToArray();
        if (source is not null && !TaskRuleDataCatalog.Sources.Any(s => s.Key == source)) throw new ArgumentException("Unbekannte Datenquelle.");
        return new { guidance = new { filters = GetModelInfo("filters"), taskCases = CaseRecommendations },
            schemaVersion = 2,
            sources = TaskRuleDataCatalog.Sources.Select(s => s.Key).ToArray(),
            sourceCatalog = TaskRuleDataCatalog.Sources.Select(s => new { s.Key, s.Name }),
            sourceFields = TaskRuleDataCatalog.Sources.Where(s => s.Key == source).ToArray(),
            links = TaskRuleDataCatalog.Links.Where(l => source is null || l.From == source).ToArray(),
            fieldCatalogUsage = "Für Felder einer Quelle dieses Werkzeug mit source=<key> aufrufen. schemaVersion=2 verwendet sourceFields, bindings und generische Operatoren; fields beschreibt nur das alte Format.",
            fields = RuleFields,
            valueFormat = "value ist eine Zeichenkette. Bei present/missing leer lassen. Tageszahlen als ganze Zahl 1–36500. Pipeline/Stufe ausschließlich mit IDs aus diesem Katalog. Keine SQL-Ausdrücke.",
            operators = new[] {
                new { key = "eq", meaning = "Exakter Vergleich; fehlende Werte erfüllen ihn nicht." },
                new { key = "neq", meaning = "Ungleich; fehlende Werte erfüllen ihn ebenfalls nicht." },
                new { key = "present", meaning = "Wert vorhanden; kein Vergleichswert." },
                new { key = "missing", meaning = "Wert fehlt; kein Vergleichswert." },
                new { key = "olderThan", meaning = "Mindestens die angegebene Anzahl Tage zurück; fehlender Wert zählt nicht." },
                new { key = "withinDays", meaning = "Ab heute bis einschließlich angegebener Tage in der Zukunft." }
            },
            examples = new[] {
                new { entity = "customer", field = "lastContact", @operator = "olderThan", value = "30", meaning = "Kundenkontakt mindestens 30 Tage her." },
                new { entity = "lead", field = "phone", @operator = "present", value = "", meaning = "Verknüpfter Lead hat eine Telefonnummer." },
                new { entity = "target", field = "contractEnd", @operator = "withinDays", value = "90", meaning = "Bei source contract: Vertragsende in den nächsten 90 Tagen." }
            },
            scopes = new[] { "customer", "acquisition" }, entities = new[] { "target", "customer", "deal", "lead" },
            sourceDetails = new[] {
                new { source = "customer", selects = "Aktive Kunden; scope customer verlangt mindestens einen gewonnenen Deal, acquisition schließt solche Kunden aus.", contactAge = "Letzter Kundenkontakt.", result = "Aufgabe am Kunden." },
                new { source = "deal", selects = "Offene Verkaufschancen in aktiven Pipelines/Stufen; abgeschlossene Deals und Endstufen ausgeschlossen.",
                    contactAge = "Letzter Kontakt des zugehörigen Kunden.", result = "Aufgabe am Deal, keine automatische Ansprechpartnerauswahl." },
                new { source = "lead", selects = "Aktive, nicht ausgeschlossene Leads.",
                    contactAge = "Letzter Kontakt am Lead.", result = "Aufgabe am Lead." },
                new { source = "contract", selects = "Aktive Verträge mit aktivem Kunden.",
                    contactAge = "Letzter Kundenkontakt.", result = "Neue Aufgabe am Vertrag; contractEnd withinDays filtert das Vertragsende." }
            },
            unsupported = new[] { "Direkte contact-Quelle", "Freies SQL", "Empfänger oder Zeitplan in einem Aufgabenfilter", "Neuerzeugung derselben erledigten Schlüsselkombination" },
            deduplication = new {
                fixedFields = new[] { "tenant", "filter", "source", "id" },
                selectableFields = new[] {
                    new { key = "lastContact", sources = new[] { "customer", "lead", "deal", "contract" } },
                    new { key = "status", sources = new[] { "customer", "lead", "deal", "contract" } },
                    new { key = "pipeline", sources = new[] { "deal" } },
                    new { key = "stage", sources = new[] { "deal" } },
                    new { key = "contractEnd", sources = new[] { "contract" } }
                },
                semantics = "configuration.deduplicationFields enthält zusätzliche Felder, leer = einmal je Datensatz. Für schemaVersion=2 sind positive verknüpfte Quellen als alias.feld zulässig (Felder aus dem Quellenkatalog). Fallwerte enthalten nur vollständige Abfragetreffer, sortiert mit Datensatz-IDs und Beziehungspfaden. Keine Werte aus none-Beziehungen. Je Wertekombination höchstens eine Aufgabe, auch nach Erledigung. Bei neuem Vertragsende contractEnd verwenden; für erneute Kontaktpause lastContact. Fehlende Werte sind ein eigener Wert, kein Zufallsschlüssel. Werte werden bei Erzeugung gespeichert; andere Regeln am selben Datensatz blockieren diesen Fall nicht. Keine Wiederholung allein durch Zeitablauf. Änderungen erfordern erneute Vorschau/Aktivierung."
            },
            pipelines = pipelines.Skip(offset).Take(50), stages = stages.Skip(offset).Take(50),
            pipelineCount = pipelines.Length, stageCount = stages.Length, offset,
            nextOffset = offset + 50 < Math.Max(pipelines.Length, stages.Length) ? (int?)(offset + 50) : null,
            planning = new { ruleHasAssignee = false, ruleHasSchedule = false, ruleHasQuantity = false,
                application = "Bestandskundenregeln: automatisch direkt an das eindeutige Mapping des CRM-Kundenbesitzers. Akquise: Aufgaben entstehen auch ohne Mengen. Verteilregeln referenzieren Filtercodes mit Mengen; Mitarbeiter- oder vorrangige Zeitraumzuweisungen verteilen den Bestand. Regeln selbst enthalten keine Empfängerplanung." },
            priority = new { minimum = 0, maximum = 100 },
            semantics = "groups: ODER zwischen Gruppen, UND innerhalb jeder Gruppe. Höchstens 8 Gruppen, 10 Bedingungen je Gruppe, 40 insgesamt. Priorität 0–100. source bezeichnet das Aufgabenziel, entity pro Bedingung die Filterquelle. Kunden/Deals/Leads sind über denselben Kunden verknüpft. UND-Bedingungen derselben entity müssen denselben Datensatz treffen. Scope ist ein fester Filter außerhalb aller Gruppen: customer verlangt irgendeinen nicht gelöschten gewonnenen Deal; acquisition verlangt dessen Fehlen. displayName ist zugleich Kategoriename und Navigationstitel, keine separate category oder taskTitle. Ungleichheit trifft fehlende Werte nicht. Bei Deals bleiben Aufgaben am Deal; kein Ansprechpartner wird automatisch gewählt."
        };
    }

    [McpServerTool(Name = ListRules, ReadOnly = true), Description(ListRulesInfo)]
    public async Task<object> ListRulesAsync(CancellationToken cancellationToken, string? search = null, int offset = 0)
    {
        search = Search(search); offset = Math.Clamp(offset, 0, 1000000);
        var found = (await rules.ListAsync(User, cancellationToken)).Rules
            .Where(r => search is null || r.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
                || r.Description?.Contains(search, StringComparison.OrdinalIgnoreCase) == true).ToArray();
        return new { total = found.Length, offset, nextOffset = offset + 20 < found.Length ? (int?)(offset + 20) : null,
            rules = found.Skip(offset).Take(20).Select(r => new { r.Id, displayName = r.Name, r.Description, r.Version, r.Enabled, r.Code, r.Configuration.Source, r.Configuration.Scope }) };
    }

    [McpServerTool(Name = GetRule, ReadOnly = true), Description(GetRuleInfo)]
    public Task<TaskRuleDto> GetRuleAsync(Guid ruleId, CancellationToken cancellationToken) => rules.GetAsync(ruleId, User, cancellationToken);

    [McpServerTool(Name = PreviewRule, ReadOnly = true), Description(PreviewRuleInfo)]
    public async Task<object> PreviewRuleAsync(TaskRuleInput input, CancellationToken cancellationToken, Guid? ruleId = null)
        => PublicPreview(await rules.PreviewDraftAsync(ruleId, input, User, cancellationToken));

    private static object PublicPreview(TaskRulePreview preview) => new { preview.Matches, preview.Available, preview.EvaluatedAt, preview.Explanation,
        examples = preview.Examples.Take(5).Select(r => new { r.Name, r.Pipeline, r.Stage, r.Industry, r.Status, r.LastContactAt,
            hasPhone = !string.IsNullOrWhiteSpace(r.Phone), r.TargetType, r.WorkType, r.SourceRule, r.MatchingGroups }) };

    [McpServerTool(Name = PrepareRule, ReadOnly = true, UseStructuredContent = true), Description(PrepareRuleInfo)]
    public async Task<SalesPreparedChange> PrepareRuleAsync(TaskRuleInput input, CancellationToken cancellationToken, Guid? ruleId = null)
    {
        var preview = await rules.PreviewDraftAsync(ruleId, input, User, cancellationToken);
        var details = await RuleDetails(input.Name, input.Description, input.Configuration, cancellationToken);
        return Prepare(ruleId is null ? "Aufgabenfilter als Entwurf anlegen" : "Aufgabenfilter bearbeiten und deaktivieren",
            [.. details, $"Vorschau: {preview.Matches} Treffer; {preview.Available} mögliche Kandidaten. Stand {preview.EvaluatedAt:O}.",
                "Bestätigung speichert einen inaktiven Entwurf. Eine bestehende aktive Regel wird dadurch deaktiviert. Aktivierung muss separat bestätigt werden."],
            new Change(CurrentTenant(), Subject(), null, null, null,
                new RuleChange("save", ruleId ?? Guid.NewGuid(), ruleId is null, input, null)));
    }

    [McpServerTool(Name = ActivateRule, ReadOnly = true, UseStructuredContent = true), Description(ActivateRuleInfo)]
    public async Task<SalesPreparedChange> PrepareRuleActivationAsync(Guid ruleId, CancellationToken cancellationToken)
    {
        var rule = await rules.GetAsync(ruleId, User, cancellationToken);
        if (rule.Enabled) throw new McpException("Diese Regel ist bereits aktiv.");
        var preview = await rules.PreviewAsync(ruleId, User, cancellationToken);
        return Prepare("Aufgabenfilter aktivieren", [.. await RuleDetails(rule.Name, rule.Description, rule.Configuration, cancellationToken),
            $"Version {rule.Version}; Vorschau: {preview.Matches} Treffer, {preview.Available} mögliche Kandidaten ({preview.EvaluatedAt:O}).",
            preview.Explanation, rule.Configuration.Scope == "customer" ? "Bestandskundenaufgaben werden automatisch erzeugt und dem CRM-Kundenbesitzer über das eindeutige Mapping zugewiesen." : "Aktive Akquisefilter erzeugen Aufgaben unabhängig von Verteilregeln. Verteilregeln wählen diese Filter und Mengen zur anschließenden Verteilung aus."],
            new Change(CurrentTenant(), Subject(), null, null, null,
                new RuleChange("activate", ruleId, false, null, new(rule.Version, preview.PreviewToken))));
    }

    [McpServerTool(Name = DeactivateRule, ReadOnly = true, UseStructuredContent = true), Description(DeactivateRuleInfo)]
    public async Task<SalesPreparedChange> PrepareRuleDeactivationAsync(Guid ruleId, CancellationToken cancellationToken)
    {
        var rule = await rules.GetAsync(ruleId, User, cancellationToken);
        if (!rule.Enabled) throw new McpException("Diese Regel ist bereits inaktiv.");
        return Prepare("Aufgabenfilter deaktivieren", [rule.Name, $"Version {rule.Version}", rule.Description ?? "",
            "Die Regel wird nicht weiter angewendet. Bereits zugewiesene Aufgaben bleiben erhalten."],
            new Change(CurrentTenant(), Subject(), null, null, null,
                new RuleChange("deactivate", ruleId, false, null, new(rule.Version, null))));
    }

    private async Task<string[]> RuleDetails(string name, string? description, TaskRuleConfiguration config, CancellationToken ct)
    {
        var catalog = await rules.ListAsync(User, ct);
        string Value(TaskRuleCondition condition) => condition.Field switch {
            "pipeline" => catalog.Pipelines.FirstOrDefault(p => p.Id == Guid.Parse(condition.Value))?.Name ?? condition.Value,
            "stage" => catalog.Stages.FirstOrDefault(s => s.Id == Guid.Parse(condition.Value)) is { } stage
                ? $"{catalog.Pipelines.FirstOrDefault(p => p.Id == stage.PipelineId)?.Name} / {stage.Name}" : condition.Value,
            _ => condition.Value
        };
        string FieldLabel(string key) => key switch {
            "pipeline" => "Pipeline", "stage" => "Stufe", "industry" => "Branche", "status" => "Status",
            "contractEnd" => "Vertragsende", "lastContact" => "Letzter Kontakt", "phone" => "Telefonnummer", "targetType" => "Zieltyp",
            "workType" => "Vorgangstyp", "sourceRule" => "Quellregel", "otherStep" => "Anderer offener Folgeschritt",
            "previousStep" => "Vorgänger vorhanden", "requiresApproval" => "Freigabe erforderlich", _ => key };
        string ConditionText(TaskRuleCondition c) => $"{c.Entity}: {FieldLabel(c.Field)} " + (c.Operator switch {
            "eq" => "ist ", "neq" => "ist nicht ", "present" => "vorhanden", "missing" => "fehlt",
            "withinDays" => "innerhalb der nächsten ", "olderThan" => "vor mindestens ", _ => c.Operator })
            + (c.Operator is "present" or "missing" ? "" : Value(c)) + (c.Operator is "olderThan" or "withinDays" ? " Tagen" : "");
        return [name, description ?? "", $"Aufgabenziel: {config.Source}; Regelbereich: {config.Scope}; Priorität: {config.Priority}.",
            "Aufgabenfall: " + TaskRuleEngine.DescribeCase(config),
            .. config.Bindings.Select(b => $"Verknüpfung {b.Alias}: {b.From} → {b.Source}, {b.ForeignKey}, Richtung {(b.Reverse ? "zugehörige Datensätze" : "referenzierter Datensatz")}, {(b.Quantifier == "none" ? "kein Treffer" : "mindestens ein Treffer")}."),
            $"Fälligkeit: {config.DueField ?? "bei Erstellung"}, Versatz {config.DueOffsetDays} Tage. Fachliche Freigabe erforderlich: {config.RequiresApproval}.",
            .. config.Groups.Select((group, index) => $"{(index == 0 ? "Gruppe" : "ODER Gruppe")} {index + 1}: "
                + string.Join(" UND ", group.Select(ConditionText))),
            config.Source == "work-item" ? "Ordnet vorhandene Vorgänge zu; erzeugt keine neuen Aufgaben."
                : "Erzeugt je gespeichertem Aufgabenfall höchstens eine Aufgabe; geänderte Werte erlauben einen neuen Fall, sobald keine Aufgabe am Ziel offen ist. Maximal 500 neue Aufgaben je Lauf." ];
    }

    private async Task<object> ApplyRuleAsync(RuleChange change, CancellationToken ct)
    {
        TaskRuleDto saved;
        if (change.Action == "save" && change.Input is { } input)
            saved = await rules.SaveAsync(change.Create ? null : change.Id, input, User, ct, change.Create ? change.Id : null);
        else if (change.Action is "activate" or "deactivate" && change.Activation is { } activation)
            saved = await rules.SetActiveAsync(change.Id, activation, change.Action == "activate", User, ct);
        else throw new McpException("Der Regelvorschlag ist unvollständig.");
        return new { saved.Id, saved.Version, saved.Enabled,
            message = change.Action == "save" ? $"Regel „{saved.Name}“ wurde als inaktiver Entwurf gespeichert. Aktivierung bitte separat bestätigen."
                : $"Regel „{saved.Name}“ wurde {(saved.Enabled ? "aktiviert" : "deaktiviert")}." };
    }

    private sealed record RuleChange(string Action, Guid Id, bool Create, TaskRuleInput? Input, TaskRuleActivation? Activation);
}

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;

namespace SalesPlattform.Backend.Services;

internal static class TaskRuleLegacyMigration
{
    private sealed record Seed(string Legacy, string Code, string Name, string Description, TaskRuleConfiguration Config);
    internal static async Task EnsureAsync(SalesPlattformDbContext db, SalesRuleConfiguration settings, DateTimeOffset now, CancellationToken ct)
    {
        var all = await db.SalesRuleDefinitions.ToArrayAsync(ct);
        // Only repair names originally supplied by this migration; preserve user edits.
        foreach (var seed in Seeds(settings))
        {
            var oldName = seed.Name.Split(" · ")[0];
            var existing = all.FirstOrDefault(r => r.Code == seed.Code && r.Name == oldName
                && r.UpdatedBy == "system:legacy-task-filter-migration");
            if (existing is null) continue;
            existing.Name = seed.Name;
            existing.Version++;
            existing.UpdatedAt = now;
            existing.UpdatedBy = "system:task-filter-names";
        }
        await db.SaveChangesAsync(ct);
        var legacy = all.Where(r => r.AutomationMode == "worklist" && r.Code.StartsWith("R-")).ToArray();
        // The marker lives on the original definition; disabling it is permanent and never undone by seeding.
        if (legacy.Length == 0 && all.Any(r => r.UpdatedBy == "system:legacy-task-filter-migration")) return;
        var seeds = Seeds(settings).ToList();
        foreach (var category in await db.SalesProductCategories.Where(c => c.IsActive).ToArrayAsync(ct))
        {
            var bindings = new TaskRuleBinding[] {
                new("deals", "deal", "target", "customerId", true, "none"),
                new("dealProduct", "product", "deals", "productId"),
                new("contracts", "contract", "target", "customerId", true, "none"),
                new("contractProduct", "product", "contracts", "productId") };
            var config = new TaskRuleConfiguration("customer", "customer", 55, [[
                new("lifetimeRevenue", "gte", settings.CrossSellingMinimumCustomerValue.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                new("status", "eq", "won", "deals"), new("categoryId", "eq", category.Id.ToString(), "dealProduct"),
                new("categoryId", "eq", category.Id.ToString(), "contractProduct") ]]) { SchemaVersion = 2, Bindings = bindings };
            seeds.Add(new("R-10", "MIG-R-10-" + category.Id.ToString("N"), "Cross-Selling · " + category.Name,
                "Bestandskunde ohne gewonnenen Deal oder aktiven Vertrag in dieser Produktkategorie. Je Kunde und Filter einmalig.", config));
        }
        var created = new List<(Seed Seed, SalesRuleDefinition Rule)>();
        foreach (var seed in seeds)
        {
            TaskRuleGraphValidation.Validate(seed.Config);
            var prior = all.FirstOrDefault(r => r.Code == seed.Code);
            if (prior is not null) { created.Add((seed, prior)); continue; }
            var original = legacy.FirstOrDefault(r => r.Code == seed.Legacy);
            var rule = new SalesRuleDefinition { Id = new Guid(MD5.HashData(Encoding.UTF8.GetBytes($"{db.CurrentTenantId}:migrated-filter:{seed.Code}"))),
                TenantId = db.CurrentTenantId, Code = seed.Code, Name = seed.Name, Description = seed.Description,
                Version = 1, AutomationMode = TaskRuleEngine.Mode, IsEnabled = original?.IsEnabled ?? true,
                ParametersJson = JsonSerializer.Serialize(seed.Config), UpdatedAt = now, UpdatedBy = "system:legacy-task-filter-migration" };
            db.SalesRuleDefinitions.Add(rule); created.Add((seed, rule));
        }
        // Preserve the original row and configuration as migration evidence, but remove its generator mode.
        foreach (var rule in legacy) {
            rule.AutomationMode = "migrated-worklist"; rule.IsEnabled = false; rule.UpdatedAt = now;
            rule.UpdatedBy = "system:legacy-task-filter-migration";
        }
        var won = await db.SalesDeals.Where(d => d.Status == "won" && d.SourceDeletedAt == null && d.CustomerId != null)
            .Select(d => d.CustomerId!.Value).ToHashSetAsync(ct);
        var graph = await TaskRuleGraph.LoadAsync(db, now, ct);
        var oldItems = await db.SalesWorkItems.Include(w => w.Relations)
            .Where(w => w.SourceRuleCode != null && w.SourceRuleCode.StartsWith("R-")).ToArrayAsync(ct);
        foreach (var item in oldItems)
        {
            var target = item.Relations.FirstOrDefault(r => r.RelationRole == "primary");
            if (target is null || !graph.Rows.TryGetValue(target.TargetType, out var rows)) continue;
            var row = rows.FirstOrDefault(r => r.Id == target.TargetId);
            if (row is null) continue;
            var customerId = target.TargetType == "customer" ? target.TargetId : row.GuidValue("customerId");
            var scope = customerId is Guid customer && won.Contains(customer) ? "customer" : "acquisition";
            var successors = created.Where(x => x.Seed.Legacy == item.SourceRuleCode && x.Seed.Config.Source == target.TargetType
                && (x.Seed.Config.Scope == scope || TaskRuleEngine.RoutesDirectlyToOwner(x.Seed.Config.Source))).ToArray();
            // Category-specific cross-sell history has no unambiguous category relation; keep it as historical work.
            if (successors.Length != 1) continue;
            var successor = successors[0];
            var oldCode = item.SourceRuleCode;
            item.SourceRuleCode = successor.Rule.Code;
            item.WorkItemType = TaskRuleEngine.WorkTypePrefix + successor.Rule.Code;
            // No invented historical field values: a legacy occurrence conservatively blocks recurrence.
            item.HasGenerationSnapshot = false;
            item.UpdatedAt = now;
            db.SalesWorkItemEvents.Add(new SalesWorkItemEvent { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
                WorkItemId = item.Id, EventType = "legacy-rule-migrated", OccurredAt = now,
                DetailsJson = JsonSerializer.Serialize(new { oldCode, newCode = successor.Rule.Code }) });
            foreach (var assignment in await db.SalesTaskAssignments.Where(a => a.WorkItemId == item.Id).ToArrayAsync(ct)) {
                assignment.RuleCode = successor.Rule.Code; assignment.TaskType = successor.Rule.Code; assignment.RuleScope = successor.Seed.Config.Scope;
            }
        }
        await db.SaveChangesAsync(ct);
    }

    private static IEnumerable<Seed> Seeds(SalesRuleConfiguration s)
    {
        var result = new List<Seed>();
        TaskRuleCondition C(string f, string op, object value, string entity = "target") => new(f, op, Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture)!, entity);
        void Add(string legacy, string name, string source, TaskRuleCondition[][] groups, string[] keys,
            string? due = null, int offset = 0, bool approval = false, int priority = 60, string? fixedScope = null,
            TaskRuleBinding[]? bindings = null, string suffix = "", string notification = "none", TaskRuleEscalation? escalation = null) {
            foreach (var scope in fixedScope is null ? new[] { "customer", "acquisition" } : new[] { fixedScope }) {
                var config = new TaskRuleConfiguration(source, scope == "internal" ? "acquisition" : scope, priority, groups) { SchemaVersion = 2,
                    Bindings = bindings ?? [], DeduplicationFields = keys, DueField = due, DueOffsetDays = offset, RequiresApproval = approval, NotificationAudience = notification, Escalation = escalation };
                var sourceLabel = source switch {
                    "customer" => "Kundendatensätze", "lead" => "Leads", "deal" => "Deals",
                    "contract" => "Verträge", "offer" => "Angebote", "order" => "Aufträge",
                    "invoice" => "Rechnungen", "service-case" => "Servicefälle",
                    "owner" => "Mitarbeiterziele", "appointment" => "Termine",
                    "owner-change" => "Zuständigkeitsanträge", _ => source };
                var displayName = scope == "internal" ? $"{name} · {sourceLabel}"
                    : $"{name} · {(scope == "customer" ? "Bestandskunden" : "Nichtbestandskunden")} · {sourceLabel}";
                result.Add(new(legacy, $"MIG-{legacy}-{source}-{scope}{suffix}", displayName,
                    $"Aus {legacy} übernommener Aufgabenfilter. Kriterien, Fallfelder und Fälligkeit sind im Editor änderbar. " +
                    (approval ? "Die Aufgabe erfordert eine fachliche Freigabe; keine automatische CRM-Änderung." : "Keine automatische CRM-Änderung."), config));
            }
        }
        Add("R-01", "Erneut anrufen", "lead", [[C("isOpen","eq",true),C("callsSinceConversation","gte",1),C("callsSinceConversation","lt",s.CallEmailFollowUpAttempts)]], ["lastPhoneCallAt","callsSinceConversation"], "lastPhoneCallAt", s.CallFollowUpIntervalDays);
        Add("R-02", "E-Mail-Folgeaktion prüfen", "lead", [[C("isOpen","eq",true),C("callsSinceConversation","eq",s.CallEmailFollowUpAttempts)]], ["lastPhoneCallAt","callsSinceConversation"], "lastPhoneCallAt", s.CallEmailFollowUpIntervalDays, true);
        Add("R-03", "Langläufer bearbeiten", "lead", [[C("isOpen","eq",true),C("callsSinceConversation","gte",s.CallLongRunnerMinAttempts),C("callsSinceConversation","lte",s.CallLongRunnerMaxAttempts)]], ["lastPhoneCallAt","callsSinceConversation"], "lastPhoneCallAt", s.CallLongRunnerIntervalDays);
        Add("R-04", "Erreichbarkeit klären", "lead", [[C("isOpen","eq",true),C("callsSinceConversation","gt",s.CallNotReachableAfterAttempts)]], ["lastPhoneCallAt","callsSinceConversation"], "lastPhoneCallAt", approval:true, priority:85);
        Add("R-05", "Deal ohne Aktivität", "deal", [[C("isOpen","eq",true),C("effectiveActivityAt","olderThan",s.DealInactiveDays)]], ["effectiveActivityAt"], "effectiveActivityAt", s.DealInactiveDays, escalation: new([C("effectiveActivityAt","olderThan",s.DealCockpitEscalationDays)], 85, true));
        Add("R-06", "Vertrag verlängern", "contract", [[C("isOpen","eq",true),C("contractEnd","withinDays",s.ContractRenewalHorizonDays)]], ["contractEnd"], "contractEnd", priority:90, fixedScope:"customer", escalation: new([C("contractEnd","withinDays",s.ContractCriticalDays)], 100, false));
        foreach (var source in new[] { "customer", "lead" })
            Add("R-07", "Kontakt aufnehmen", source, source == "customer"
                ? [[C("lastContact","missing","")],[C("lastContact","olderThan",s.ContactInactiveDays)]]
                : [[C("isOpen","eq",true),C("lastContact","missing","")],[C("isOpen","eq",true),C("lastContact","olderThan",s.ContactInactiveDays)]], ["lastContact"]);
        var noPending = new TaskRuleBinding[] { new("request","owner-change","target","customerId",true,"none") };
        Add("R-08", "Zuständigkeit klären", "customer", [
            [C("ownerId","present",""),C("ownerAssignedAt","olderThan",s.OwnerChangeAfterDays),C("lastContact","missing",""),C("isPending","eq",true,"request")],
            [C("ownerId","present",""),C("ownerAssignedAt","olderThan",s.OwnerChangeAfterDays),C("lastContact","olderThan",s.OwnerChangeNoContactDays),C("isPending","eq",true,"request")]],
            ["ownerAssignedAt","lastContact"], approval:true, bindings:noPending);
        Add("R-08", "Zuständigkeitsstufe prüfen", "deal", [[C("isOpen","eq",true),C("isOwnerChangeStage","eq",true,"stage")]],
            ["pipelineStageId"], approval:true, bindings:[new("stage","stage","target","pipelineStageId")]);
        Add("R-08", "Zuständigkeitsantrag prüfen", "owner-change", [[C("isPending","eq",true)]], [], "requestedAt", approval:true, fixedScope:"internal");
        Add("R-09", "Lead qualifizieren", "lead", [[C("isOpen","eq",true),C("callsSinceConversation","eq",0),C("firstActivityAt","missing",""),C("lastContact","missing",""),C("lastPhoneCallAt","missing",""),C("workingHoursSinceCreation","gte",s.LeadFirstResponseWorkingHours)]], [], notification:"owner", escalation: new([C("workingHoursSinceCreation","gte",s.LeadEscalationWorkingHours)], 90, true, "management"));
        Add("R-11", "Ziel-Pace prüfen", "owner", [[C("targetGapPoints","gt",s.TargetPaceGapPoints)]], ["currentFiscalYearId"], approval:true, priority:100, fixedScope:"internal", notification:"management");
        Add("R-12", "Termin absichern", "appointment", [[C("isOpen","eq",true),C("rescheduleCount","gte",s.AppointmentRescheduleCount)]], ["startsAt","rescheduleCount"], "startsAt", fixedScope:"internal");
        Add("R-13", "Account Care", "customer", [
            [C("lifetimeRevenue","gt",0),C("lifetimeRevenue","gte",s.AccountCareMinimumRevenue),C("lastPhoneCallAt","missing","")],
            [C("lifetimeRevenue","gt",0),C("lifetimeRevenue","gte",s.AccountCareMinimumRevenue),C("lastPhoneCallAt","olderThan",s.AccountCareInactiveDays)]],
            ["lastPhoneCallAt"], "lastPhoneCallAt", s.AccountCareInactiveDays, fixedScope:"customer");
        Add("R-14", "Verlorenen Deal reaktivieren", "deal", new[] { "lost", "closed_lost" }.SelectMany(status => new[] { "timing", "budget", "zeit" }
            .Select(reason => new[] { C("status","eq",status),C("lossReason","contains",reason),C("effectiveLostAt","olderThan",s.LostDealReactivationAgeDays) })).ToArray(),
            ["effectiveLostAt"], "effectiveLostAt", s.LostDealReactivationAgeDays, true);
        Add("R-15", "Servicefall bearbeiten", "service-case", [[C("isOpen","eq",true),C("isUrgent","eq",true)],
            [C("isOpen","eq",true),C("dueAt","olderThan",0)], [C("isOpen","eq",true),C("dueAt","missing",""),C("openedAt","olderThan",s.ServiceCaseResponseDays)]], ["dueAt"], "dueAt", approval:true);
        Add("R-16", "Angebot nachfassen", "offer", [[C("isOpen","eq",true),C("sentAt","olderThan",s.OfferFollowUpDays)]], ["sentAt"], "sentAt", s.OfferFollowUpDays);
        Add("R-17", "Lieferverzug prüfen", "order", [[C("isOpen","eq",true),C("deliveredAt","missing",""),C("promisedAt","olderThan",s.OrderDeliveryEscalationDays)]], ["promisedAt"], "promisedAt", s.OrderDeliveryEscalationDays, true);
        Add("R-18", "Überfällige Rechnung prüfen", "invoice", [[C("isOpen","eq",true),C("effectiveOpenAmount","gt",0),C("dueAt","olderThan",s.InvoiceOverdueGraceDays)]], ["dueAt"], "dueAt", s.InvoiceOverdueGraceDays, true);
        return result;
    }
}

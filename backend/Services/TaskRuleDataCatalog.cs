using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;

namespace SalesPlattform.Backend.Services;

// A closed registry of business sources. Integration credentials, settings and raw payloads are never exposed.
public static class TaskRuleDataCatalog
{
    public sealed record Field(string Key, string Name, string Kind, string[] Operators, bool CanDefineCase = true);
    public sealed record Source(string Key, string Name, Field[] Fields);
    public sealed record Link(string From, string To, string ForeignKey, bool Reverse = false);
    internal sealed record Registration(string Key, string Name, Type Type,
        Func<SalesPlattformDbContext, CancellationToken, Task<SalesEntity[]>> Load);
    private static Registration Register<T>(string key, string name) where T : SalesEntity =>
        new(key, name, typeof(T), async (db, ct) => (await db.Set<T>().AsNoTracking().ToArrayAsync(ct)).Cast<SalesEntity>().ToArray());
    internal static readonly Registration[] Registrations = [
        Register<SalesCustomer>("customer", "Kunden"), Register<SalesLead>("lead", "Leads"),
        Register<SalesDeal>("deal", "Deals"), Register<SalesContract>("contract", "Verträge"),
        Register<SalesOwner>("owner", "CRM-Benutzer"), Register<SalesTeam>("team", "Teams"),
        Register<SalesTeamMember>("team-member", "Teammitgliedschaften"),
        Register<SalesActivity>("activity", "Aktivitäten / Kontakte"),
        Register<SalesAppointment>("appointment", "Termine"), Register<SalesServiceCase>("service-case", "Servicefälle"),
        Register<SalesOffer>("offer", "Angebote"), Register<SalesOrder>("order", "Aufträge"),
        Register<SalesInvoice>("invoice", "Rechnungen"), Register<SalesProduct>("product", "Produkte"),
        Register<SalesProductCategory>("product-category", "Produktkategorien"),
        Register<SalesPipeline>("pipeline", "Pipelines"), Register<SalesPipelineStage>("stage", "Pipeline-Stufen"),
        Register<SalesTarget>("target", "Vertriebsziele"), Register<SalesFiscalYear>("fiscal-year", "Geschäftsjahre"),
        Register<SalesTargetPeriod>("target-period", "Zielzeiträume"),
        Register<SalesOwnerChangeRequest>("owner-change", "Zuständigkeitsanträge")
    ];
    private static readonly Dictionary<string, string> ForeignSources = new() {
        ["CustomerId"]="customer", ["OwnerId"]="owner", ["OldOwnerId"]="owner", ["ProposedOwnerId"]="owner",
        ["DealId"]="deal", ["ContractId"]="contract", ["ProductId"]="product", ["CategoryId"]="product-category",
        ["PipelineId"]="pipeline", ["PipelineStageId"]="stage", ["OfferId"]="offer", ["OrderId"]="order",
        ["FiscalYearId"]="fiscal-year", ["TargetPeriodId"]="target-period", ["TeamId"]="team"
    };
    internal static string Key(string property) => char.ToLowerInvariant(property[0]) + property[1..];
    internal static PropertyInfo[] Properties(Type type) => type.GetProperties().Where(p =>
        p.GetCustomAttribute<NotMappedAttribute>() is null && p.Name != "TenantId"
        && (Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType) is var t
        && (t == typeof(string) || t == typeof(Guid) || t == typeof(bool) || t == typeof(int)
            || t == typeof(decimal) || t == typeof(double) || t == typeof(DateTimeOffset) || t == typeof(DateOnly)))
        .ToArray();
    public static string[] Operators(string kind) => kind switch {
        "number" => ["eq", "neq", "gt", "gte", "lt", "lte", "present", "missing"],
        "date" => ["olderThan", "withinDays", "afterDays", "eq", "gt", "gte", "lt", "lte", "present", "missing"],
        "text" => ["eq", "neq", "contains", "present", "missing"],
        _ => ["eq", "neq", "present", "missing"]
    };
    internal static string Kind(Type type) => (Nullable.GetUnderlyingType(type) ?? type) is var t
        ? t == typeof(DateTimeOffset) || t == typeof(DateOnly) ? "date"
        : t == typeof(bool) ? "boolean" : t == typeof(Guid) ? "id"
        : t == typeof(string) ? "text" : "number" : "text";
    public static Source[] Sources => Registrations.Select(r => new Source(r.Key, r.Name,
        Properties(r.Type).Select(p => new Field(Key(p.Name), p.Name, Kind(p.PropertyType), Operators(Kind(p.PropertyType)))).Concat(Computed(r.Key)).ToArray())).ToArray();
    internal static IEnumerable<Field> Computed(string source)
    {
        yield return new("isOpen", "Offener Geschäftsstatus", "boolean", Operators("boolean"));
        if (source is "customer" or "lead" or "deal" or "contract") yield return new("lastContact", "Letzter Kontakt", "date", Operators("date"));
        if (source == "contract") yield return new("contractEnd", "Vertragsende", "date", Operators("date"));
        if (source == "deal") {
            yield return new("effectiveActivityAt", "Letzte Aktivität, ersatzweise Erstellung", "date", Operators("date"));
            yield return new("reactivationAnchorAt", "Letzter Abschluss oder Kundenkontakt", "date", Operators("date"));
            yield return new("effectiveLostAt", "Abschluss, ersatzweise Änderung/Erstellung", "date", Operators("date"));
            yield return new("pipeline", "Pipeline-ID", "id", Operators("id"));
            yield return new("stage", "Stufen-ID", "id", Operators("id"));
        }
        if (source == "owner-change") yield return new("isPending", "Antrag wartet auf Entscheidung", "boolean", Operators("boolean"));
        if (source == "stage") yield return new("isOwnerChangeStage", "Stufe zur Zuständigkeitsklärung", "boolean", Operators("boolean"));
        if (source == "service-case") yield return new("isUrgent", "Hohe oder kritische Dringlichkeit", "boolean", Operators("boolean"));
        if (source == "invoice") yield return new("effectiveOpenAmount", "Offener Betrag, ersatzweise Rechnungsbetrag", "number", Operators("number"));
        if (source == "lead") yield return new("workingHoursSinceCreation", "Arbeitsstunden seit Erstellung (Mandantenkalender)", "number", Operators("number"), false);
        if (source == "owner") {
            yield return new("targetGapPoints", "Umsatz-Zielrückstand in Prozentpunkten", "number", Operators("number"), false);
            yield return new("currentFiscalYearId", "Aktuelles Geschäftsjahr", "id", Operators("id"));
        }
    }
    public static Link[] Links => Registrations.SelectMany(r => Properties(r.Type)
        .Where(p => ForeignSources.ContainsKey(p.Name))
        .Select(p => new Link(r.Key, ForeignSources[p.Name], Key(p.Name))))
        .Concat(new[] { "activity", "appointment" }.SelectMany(from =>
            new[] { "customer", "lead", "deal", "contract", "offer", "order", "invoice", "service-case" }
                .Select(to => new Link(from, to, "relation"))))
        .SelectMany(l => new[] { l, new Link(l.To, l.From, l.ForeignKey, true) }).ToArray();
}

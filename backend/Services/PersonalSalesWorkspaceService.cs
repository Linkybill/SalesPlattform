using System.Security.Claims;
using IdentityPlatform.Shared.Authorization;
using IdentityPlatform.Shared.Database;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;

namespace SalesPlattform.Backend.Services;

public sealed record PersonalSalesOwnerScope(Guid MembershipId, Guid[] OwnerIds, string? Message);
public sealed record PersonalSalesCustomerRow(Guid Id, string Name, string? Status, DateTimeOffset? LastContactAt,
    string? NextStep, DateTimeOffset? NextStepAt, string? CrmUrl, decimal? LifetimeRevenue, string? Currency,
    string? ContactName = null, string? Phone = null, string? Email = null);
public sealed record PersonalSalesLeadRow(Guid Id, string Name, string? CompanyName, string? Status,
    string? Source, DateTimeOffset? LastContactAt, DateTimeOffset? ResponseDueAt, string? Phone, string? Email,
    string? CrmUrl, string? NextStep, DateTimeOffset? NextStepAt);
public sealed record PersonalSalesPage<T>(int Page, int PageSize, int Total, int WithoutNextStep, bool OwnerMappingAvailable,
    string? Message, IReadOnlyList<T> Items);
public sealed record PersonalSalesHistory(string Type, string Title, string? Detail, DateTimeOffset At, string? CrmUrl);
public sealed record PersonalSalesOpenItem(string Type, string Title, string? Status, DateTimeOffset? At, decimal? Amount, string? Currency, string? CrmUrl);
public sealed record PersonalSalesCustomerDetail(PersonalSalesCustomerRow Customer, IReadOnlyList<PersonalSalesHistory> History,
    IReadOnlyList<PersonalSalesOpenItem> OpenItems);
public sealed record PersonalSalesLeadDetail(PersonalSalesLeadRow Lead, IReadOnlyList<PersonalSalesHistory> History);
public sealed record PersonalSalesNumbers(DateTimeOffset AsOf, string TimeZone, DateTimeOffset? DataAsOf,
    int Calls, int Conversations, decimal? ReachRate, int PreviousWeekCalls, int PreviousWeekConversations,
    int AppointmentsCreated, decimal? AppointmentTarget, string? AppointmentTargetReason,
    int OpenOffers, decimal? OpenOfferAmount, string? OpenOfferCurrency,
    int WonDeals, decimal? WonAmount, string? WonCurrency,
    decimal? OfferToOrderRate, int OffersInPeriod, int OffersWithOrders,
    int? MonthlyClosureTarget, string? MonthlyClosureTargetReason,
    decimal? PacePercent, decimal? AchievementPercent, decimal? TargetTodayPercent,
    int RemainingClosures, int WorkingDaysRemaining, int? RequiredAppointments,
    decimal? AppointmentToClosureRate, string? AppointmentToClosureRateReason);

public sealed class PersonalSalesWorkspaceService(
    PlatformTenantDbContextFactory<SalesPlattformDbContext> factory,
    SalesTeamDirectory directory,
    OwnerMappingService ownerMappings,
    SalesTaskPlanningService taskPlanning)
{
    private static readonly TimeZoneInfo Berlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");

    private async Task<PersonalSalesOwnerScope> OwnerScopeAsync(SalesPlattformDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!HasSalesAccess(user)) throw new UnauthorizedAccessException();
        var member = await directory.CurrentMembershipAsync(user, ct);
        var mappings = await ownerMappings.RoutingAsync(db.CurrentTenantId, ct);
        var activeIds = await db.SalesOwners.AsNoTracking().Where(x => x.IsActive && x.SourceDeletedAt == null)
            .Select(x => x.Id).ToArrayAsync(ct);
        var ownerIds = SelectPrimaryOwnerIds(mappings, member, activeIds);
        return new(member, ownerIds, ownerIds.Length == 0 ? "Keine eindeutige CRM-Zuordnung. Bitte die Mandantenadministration kontaktieren." : null);
    }

    internal static bool HasSalesAccess(ClaimsPrincipal user)
        => TenantApplicationRole.IsInRole(user, "sales-user") || TenantApplicationRole.IsInRole(user, "sales-manager")
            || TenantApplicationRole.IsInRole(user, "sales-management") || TenantApplicationRole.IsInRole(user, "sales-backoffice");

    internal static Guid[] SelectPrimaryOwnerIds(IEnumerable<OwnershipMapping> mappings, Guid membershipId, IEnumerable<Guid> activeOwnerIds)
        => SelectPrimaryOwnerMemberships(mappings, activeOwnerIds)
            .Where(mapping => mapping.Value == membershipId).Select(mapping => mapping.Key).ToArray();

    internal static Dictionary<Guid, Guid> SelectPrimaryOwnerMemberships(IEnumerable<OwnershipMapping> mappings,
        IEnumerable<Guid> activeOwnerIds)
    {
        var active = activeOwnerIds.ToHashSet();
        return mappings.Where(x => active.Contains(x.OwnerId)).GroupBy(x => x.OwnerId)
            .Where(group => group.Count() == 1).Select(group => group.Single())
            .Where(mapping => mapping.Role == "primary" && mapping.MembershipId.HasValue)
            .ToDictionary(mapping => mapping.OwnerId, mapping => mapping.MembershipId!.Value);
    }

    public async Task<PersonalSalesPage<PersonalSalesCustomerRow>> CustomersAsync(ClaimsPrincipal user, string? search, int page, int pageSize, bool withoutNextStep, CancellationToken ct)
    {
        await using var session = await factory.OpenReadOnlyAsync(ct);
        var db = session.Context;
        var scope = await OwnerScopeAsync(db, user, ct);
        var ids = scope.OwnerIds;
        var query = db.SalesCustomers.AsNoTracking().Where(c => c.OwnerId != null && ids.Contains(c.OwnerId.Value)
            && c.IsActive && c.SourceDeletedAt == null && db.SalesDeals.Any(d => d.CustomerId == c.Id && d.Status == "won" && d.SourceDeletedAt == null));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var needle = search.Trim();
            query = query.Where(c => c.Name.Contains(needle) || (c.LegalName != null && c.LegalName.Contains(needle))
                || db.SalesLeads.Any(l => l.CustomerId == c.Id && l.OwnerId != null && ids.Contains(l.OwnerId.Value)
                    && l.IsActive && l.SourceDeletedAt == null
                    && (l.Name.Contains(needle) || (l.CompanyName != null && l.CompanyName.Contains(needle))
                        || (l.Email != null && l.Email.Contains(needle)))));
        }
        var customers = await query.Select(c => new { c.Id, c.Name, c.Status, c.LastContactAt, c.LifetimeRevenue, c.OwnerId,
            }).ToArrayAsync(ct);
        var customerIds = customers.Select(c => c.Id).ToArray();
        var winningCurrencies = await db.SalesDeals.AsNoTracking().Where(d => d.CustomerId != null && customerIds.Contains(d.CustomerId.Value)
            && d.Status == "won" && d.SourceDeletedAt == null).Select(d => new { CustomerId = d.CustomerId!.Value, d.Currency }).ToArrayAsync(ct);
        var currencyByCustomer = winningCurrencies.GroupBy(d => d.CustomerId)
            .ToDictionary(g => g.Key, g => UnambiguousCurrency(g.Select(d => d.Currency)));
        var contacts = await db.SalesLeads.AsNoTracking().Where(l => l.CustomerId != null && customerIds.Contains(l.CustomerId.Value)
            && l.OwnerId != null && ids.Contains(l.OwnerId.Value) && l.IsActive && l.SourceDeletedAt == null)
            .OrderByDescending(l => l.LastContactAt).Select(l => new { CustomerId = l.CustomerId!.Value, l.Name, l.Phone, l.Email, l.LastContactAt }).ToArrayAsync(ct);
        var now = DateTimeOffset.UtcNow;
        var meetings = await (from rel in db.SalesAppointmentRelations.AsNoTracking()
            join a in db.SalesAppointments.AsNoTracking() on rel.AppointmentId equals a.Id
            where customerIds.Contains(rel.TargetId) && rel.TargetType == "customer" && a.StartsAt <= now
                && a.SourceDeletedAt == null && a.IsActive
            select new { rel.TargetId, a.StartsAt, a.Status }).ToArrayAsync(ct);
        meetings = meetings.Where(m => IsRelevantAppointmentStatus(m.Status)).ToArray();
        var upcoming = await (from rel in db.SalesAppointmentRelations.AsNoTracking()
            join a in db.SalesAppointments.AsNoTracking() on rel.AppointmentId equals a.Id
            where customerIds.Contains(rel.TargetId) && rel.TargetType == "customer" && a.StartsAt >= now
                && a.SourceDeletedAt == null && a.IsActive
            select new { rel.TargetId, a.Subject, a.StartsAt, a.Status }).ToArrayAsync(ct);
        upcoming = upcoming.Where(m => IsRelevantAppointmentStatus(m.Status)).ToArray();
        var assigned = await (from a in db.SalesTaskAssignments.AsNoTracking()
            join w in db.SalesWorkItems.AsNoTracking() on a.WorkItemId equals w.Id
            where a.CustomerId != null && customerIds.Contains(a.CustomerId.Value) && w.Status != "completed" && w.Status != "dismissed"
            select new { CustomerId = a.CustomerId!.Value, w.Title, w.DueAt }).ToArrayAsync(ct);
        var links = await db.IntegrationEntityLinks.AsNoTracking().Where(l => customerIds.Contains(l.InternalEntityId)
            && l.InternalEntityType == "customer" && l.ExternalUrl != null && l.SourceDeletedAt == null)
            .OrderByDescending(l => l.LastSeenAt).Select(l => new { l.InternalEntityId, l.ExternalUrl }).ToArrayAsync(ct);
        var linkById = links.GroupBy(x => x.InternalEntityId).ToDictionary(g => g.Key, g => SafeUrl(g.First().ExternalUrl));
        var data = customers.Select(c =>
        {
            var last = Latest(c.LastContactAt is { } contactAt && contactAt <= now ? contactAt : null,
                meetings.Where(m => m.TargetId == c.Id).Select(m => (DateTimeOffset?)m.StartsAt).Max());
            var nextTask = assigned.Where(a => a.CustomerId == c.Id).OrderBy(a => a.DueAt ?? DateTimeOffset.MaxValue).FirstOrDefault();
            var nextAppointment = upcoming.Where(a => a.TargetId == c.Id).OrderBy(a => a.StartsAt).FirstOrDefault();
            var next = nextTask is null ? (Title: nextAppointment?.Subject ?? "Termin", At: (DateTimeOffset?)nextAppointment?.StartsAt)
                : nextAppointment is not null && nextAppointment.StartsAt < (nextTask.DueAt ?? DateTimeOffset.MaxValue)
                    ? (Title: nextAppointment.Subject ?? "Termin", At: (DateTimeOffset?)nextAppointment.StartsAt)
                    : (Title: nextTask.Title, At: nextTask.DueAt);
            var hasNext = nextTask is not null || nextAppointment is not null;
            var contact = contacts.FirstOrDefault(x => x.CustomerId == c.Id);
            return (Row: new PersonalSalesCustomerRow(c.Id, c.Name, c.Status, last, hasNext ? next.Title : null, next.At,
                linkById.GetValueOrDefault(c.Id), currencyByCustomer.GetValueOrDefault(c.Id) is null ? null : c.LifetimeRevenue,
                currencyByCustomer.GetValueOrDefault(c.Id), contact?.Name, contact?.Phone, contact?.Email), HasNext: hasNext);
        }).ToArray();
        if (withoutNextStep) data = data.Where(x => !x.HasNext).ToArray();
        data = data.OrderBy(x => x.Row.LastContactAt.HasValue ? 1 : 0).ThenBy(x => x.Row.LastContactAt).ThenBy(x => x.Row.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
        var p = Math.Max(0, page); var size = Math.Clamp(pageSize, 1, 100);
        return new(p, size, data.Length, data.Count(x => !x.HasNext), ids.Length > 0, scope.Message,
            data.Skip(p * size).Take(size).Select(x => x.Row).ToArray());
    }

    public async Task<PersonalSalesCustomerDetail?> CustomerAsync(ClaimsPrincipal user, Guid id, CancellationToken ct)
    {
        await using var session = await factory.OpenReadOnlyAsync(ct);
        var db = session.Context;
        var scope = await OwnerScopeAsync(db, user, ct);
        var c = await db.SalesCustomers.AsNoTracking().Where(x => x.Id == id && x.OwnerId != null && scope.OwnerIds.Contains(x.OwnerId.Value)
            && x.IsActive && x.SourceDeletedAt == null && db.SalesDeals.Any(d => d.CustomerId == x.Id && d.Status == "won" && d.SourceDeletedAt == null))
            .Select(x => new { x.Id, x.Name, x.Status, x.LastContactAt, x.LifetimeRevenue, x.OwnerId })
            .SingleOrDefaultAsync(ct);
        if (c is null) return null;
        var now = DateTimeOffset.UtcNow;
        var customerCurrencies = await db.SalesDeals.AsNoTracking().Where(d => d.CustomerId == id && d.Status == "won" && d.SourceDeletedAt == null)
            .Select(d => d.Currency).ToArrayAsync(ct);
        var currency = UnambiguousCurrency(customerCurrencies);
        var contactRows = await (from rel in db.SalesAppointmentRelations.AsNoTracking()
            join a in db.SalesAppointments.AsNoTracking() on rel.AppointmentId equals a.Id
            where rel.TargetType == "customer" && rel.TargetId == id && a.StartsAt <= now && a.SourceDeletedAt == null && a.IsActive
            select new { a.Subject, a.Status, a.StartsAt }).ToArrayAsync(ct);
        var contacts = contactRows.Where(a => IsRelevantAppointmentStatus(a.Status)).OrderByDescending(a => a.StartsAt).Take(20)
            .Select(a => new PersonalSalesHistory("Termin", a.Subject ?? "Termin", a.Status, a.StartsAt, null)).ToArray();
        var activities = await (from rel in db.SalesActivityRelations.AsNoTracking()
            join a in db.SalesActivities.AsNoTracking() on rel.ActivityId equals a.Id
            where rel.TargetType == "customer" && rel.TargetId == id && a.SourceDeletedAt == null
            orderby a.OccurredAt descending select new PersonalSalesHistory(a.ActivityType, a.Subject ?? a.ActivityType,
                a.Description, a.OccurredAt, null)).Take(20).ToArrayAsync(ct);
        var external = await db.IntegrationEntityLinks.AsNoTracking().Where(x => x.InternalEntityType == "customer" && x.InternalEntityId == id
            && x.ExternalUrl != null && x.SourceDeletedAt == null).OrderByDescending(x => x.LastSeenAt).Select(x => x.ExternalUrl).FirstOrDefaultAsync(ct);
        var offers = await db.SalesOffers.AsNoTracking().Where(x => x.CustomerId == id && x.IsActive && x.SourceDeletedAt == null
            && !x.Status.ToLower().Contains("accepted") && !x.Status.ToLower().Contains("rejected") && !x.Status.ToLower().Contains("cancelled") && !x.Status.ToLower().Contains("expired"))
            .OrderBy(x => x.ValidUntil).Select(x => new PersonalSalesOpenItem("Angebot", x.Name, x.Status, x.ValidUntil ?? x.SentAt, x.Amount, x.Currency, null)).ToArrayAsync(ct);
        var tasks = await (from a in db.SalesTaskAssignments.AsNoTracking() join w in db.SalesWorkItems.AsNoTracking() on a.WorkItemId equals w.Id
            where a.CustomerId == id && w.Status != "completed" && w.Status != "dismissed"
            orderby w.DueAt select new PersonalSalesOpenItem("Aufgabe", w.Title, w.Status, w.DueAt, null, null, null)).Take(20).ToArrayAsync(ct);
        var history = contacts.Concat(activities).OrderByDescending(x => x.At).Take(20).Select(x => x with { CrmUrl = SafeUrl(external) }).ToArray();
        var last = Latest(c.LastContactAt is { } contactAt && contactAt <= now ? contactAt : null, contacts.Select(x => (DateTimeOffset?)x.At).Max());
        var upcomingRows = await (from rel in db.SalesAppointmentRelations.AsNoTracking()
            join a in db.SalesAppointments.AsNoTracking() on rel.AppointmentId equals a.Id
            where rel.TargetType == "customer" && rel.TargetId == id && a.StartsAt >= now && a.SourceDeletedAt == null && a.IsActive
            select new { a.Subject, a.Status, a.StartsAt }).ToArrayAsync(ct);
        var upcoming = upcomingRows.Where(a => IsRelevantAppointmentStatus(a.Status))
            .Select(a => new PersonalSalesOpenItem("Termin", a.Subject ?? "Termin", a.Status, a.StartsAt, null, null, null)).ToArray();
        var next = tasks.Concat(upcoming).OrderBy(x => x.At ?? DateTimeOffset.MaxValue).FirstOrDefault();
        var contact = await db.SalesLeads.AsNoTracking().Where(l => l.CustomerId == id && l.OwnerId != null && scope.OwnerIds.Contains(l.OwnerId.Value)
            && l.IsActive && l.SourceDeletedAt == null).OrderByDescending(l => l.LastContactAt).Select(l => new { l.Name, l.Phone, l.Email }).FirstOrDefaultAsync(ct);
        var row = new PersonalSalesCustomerRow(c.Id, c.Name, c.Status, last, next?.Title, next?.At, SafeUrl(external), currency is null ? null : c.LifetimeRevenue, currency,
            contact?.Name, contact?.Phone, contact?.Email);
        return new(row, history, tasks.Concat(upcoming).OrderBy(x => x.At ?? DateTimeOffset.MaxValue).Take(20).ToArray());
    }

    public async Task<PersonalSalesPage<PersonalSalesLeadRow>> LeadsAsync(ClaimsPrincipal user, string? search, int page, int pageSize, bool withoutNextStep, CancellationToken ct)
    {
        await using var session = await factory.OpenReadOnlyAsync(ct);
        var db = session.Context; var scope = await OwnerScopeAsync(db, user, ct); var ids = scope.OwnerIds;
        var query = db.SalesLeads.AsNoTracking().Where(l => l.OwnerId != null && ids.Contains(l.OwnerId.Value) && l.IsActive && l.SourceDeletedAt == null);
        if (!string.IsNullOrWhiteSpace(search)) { var needle = search.Trim(); query = query.Where(l => l.Name.Contains(needle) || (l.CompanyName != null && l.CompanyName.Contains(needle)) || (l.Email != null && l.Email.Contains(needle))); }
        var leads = await query.Select(l => new { l.Id, l.Name, l.CompanyName, l.Status, l.Source, l.LastContactAt, l.ResponseDueAt, l.Phone, l.Email }).ToArrayAsync(ct);
        var leadIds = leads.Select(l => l.Id).ToArray();
        var tasks = await (from a in db.SalesTaskAssignments.AsNoTracking() join w in db.SalesWorkItems.AsNoTracking() on a.WorkItemId equals w.Id
            where a.TargetType == "lead" && leadIds.Contains(a.TargetId) && w.Status != "completed" && w.Status != "dismissed"
            select new { a.TargetId, w.Title, w.DueAt }).ToArrayAsync(ct);
        var links = await db.IntegrationEntityLinks.AsNoTracking().Where(l => leadIds.Contains(l.InternalEntityId) && l.InternalEntityType == "lead" && l.ExternalUrl != null && l.SourceDeletedAt == null)
            .OrderByDescending(l => l.LastSeenAt).Select(l => new { l.InternalEntityId, l.ExternalUrl }).ToArrayAsync(ct);
        var linkById = links.GroupBy(x => x.InternalEntityId).ToDictionary(g => g.Key, g => SafeUrl(g.First().ExternalUrl));
        var rows = leads.Select(l => { var next = tasks.Where(t => t.TargetId == l.Id).OrderBy(t => t.DueAt ?? DateTimeOffset.MaxValue).FirstOrDefault(); return new PersonalSalesLeadRow(l.Id, l.Name, l.CompanyName, l.Status, l.Source, l.LastContactAt, l.ResponseDueAt, l.Phone, l.Email, linkById.GetValueOrDefault(l.Id), next?.Title, next?.DueAt); })
            .Where(x => !withoutNextStep || x.NextStep is null).OrderBy(x => x.LastContactAt.HasValue ? 1 : 0).ThenBy(x => x.LastContactAt).ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
        var p = Math.Max(0, page); var size = Math.Clamp(pageSize, 1, 100);
        return new(p, size, rows.Length, rows.Count(x => x.NextStep is null), ids.Length > 0, scope.Message, rows.Skip(p * size).Take(size).ToArray());
    }

    public async Task<PersonalSalesLeadDetail?> LeadAsync(ClaimsPrincipal user, Guid id, CancellationToken ct)
    {
        await using var session = await factory.OpenReadOnlyAsync(ct); var db = session.Context; var scope = await OwnerScopeAsync(db, user, ct);
        var lead = await db.SalesLeads.AsNoTracking().Where(x => x.Id == id && x.OwnerId != null && scope.OwnerIds.Contains(x.OwnerId.Value) && x.IsActive && x.SourceDeletedAt == null)
            .Select(x => new PersonalSalesLeadRow(x.Id,x.Name,x.CompanyName,x.Status,x.Source,x.LastContactAt,x.ResponseDueAt,x.Phone,x.Email,null,null,null)).SingleOrDefaultAsync(ct);
        if (lead is null) return null;
        var link = await db.IntegrationEntityLinks.AsNoTracking().Where(x => x.InternalEntityType == "lead" && x.InternalEntityId == id && x.ExternalUrl != null && x.SourceDeletedAt == null).OrderByDescending(x => x.LastSeenAt).Select(x => x.ExternalUrl).FirstOrDefaultAsync(ct);
        var activities = await (from rel in db.SalesActivityRelations.AsNoTracking()
            join a in db.SalesActivities.AsNoTracking() on rel.ActivityId equals a.Id
            where rel.TargetType == "lead" && rel.TargetId == id && a.SourceDeletedAt == null
            orderby a.OccurredAt descending select new PersonalSalesHistory(a.ActivityType, a.Subject ?? a.ActivityType, a.Description, a.OccurredAt, SafeUrl(link)))
            .Take(20).ToArrayAsync(ct);
        return new(lead with { CrmUrl = SafeUrl(link) }, activities);
    }

    public async Task<object> DayAsync(ClaimsPrincipal user, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow; var day = SalesTaskPlanningService.LocalDay(now);
        var todayStart = new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), Berlin.GetUtcOffset(day.ToDateTime(TimeOnly.MinValue)));
        var tomorrow = new DateTimeOffset(day.AddDays(1).ToDateTime(TimeOnly.MinValue), Berlin.GetUtcOffset(day.AddDays(1).ToDateTime(TimeOnly.MinValue)));
        var tasks = await taskPlanning.MineAsync(user, ct);
        await using var session = await factory.OpenReadOnlyAsync(ct); var db = session.Context; var scope = await OwnerScopeAsync(db, user, ct);
        var active = tasks.Where(t => t.Status is "open" or "scheduled" or "snoozed")
            .Where(t => (!t.AvailableFrom.HasValue || t.AvailableFrom <= now) && (!t.SnoozedUntil.HasValue || t.SnoozedUntil <= now))
            .Where(t => !t.DueAt.HasValue || t.DueAt < tomorrow).ToArray();
        var todayDone = tasks.Where(t => (t.Status == "completed" || t.CrmCompletedAt.HasValue)
            && t.CrmCompletedAt is { } completedAt && completedAt >= todayStart && completedAt < tomorrow).ToArray();
        var allDayTasks = active.Concat(todayDone).DistinctBy(t => t.Id).ToArray();
        var completedIds = todayDone.Select(t => t.Id).ToHashSet();
        var leadIds = allDayTasks.Where(t => t.TargetType == "lead").Select(t => t.TargetId).Distinct().ToArray();
        var sources = await db.SalesLeads.AsNoTracking().Where(l => leadIds.Contains(l.Id)).Select(l => new { l.Id, l.Source, l.CustomerId }).ToArrayAsync(ct);
        var linkedCustomerIds = sources.Where(l => l.CustomerId.HasValue).Select(l => l.CustomerId!.Value).Distinct().ToArray();
        var parentIds = await db.SalesCustomers.AsNoTracking().Where(c => linkedCustomerIds.Contains(c.Id) && c.OwnerId != null && scope.OwnerIds.Contains(c.OwnerId.Value))
            .Select(c => c.Id).ToArrayAsync(ct);
        var ownedCustomerIds = parentIds.ToHashSet();
        var existingCustomers = await db.SalesDeals.AsNoTracking().Where(d => d.CustomerId != null && parentIds.Contains(d.CustomerId.Value) && d.Status == "won" && d.SourceDeletedAt == null)
            .Select(d => d.CustomerId!.Value).Distinct().ToArrayAsync(ct);
        var ruleNames = await db.SalesRuleDefinitions.AsNoTracking().Select(r => new { r.Code, r.Name }).ToDictionaryAsync(r => r.Code, r => r.Name, StringComparer.OrdinalIgnoreCase, ct);
        var classified = allDayTasks.Select(t =>
        {
            var source = sources.SingleOrDefault(x => x.Id == t.TargetId);
            var code = (t.RuleCode ?? "").ToLowerInvariant();
            var inbound = source?.Source?.Contains("inbound", StringComparison.OrdinalIgnoreCase) == true;
            var isNew = t.TargetType == "lead" ? source?.CustomerId is not Guid c || !existingCustomers.Contains(c)
                : t.TargetType == "customer" && !existingCustomers.Contains(t.TargetId);
            var category = inbound ? ("new", "Inbound-Anfragen")
                : code.Contains("r-09") || code.Contains("qualif") ? ("new", "Leads qualifizieren")
                : code.Contains("reactiv") || code.Contains("r-14") ? ("new", "Reaktivierung")
                : code.Contains("cold-call") || code.Contains("kalt") ? ("new", "Kaltakquise")
                : (isNew ? ("new", t.RuleCode ?? "Weitere Aufgaben") : ("follow", t.RuleCode ?? "Weitere Aufgaben"));
            if (code.Contains("r-16") || code.Contains("offer") || code.Contains("follow")) category = ("follow", t.RuleCode ?? t.TaskType);
            else if (!isNew && !inbound && (t.TargetType == "customer" || code.Contains("renewal") || code.Contains("r-06") || code.Contains("r-13"))) category = ("existing", t.RuleCode ?? t.TaskType);
            var overdue = t.DueAt is { } due && due < now;
            var title = inbound ? category.Item2 : ruleNames.GetValueOrDefault(t.RuleCode ?? "", category.Item2);
            var safeTask = source?.CustomerId is Guid customerId && !ownedCustomerIds.Contains(customerId) ? t with { CustomerName = null } : t;
            return new { task = safeTask, group = category.Item1, subgroup = title, isNewCustomer = isNew, overdue };
        }).ToArray();
        var cards = classified.Where(x => !completedIds.Contains(x.task.Id))
            .OrderByDescending(x => x.task.PriorityScore ?? 0).ThenBy(x => x.task.DueAt ?? DateTimeOffset.MaxValue).ThenBy(x => x.task.AssignedOn).ToArray();
        var groupCounts = classified.GroupBy(x => x.group).ToDictionary(g => g.Key, g => g.Count());
        var count = cards.Length + todayDone.Length;
        var done = Math.Min(todayDone.Length, count);
        return new { today = day, timeZone = "Europe/Berlin", ownerMappingAvailable = scope.OwnerIds.Length > 0, message = scope.Message,
            completed = done, total = count, open = cards.Length, progress = count == 0 ? (int?)null : (int)Math.Round(done * 100d / count),
            tasks = cards, completedTasks = todayDone, groupCounts };
    }

    public async Task<Guid?> OwnWorkItemForSnoozeAsync(ClaimsPrincipal user, Guid assignmentId, CancellationToken ct)
    {
        var member = await directory.CurrentMembershipAsync(user, ct); await using var session = await factory.OpenReadOnlyAsync(ct);
        return await session.Context.SalesTaskAssignments.AsNoTracking().Where(a => a.Id == assignmentId && a.MembershipId == member)
            .Select(a => (Guid?)a.WorkItemId).SingleOrDefaultAsync(ct);
    }

    public async Task<PersonalSalesNumbers> NumbersAsync(ClaimsPrincipal user, CancellationToken ct)
    {
        await using var session = await factory.OpenReadOnlyAsync(ct); var db = session.Context; var scope = await OwnerScopeAsync(db, user, ct);
        var now = DateTimeOffset.UtcNow; var localNow = TimeZoneInfo.ConvertTime(now, Berlin); var day = DateOnly.FromDateTime(localNow.DateTime);
        var weekStart = day.AddDays(-(((int)day.DayOfWeek + 6) % 7)); var prevWeekStart = weekStart.AddDays(-7); var monthStart = new DateOnly(day.Year, day.Month, 1);
        var startUtc = new DateTimeOffset(weekStart.ToDateTime(TimeOnly.MinValue), Berlin.GetUtcOffset(weekStart.ToDateTime(TimeOnly.MinValue))).ToUniversalTime();
        var previousUtc = new DateTimeOffset(prevWeekStart.ToDateTime(TimeOnly.MinValue), Berlin.GetUtcOffset(prevWeekStart.ToDateTime(TimeOnly.MinValue))).ToUniversalTime();
        var monthUtc = new DateTimeOffset(monthStart.ToDateTime(TimeOnly.MinValue), Berlin.GetUtcOffset(monthStart.ToDateTime(TimeOnly.MinValue))).ToUniversalTime();
        var nextMonthUtc = new DateTimeOffset(monthStart.AddMonths(1).ToDateTime(TimeOnly.MinValue), Berlin.GetUtcOffset(monthStart.AddMonths(1).ToDateTime(TimeOnly.MinValue))).ToUniversalTime();
        var calls = await db.SalesActivities.AsNoTracking().Where(a => a.OwnerId != null && scope.OwnerIds.Contains(a.OwnerId.Value) && a.SourceDeletedAt == null
            && a.ActivityType.ToLower() == "call"
            && a.OccurredAt >= startUtc && a.OccurredAt < now).ToArrayAsync(ct);
        var priorCalls = await db.SalesActivities.AsNoTracking().Where(a => a.OwnerId != null && scope.OwnerIds.Contains(a.OwnerId.Value) && a.SourceDeletedAt == null
            && a.ActivityType.ToLower() == "call"
            && a.OccurredAt >= previousUtc && a.OccurredAt < startUtc).ToArrayAsync(ct);
        var appointments = await db.SalesAppointments.AsNoTracking().Where(a => a.OwnerId != null && scope.OwnerIds.Contains(a.OwnerId.Value) && a.IsActive && a.SourceDeletedAt == null && a.SourceCreatedAt >= startUtc && a.SourceCreatedAt < now).CountAsync(ct);
        var offers = await db.SalesOffers.AsNoTracking().Where(o => o.OwnerId != null && scope.OwnerIds.Contains(o.OwnerId.Value) && o.IsActive && o.SourceDeletedAt == null).ToArrayAsync(ct);
        var openOffers = offers.Where(o => !OfferClosed(o.Status)).ToArray();
        var periodOffers = offers.Where(o => (o.IssuedAt ?? o.SourceCreatedAt) >= monthUtc && (o.IssuedAt ?? o.SourceCreatedAt) < nextMonthUtc).ToArray();
        var offerIds = periodOffers.Select(o => o.Id).ToArray();
        var withOrders = await db.SalesOrders.AsNoTracking().Where(o => o.OfferId != null && offerIds.Contains(o.OfferId.Value) && o.SourceDeletedAt == null && o.IsActive
            && !new[] { "cancelled", "canceled", "closed" }.Contains(o.Status.ToLower())).Select(o => o.OfferId!.Value).Distinct().CountAsync(ct);
        var won = await db.SalesDeals.AsNoTracking().Where(d => d.OwnerId != null && scope.OwnerIds.Contains(d.OwnerId.Value) && d.IsActive && d.SourceDeletedAt == null
            && d.Status.ToLower() == "won" && ((d.ClosingAt >= monthUtc && d.ClosingAt < nextMonthUtc)
                || (d.ClosingAt == null && d.SourceModifiedAt >= monthUtc && d.SourceModifiedAt < nextMonthUtc))).ToArrayAsync(ct);
        var currencies = won.Select(x => string.IsNullOrWhiteSpace(x.Currency) ? "EUR" : x.Currency!).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var offerCurrencies = openOffers.Select(x => string.IsNullOrWhiteSpace(x.Currency) ? "EUR" : x.Currency!).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var targetRows = await db.SalesTargets.AsNoTracking().Where(t => scope.OwnerIds.Contains(t.OwnerId) && t.TargetPeriodId != null && t.ValidFrom <= day
            && (t.ValidTo == null || t.ValidTo >= day) && db.SalesTargetPeriods.Any(p => p.Id == t.TargetPeriodId && p.PeriodType.ToLower() == "month"
                && p.StartsAt <= day && p.EndsAt >= day)
            && (t.TargetType.ToLower() == "won-deals" || t.TargetType.ToLower() == "deals-won" || t.TargetType.ToLower() == "closures"))
            .Select(t => new { t.OwnerId, t.TargetType, t.TargetValue }).ToArrayAsync(ct);
        var preferredTargetByOwner = targetRows.GroupBy(t => t.OwnerId).ToDictionary(g => g.Key, g => g
            .OrderBy(t => t.TargetType.ToLower() == "won-deals" ? 0 : t.TargetType.ToLower() == "deals-won" ? 1 : 2).First().TargetValue);
        decimal? target = scope.OwnerIds.Length > 0 && scope.OwnerIds.All(preferredTargetByOwner.ContainsKey)
            ? scope.OwnerIds.Sum(id => preferredTargetByOwner[id]) : null;
        var appointmentTargetRows = await db.SalesTargets.AsNoTracking().Where(t => scope.OwnerIds.Contains(t.OwnerId) && t.TargetPeriodId != null && t.ValidFrom <= day
            && (t.ValidTo == null || t.ValidTo >= day) && db.SalesTargetPeriods.Any(p => p.Id == t.TargetPeriodId && (p.PeriodType.ToLower() == "week" || p.PeriodType.ToLower() == "weekly")
                && p.StartsAt <= day && p.EndsAt >= day)
            && (t.TargetType.ToLower() == "appointments" || t.TargetType.ToLower() == "meetings"))
            .Select(t => new { t.OwnerId, t.TargetValue }).ToArrayAsync(ct);
        var appointmentTargetsByOwner = appointmentTargetRows.GroupBy(t => t.OwnerId).ToDictionary(g => g.Key, g => g.Sum(t => t.TargetValue));
        decimal? appointmentTarget = scope.OwnerIds.Length > 0 && scope.OwnerIds.All(appointmentTargetsByOwner.ContainsKey)
            ? scope.OwnerIds.Sum(id => appointmentTargetsByOwner[id]) : null;
        var workCalendar = await db.SalesWorkCalendars.AsNoTracking().Where(c => c.IsDefault && c.IsActive)
            .Select(c => new { c.Id, c.TimeZone }).FirstOrDefaultAsync(ct);
        var remainingDays = 0;
        var elapsedWorkDays = 0; var totalWorkDays = 0;
        if (workCalendar is not null)
        {
            var hours = await db.SalesWorkingHours.AsNoTracking().Where(h => h.CalendarId == workCalendar.Id).ToArrayAsync(ct);
            var holidays = await db.SalesHolidays.AsNoTracking().Where(h => h.CalendarId == workCalendar.Id && h.Date >= monthStart && h.Date < monthStart.AddMonths(1)).ToDictionaryAsync(h => h.Date, ct);
            for (var date = monthStart; date < monthStart.AddMonths(1); date = date.AddDays(1))
            {
                var regular = hours.FirstOrDefault(h => h.DayOfWeek == (int)date.DayOfWeek)?.IsWorkingDay ?? date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);
                var working = holidays.TryGetValue(date, out var holiday) ? holiday.IsWorkingDayOverride : regular;
                if (working) { totalWorkDays++; if (date <= day) elapsedWorkDays++; else remainingDays++; }
            }
        }
        var reached = calls.Count(x => x.CountsAsConversation == true); var previousReached = priorCalls.Count(x => x.CountsAsConversation == true);
        var wonCurrency = currencies.Length == 1 ? currencies[0] : null; var offerCurrency = offerCurrencies.Length == 1 ? offerCurrencies[0] : null;
        int? closureTarget = target is > 0 && target <= int.MaxValue && decimal.Truncate(target.Value) == target.Value
            ? decimal.ToInt32(target.Value) : null;
        var closureTargetReason = closureTarget is not null ? null
            : target is null ? "Kein persönliches Monatsziel für gewonnene Abschlüsse hinterlegt."
            : target <= 0 ? "Das persönliche Monatsziel für gewonnene Abschlüsse ist nicht positiv."
            : target > int.MaxValue ? "Das persönliche Monatsziel liegt außerhalb des darstellbaren Bereichs."
            : "Das persönliche Monatsziel muss eine ganze Anzahl Abschlüsse sein.";
        var remaining = Math.Max(0, (closureTarget ?? 0) - won.Length);
        var achievement = closureTarget is > 0 ? decimal.Round(won.Length * 100m / closureTarget.Value, 1) : (decimal?)null;
        var targetToday = totalWorkDays == 0 ? (decimal?)null : decimal.Round(elapsedWorkDays * 100m / totalWorkDays, 1);
        var pace = achievement.HasValue && targetToday.HasValue ? achievement.Value - targetToday.Value : (decimal?)null;
        return new(now, "Europe/Berlin", await db.IntegrationSyncRuns.AsNoTracking().Where(r => r.FinishedAt != null).MaxAsync(r => (DateTimeOffset?)r.FinishedAt, ct),
            calls.Length, reached, calls.Length == 0 ? null : decimal.Round(reached * 100m / calls.Length, 0), priorCalls.Length, previousReached, appointments,
            appointmentTarget, appointmentTarget is null ? "Kein persönliches Wochenziel für neu vereinbarte Termine hinterlegt." : null, openOffers.Length,
            offerCurrencies.Length == 1 ? openOffers.Sum(x => x.Amount ?? 0m) : null, offerCurrency,
            won.Length, currencies.Length == 1 ? won.Sum(x => x.Amount ?? 0m) : null, wonCurrency,
            periodOffers.Length == 0 ? null : decimal.Round(withOrders * 100m / periodOffers.Length, 0), periodOffers.Length, withOrders,
            closureTarget, closureTargetReason,
            pace, achievement, targetToday, remaining, remainingDays,
            null,
            null, "Eine persönliche Termin-zu-Abschluss-Quote ist nicht hinterlegt.");
    }

    private static bool OfferClosed(string? status) => new[] { "accepted", "approved", "rejected", "declined", "cancelled", "expired", "angenommen", "abgelehnt" }
        .Any(value => status?.Contains(value, StringComparison.OrdinalIgnoreCase) == true);
    internal static bool IsRelevantAppointmentStatus(string? status)
    {
        var value = status?.Trim().ToLowerInvariant() ?? "";
        return !(value.Contains("cancel") || value.Contains("absag") || value.Contains("abgesag") || value.Contains("resched") || value.Contains("verschob")
            || value.Contains("no-show") || value.Contains("noshow") || value.Contains("nicht stattgefunden")
            || value.Contains("nicht erschienen") || value.Contains("not held") || value.Contains("ausgefallen"));
    }
    internal static string? UnambiguousCurrency(IEnumerable<string?> values)
    {
        var currencies = values.Select(value => string.IsNullOrWhiteSpace(value) ? "EUR" : value.Trim().ToUpperInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        return currencies.Length == 1 ? currencies[0] : null;
    }
    private static string? SafeUrl(string? value) => Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps ? value : null;
    private static DateTimeOffset? Latest(DateTimeOffset? left, DateTimeOffset? right) => left is null ? right : right is null ? left : left > right ? left : right;
}

public static class PersonalSalesWorkspaceEndpoints
{
    public static void MapPersonalSalesWorkspaceEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/me").RequireAuthorization("sales-access");
        group.AddEndpointFilter(async (invocation, next) =>
        {
            try { return await next(invocation); }
            catch (UnauthorizedAccessException) { return Results.Forbid(); }
            catch (KeyNotFoundException) { return Results.NotFound(); }
            catch (TeamDirectoryUnavailableException) { return Results.Json(new { message = "Benutzerverzeichnis derzeit nicht erreichbar." }, statusCode: StatusCodes.Status503ServiceUnavailable); }
        });
        group.MapGet("/day", async (ClaimsPrincipal user, PersonalSalesWorkspaceService service, CancellationToken ct) => Results.Ok(await service.DayAsync(user, ct)));
        group.MapGet("/week", async (ClaimsPrincipal user, SalesWeekService service, CancellationToken ct) =>
            Results.Ok(await service.ReadAsync(user, teamView: false, teamId: null, ct)));
        group.MapGet("/team-week", async (ClaimsPrincipal user, Guid? teamId, SalesWeekService service, CancellationToken ct) =>
            Results.Ok(await service.ReadAsync(user, teamView: true, teamId, ct)));
        group.MapGet("/customers", async (ClaimsPrincipal user, string? search, int? page, int? pageSize, bool? withoutNextStep, PersonalSalesWorkspaceService service, CancellationToken ct) =>
            Results.Ok(await service.CustomersAsync(user, search, page ?? 0, pageSize ?? 25, withoutNextStep ?? false, ct)));
        group.MapGet("/customers/{id:guid}", async (Guid id, ClaimsPrincipal user, PersonalSalesWorkspaceService service, CancellationToken ct) =>
            await service.CustomerAsync(user, id, ct) is { } row ? Results.Ok(row) : Results.NotFound());
        group.MapGet("/leads", async (ClaimsPrincipal user, string? search, int? page, int? pageSize, bool? withoutNextStep, PersonalSalesWorkspaceService service, CancellationToken ct) =>
            Results.Ok(await service.LeadsAsync(user, search, page ?? 0, pageSize ?? 25, withoutNextStep ?? false, ct)));
        group.MapGet("/leads/{id:guid}", async (Guid id, ClaimsPrincipal user, PersonalSalesWorkspaceService service, CancellationToken ct) =>
            await service.LeadAsync(user, id, ct) is { } row ? Results.Ok(row) : Results.NotFound());
        group.MapGet("/numbers", async (ClaimsPrincipal user, PersonalSalesWorkspaceService service, CancellationToken ct) => Results.Ok(await service.NumbersAsync(user, ct)));
        group.MapPost("/day/{assignmentId:guid}/snooze", async (Guid assignmentId, ClaimsPrincipal user, PersonalSalesWorkspaceService service, WorklistService worklist, CancellationToken ct) =>
        {
            var id = await service.OwnWorkItemForSnoozeAsync(user, assignmentId, ct);
            if (id is null) return Results.NotFound();
            var result = await worklist.SnoozeAsync(id.Value, new SnoozeWorklistItemRequest(Tomorrow: true), user, ct);
            return result is null ? Results.Forbid() : Results.Ok(new { snoozedUntil = result.DueAt });
        });
    }
}

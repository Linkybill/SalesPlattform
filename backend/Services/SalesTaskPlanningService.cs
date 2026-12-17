using System.Security.Claims;
using System.Text.Json;
using IdentityPlatform.Shared.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SalesPlattform.Backend.Authorization;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Integrations.Abstractions;

namespace SalesPlattform.Backend.Services;

public sealed record DailyTaskGoal(string TaskType, int DailyTarget);
public sealed record SalesTaskGoalConfiguration(DailyTaskGoal[] Goals, string[] Industries);
public sealed record SaveSalesTaskPlan(string Name, DailyTaskGoal[]? Goals, string[]? Industries,
    Guid? ProfileId, DateOnly? StartsOn, DateOnly? EndsOn, Guid? Revision = null, Guid[]? RoleIds = null);
public sealed record SalesTaskPlanDto(Guid Id, Guid? MembershipId, string Name, DateOnly? StartsOn, DateOnly? EndsOn,
    SalesTaskGoalConfiguration Configuration, DateTimeOffset? DeactivatedAt, Guid Revision, Guid[]? RoleIds = null);
public sealed class SalesTaskPlanConflictException : Exception
{
    public SalesTaskPlanConflictException(string message) : base(message) { }
}
public sealed record AssignedSalesTask(Guid Id, string TaskType, string Title, string? Industry, DateOnly AssignedOn,
    string? CrmUrl, string? CrmTaskUrl, string? CrmStatus, DateTimeOffset? CrmCompletedAt)
{
    public string? RuleCode { get; init; }
    public bool IsRepresentation { get; init; }
    public string? TargetName { get; init; }
    public string? TargetType { get; init; }
    public Guid TargetId { get; init; }
    public string? CustomerName { get; init; }
    public string? Phone { get; init; }
    public string? Email { get; init; }
    public string? OwnerName { get; init; }
    public DateTimeOffset? DueAt { get; init; }
    public DateTimeOffset? AvailableFrom { get; init; }
    public DateTimeOffset? SnoozedUntil { get; init; }
    public decimal? PriorityScore { get; init; }
    public string? Description { get; init; }
    public string? Status { get; init; }
    public bool CanGiveFeedback { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public Guid WorkItemId { get; init; }
}

public sealed partial class SalesTaskPlanningService(PlatformTenantDbContextFactory<SalesPlattformDbContext> factory,
    SalesTeamDirectory directory, TenantAdminAccessService authorization, OwnerMappingService ownerMappings)
{
    private static readonly TimeZoneInfo PlanningTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");
    private static readonly HashSet<string> ExcludedLeadStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "blocked", "disqualified", "not interested", "unqualified", "junk lead", "do not contact",
        "gesperrt", "disqualifiziert", "nicht qualifiziert", "kein interesse", "nicht interessiert",
        "nicht erreichbar", "nicht kontaktieren"
    };

    internal static DateOnly LocalDay(DateTimeOffset now) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, PlanningTimeZone).DateTime);

    private async Task<SalesTeamUser[]> RequireAdminAsync(ClaimsPrincipal user, CancellationToken ct)
    {
        if (!await authorization.IsCurrentTenantAdminAsync(user, ct)) throw new UnauthorizedAccessException();
        return await directory.GetAsync(user, ct);
    }

    public async Task<object> ListAsync(ClaimsPrincipal user, CancellationToken ct)
    {
        var employees = await RequireAdminAsync(user, ct);
        await using var session = await factory.OpenReadOnlyAsync(ct);
        var plans = await session.Context.SalesTaskGoalPlans.AsNoTracking().Include(p => p.Roles).OrderByDescending(p => p.StartsOn).ToArrayAsync(ct);
        var currentIds = employees.Select(e => e.Id).ToHashSet();
        var roles = await session.Context.SalesTaskEmployeeRoles.AsNoTracking().Include(r => r.Role).ToArrayAsync(ct);
        var effective = await RecipientsAsync(session.Context, LocalDay(DateTimeOffset.UtcNow), ct);
        return new { employees = employees.Select(e => new { e.Id, e.Email, role = roles.SingleOrDefault(r => r.MembershipId == e.Id)?.Role?.Name, roleId = roles.SingleOrDefault(r => r.MembershipId == e.Id)?.RoleId,
            effective = effective.Where(r => r.Member == e.Id).Select(r => new { r.Plan, r.Configuration, r.Inherited }) }), plans = plans.Where(p => p.MembershipId is null || currentIds.Contains(p.MembershipId.Value)).Select(Describe) };
    }

    public async Task<SalesTaskPlanDto> SaveAsync(Guid? memberId, SaveSalesTaskPlan input, ClaimsPrincipal user, CancellationToken ct, Guid? periodId = null)
    {
        var employees = await RequireAdminAsync(user, ct);
        if (memberId is { } member && !employees.Any(e => e.Id == member)) throw new KeyNotFoundException();
        await using var session = await factory.OpenAsync(ct);
        var db = session.Context;
        await using var transaction = await LockAsync(db, ct);
        var result = await SaveToDatabaseAsync(db, memberId, periodId, input, employees, LocalDay(DateTimeOffset.UtcNow), ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return result;
    }

    public static async Task<SalesTaskPlanDto> SaveToDatabaseAsync(SalesPlattformDbContext db, Guid? memberId, Guid? periodId,
        SaveSalesTaskPlan input, IReadOnlyCollection<SalesTeamUser> employees, DateOnly today, CancellationToken ct)
    {
        if (memberId is not null && input.RoleIds is { Length: > 0 }) throw new ArgumentException("Persönliche Ziele haben keine Rollenauswahl.");
        if (memberId is not null && (input.StartsOn is not null || input.EndsOn is not null || periodId is not null))
            throw new ArgumentException("Persönliche Ziele haben keinen Zeitraum.");
        var period = periodId is Guid id ? await FindPeriodAsync(db, id, ct) : null;
        if (period is not null)
        {
            RequireEditablePeriod(period, today);
            if (period.Revision != input.Revision)
                throw new SalesTaskPlanConflictException("Das Zeitraumziel wurde inzwischen geändert. Bitte lade die Übersicht neu.");
        }
        if (memberId is null)
        {
            if (input.RoleIds is not { Length: > 0 } || input.RoleIds.Length > 100 || input.RoleIds.Distinct().Count() != input.RoleIds.Length)
                throw new ArgumentException("Bitte mindestens eine unterschiedliche Aufgabenrolle für das Zeitraumziel auswählen.");
            foreach (var roleId in input.RoleIds) await SalesTaskRoleCatalog.RequireRoleAsync(db, roleId, ct);
            var invalidStart = period?.StartsOn is DateOnly previousStart && previousStart < today
                ? input.StartsOn != previousStart : input.StartsOn < today;
            if (input.StartsOn is null || input.EndsOn is null || input.EndsOn < today || input.EndsOn < input.StartsOn
                || invalidStart)
                throw new ArgumentException("Bitte einen gültigen Zeitraum wählen. Ein vergangener Starttermin bleibt erhalten.");
            if (await db.SalesTaskGoalPlans.AnyAsync(p => (periodId == null || p.Id != periodId) && p.MembershipId == null && p.DeactivatedAt == null
                && p.StartsOn <= input.EndsOn && p.EndsOn >= input.StartsOn
                && (!p.Roles.Any() || p.Roles.Any(r => input.RoleIds.Contains(r.RoleId))), ct))
                throw new ArgumentException("Für mindestens eine ausgewählte Rolle gibt es in diesem Zeitraum bereits ein Zeitraumziel.");
        }

        var name = input.Name?.Trim();
        var goals = input.Goals;
        var industries = input.Industries;
        if (input.ProfileId is Guid profileId)
        {
            var profile = await db.TaskGoalProfiles.AsNoTracking().Include(p => p.Items).SingleOrDefaultAsync(p => p.Id == profileId, ct)
                ?? throw new KeyNotFoundException();
            name = string.IsNullOrWhiteSpace(name) ? profile.Name : name;
            var allowed = (await TaskRuleGoals.OptionsAsync(db, ct)).Select(r => r.Key).ToHashSet();
            goals = profile.Items.Where(i => allowed.Contains(TaskRuleGoals.Code(i.TaskType))).Select(i => new DailyTaskGoal(i.TaskType, i.DailyTarget)).ToArray();
            industries = profile.Industries;
        }
        if (string.IsNullOrWhiteSpace(name) || name.Length > 200) throw new ArgumentException("Bitte einen Namen mit 1 bis 200 Zeichen eingeben.");
        goals = await TaskRuleGoals.ValidateAsync(db, goals, ct);

        var configuration = new SalesTaskGoalConfiguration(goals, TaskGoalProfileService.NormalizeIndustries(industries));
        var plan = period;
        if (memberId is not null)
            plan = await db.SalesTaskGoalPlans.SingleOrDefaultAsync(p => p.MembershipId == memberId, ct);
        if (plan is null)
        {
            plan = new SalesTaskGoalPlan { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, MembershipId = memberId,
                Name = name, Configuration = "",
                Audience = [] };
            db.SalesTaskGoalPlans.Add(plan);
        }
        if (memberId is null)
        {
            var roleIds = input.RoleIds!;
            foreach (var removed in plan.Roles.Where(r => !roleIds.Contains(r.RoleId)).ToArray())
            { plan.Roles.Remove(removed); db.SalesTaskPlanRoles.Remove(removed); }
            foreach (var roleId in roleIds.Where(id => !plan.Roles.Any(r => r.RoleId == id)))
                plan.Roles.Add(new SalesTaskPlanRole { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, PlanId = plan.Id, RoleId = roleId });
            plan.Audience = [];
        }
        plan.Name = name;
        plan.StartsOn = input.StartsOn;
        plan.EndsOn = input.EndsOn;
        plan.Configuration = JsonSerializer.Serialize(configuration);
        plan.Revision = Guid.NewGuid();
        await db.SaveChangesAsync(ct);
        return Describe(plan);
    }

    public async Task<SalesTaskPlanDto> DeactivatePeriodAsync(Guid id, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!await authorization.IsCurrentTenantAdminAsync(user, ct)) throw new UnauthorizedAccessException();
        await using var session = await factory.OpenAsync(ct);
        var db = session.Context;
        await using var transaction = await LockAsync(db, ct);
        var result = await DeactivatePeriodInDatabaseAsync(db, id, DateTimeOffset.UtcNow, ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return result;
    }

    public static async Task<SalesTaskPlanDto> DeactivatePeriodInDatabaseAsync(SalesPlattformDbContext db, Guid id, DateTimeOffset now, CancellationToken ct)
    {
        var period = await FindPeriodAsync(db, id, ct);
        if (period.DeactivatedAt is null)
        {
            RequireEditablePeriod(period, LocalDay(now));
            period.DeactivatedAt = now;
            period.Revision = Guid.NewGuid();
            await db.SaveChangesAsync(ct);
        }
        return Describe(period);
    }

    private static async Task<SalesTaskGoalPlan> FindPeriodAsync(SalesPlattformDbContext db, Guid id, CancellationToken ct)
        => await db.SalesTaskGoalPlans.Include(p => p.Roles).SingleOrDefaultAsync(p => p.Id == id && p.MembershipId == null, ct)
            ?? throw new KeyNotFoundException();

    private static void RequireEditablePeriod(SalesTaskGoalPlan period, DateOnly today)
    {
        if (period.DeactivatedAt is not null || period.EndsOn < today)
            throw new SalesTaskPlanConflictException("Dieses Zeitraumziel ist bereits abgelaufen oder deaktiviert.");
    }

    public async Task<AssignedSalesTask[]> MineAsync(ClaimsPrincipal user, CancellationToken ct)
    {
        var member = await directory.CurrentMembershipAsync(user, ct);
        await using var session = await factory.OpenReadOnlyAsync(ct);
        var db = session.Context;
        var todayStart = TimeZoneInfo.ConvertTimeToUtc(
            LocalDay(DateTimeOffset.UtcNow).ToDateTime(TimeOnly.MinValue), PlanningTimeZone);
        var completedSince = new DateTimeOffset(todayStart);
        var representativeOwners = (await ownerMappings.RoutingAsync(db.CurrentTenantId, ct))
            .GroupBy(m => m.OwnerId).Where(g => g.Count() == 1).Select(g => g.Single())
            .Where(m => m.MembershipId == member && m.Role == "representative").Select(m => m.OwnerId).Distinct().ToArray();
        var assignments = await (from a in db.SalesTaskAssignments.AsNoTracking()
                      join w in db.SalesWorkItems.AsNoTracking() on a.WorkItemId equals w.Id
                      where (a.MembershipId == member || (a.AssignmentIssue == null && a.CustomerId != null && a.CrmCompletedAt == null
                          && db.SalesCustomers.Any(c => c.Id == a.CustomerId && c.IsActive && c.SourceDeletedAt == null
                              && c.OwnerId != null && representativeOwners.Contains(c.OwnerId.Value)
                              && db.SalesOwners.Any(o => o.Id == c.OwnerId && o.IsActive && o.SourceDeletedAt == null))))
                          && (w.Origin == "rule" && w.CompletedAt >= completedSince
                          || a.CrmCompletedAt >= completedSince
                          || (a.CrmCompletedAt == null && (w.Status == "open" || w.Status == "scheduled" || w.Status == "snoozed")))
                      orderby a.AssignedOn descending, a.TaskType, a.Title
                      select a).ToArrayAsync(ct);
        var targetIds = assignments.Select(a => a.TargetId).Distinct().ToArray();
        var links = await db.IntegrationEntityLinks.AsNoTracking()
            .Where(l => targetIds.Contains(l.InternalEntityId) && l.ExternalUrl != null && l.SourceDeletedAt == null)
            .OrderByDescending(l => l.LastSeenAt).ToArrayAsync(ct);
        var urls = links.Where(l => Uri.TryCreate(l.ExternalUrl, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps)
            .GroupBy(l => (l.InternalEntityType, l.InternalEntityId)).ToDictionary(l => l.Key, l => l.First().ExternalUrl);
        var workIds = assignments.Select(a => a.WorkItemId).ToArray();
        var works = await db.SalesWorkItems.AsNoTracking().Include(w => w.Owner).Where(w => workIds.Contains(w.Id))
            .ToDictionaryAsync(w => w.Id, ct);
        var leads = await db.SalesLeads.AsNoTracking().Where(x => targetIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        var deals = await db.SalesDeals.AsNoTracking().Where(x => targetIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        var contracts = await db.SalesContracts.AsNoTracking().Where(x => targetIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        var customerIds = leads.Values.Select(x => x.CustomerId).Concat(deals.Values.Select(x => x.CustomerId))
            .Concat(contracts.Values.Select(x => (Guid?)x.CustomerId)).Where(x => x.HasValue).Select(x => x!.Value)
            .Concat(targetIds).Distinct().ToArray();
        var customers = await db.SalesCustomers.AsNoTracking().Where(x => customerIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        var taskLinks = await (from link in db.IntegrationEntityLinks.AsNoTracking()
                               join activity in db.SalesActivities.AsNoTracking() on link.InternalEntityId equals activity.Id
                               where link.WorkItemId.HasValue && workIds.Contains(link.WorkItemId.Value)
                                   && link.EntityType == CrmEntityTypes.Activity && activity.ActivityType == "task"
                                   && link.SourceDeletedAt == null && activity.SourceDeletedAt == null
                               orderby link.LastSeenAt descending
                               select new { link.WorkItemId, link.ExternalUrl, activity.Result }).ToArrayAsync(ct);
        var crmTasks = taskLinks.GroupBy(link => link.WorkItemId!.Value).ToDictionary(group => group.Key, group => group.First());
        return assignments.Select(a => new AssignedSalesTask(a.Id, a.TaskType, a.Title, a.Industry, a.AssignedOn,
            urls.GetValueOrDefault((a.TargetType, a.TargetId)),
            crmTasks.TryGetValue(a.WorkItemId, out var crmTask) && Uri.TryCreate(crmTask.ExternalUrl, UriKind.Absolute, out var uri)
                && uri.Scheme == Uri.UriSchemeHttps ? crmTask.ExternalUrl : null,
            works.GetValueOrDefault(a.WorkItemId)?.Origin == "rule" ? null : crmTask?.Result,
            works.GetValueOrDefault(a.WorkItemId)?.Origin == "rule" ? works[a.WorkItemId].CompletedAt : a.CrmCompletedAt) { WorkItemId = a.WorkItemId, IsRepresentation = a.MembershipId != member,
                RuleCode = AssignmentRuleCode(a, works.GetValueOrDefault(a.WorkItemId)?.SourceRuleCode),
                TargetType = a.TargetType,
                TargetId = a.TargetId,
                TargetName = a.TargetType switch {
                    "customer" => customers.GetValueOrDefault(a.TargetId)?.Name,
                    "lead" => leads.GetValueOrDefault(a.TargetId)?.Name,
                    "deal" => deals.GetValueOrDefault(a.TargetId)?.Name,
                    "contract" => contracts.GetValueOrDefault(a.TargetId)?.ContractNumber,
                    _ => null },
                CustomerName = customers.GetValueOrDefault(a.TargetType == "customer" ? a.TargetId
                    : leads.GetValueOrDefault(a.TargetId)?.CustomerId ?? deals.GetValueOrDefault(a.TargetId)?.CustomerId
                    ?? contracts.GetValueOrDefault(a.TargetId)?.CustomerId ?? Guid.Empty)?.Name,
                Phone = leads.GetValueOrDefault(a.TargetId)?.Phone,
                Email = leads.GetValueOrDefault(a.TargetId)?.Email,
                DueAt = works.GetValueOrDefault(a.WorkItemId)?.DueAt,
                AvailableFrom = works.GetValueOrDefault(a.WorkItemId)?.AvailableFrom,
                SnoozedUntil = works.GetValueOrDefault(a.WorkItemId)?.SnoozedUntil,
                PriorityScore = works.GetValueOrDefault(a.WorkItemId)?.PriorityScore,
                OwnerName = works.GetValueOrDefault(a.WorkItemId)?.Owner?.DisplayName,
                Description = works.GetValueOrDefault(a.WorkItemId)?.Reason,
                Status = works.GetValueOrDefault(a.WorkItemId)?.Status,
                CanGiveFeedback = a.MembershipId == member && works.GetValueOrDefault(a.WorkItemId) is { Origin: not "rule", Status: "open" or "scheduled" or "snoozed" }
            }).ToArray();
    }

    public static string AssignmentRuleCode(SalesTaskAssignment assignment, string? sourceRule)
        => assignment.RuleScope == "crm" ? CrmImportedTaskService.NavigationCode : assignment.RuleCode ?? (sourceRule?.StartsWith("USR-", StringComparison.Ordinal) == true ? sourceRule
            : TaskRuleGoals.Code(assignment.TaskType) is var historicalCode && historicalCode != assignment.TaskType ? historicalCode : null)
            ?? $"legacy:{assignment.TaskType}";

    public async Task<object> MineOverviewAsync(ClaimsPrincipal user, CancellationToken ct)
    {
        var tasks = await MineAsync(user, ct);
        var member = await directory.CurrentMembershipAsync(user, ct);
        await using var session = await factory.OpenReadOnlyAsync(ct);
        var definitions = await session.Context.SalesRuleDefinitions.AsNoTracking()
            .Where(r => r.AutomationMode == TaskRuleEngine.Mode).ToArrayAsync(ct);
        var today = LocalDay(DateTimeOffset.UtcNow);
        var recipients = await RecipientsAsync(session.Context, today, ct);
        var codes = recipients.Where(r => r.Member == member).SelectMany(r => r.Configuration.Goals)
            .Where(g => g.DailyTarget > 0).Select(g => g.TaskType).ToHashSet();
        return new { tasks, rules = BuildMyRuleNavigation(tasks, definitions, codes) };
    }

    public sealed record MyTaskRule(string Code, string Title, string? Description, int Count);
    public static MyTaskRule[] BuildMyRuleNavigation(AssignedSalesTask[] tasks, SalesRuleDefinition[] definitions, IReadOnlySet<string>? applicableRules = null)
    {
        var counts = tasks.GroupBy(t => t.RuleCode ?? "legacy:unknown").ToDictionary(g => g.Key, g => g.Count());
        var known = definitions.ToDictionary(r => r.Code);
        var codes = definitions.Where(r => (r.IsEnabled && (applicableRules is null || applicableRules.Contains(r.Code))) || counts.ContainsKey(r.Code)).Select(r => r.Code)
            .Concat(counts.Keys).Distinct();
        return codes.Select(code => {
            var rule = known.GetValueOrDefault(code);
            if (code == CrmImportedTaskService.NavigationCode) return new MyTaskRule(code, "Aufgaben ohne Regelbezug (aus CRM)", "Zuständigkeit aus dem CRM, übernommen über die Benutzerzuordnung. Keine mengenbasierte Verteilung.", counts.GetValueOrDefault(code));
            return new MyTaskRule(code, rule?.Name ?? "Bisherige Aufgaben ohne verfügbare Regel",
                rule?.Description, counts.GetValueOrDefault(code));
        }).OrderBy(r => r.Title).ThenBy(r => r.Code).ToArray();
    }

    public async Task<int> DistributeAsync(DateTimeOffset now, CancellationToken ct)
    {
        await using var session = await factory.OpenAsync(ct);
        var db = session.Context;
        await using var transaction = await LockAsync(db, ct);
        await CustomerOwnershipService.ReconcileAsync(db, await ownerMappings.RoutingAsync(db.CurrentTenantId, ct), now, ct);
        var result = await DistributeToDatabaseAsync(db, now, ct);
        await CustomerOwnershipService.ReconcileAsync(db, await ownerMappings.RoutingAsync(db.CurrentTenantId, ct), now, ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return result;
    }

    internal static async Task<IDbContextTransaction?> LockAsync(SalesPlattformDbContext db, CancellationToken ct)
    {
        if (!db.Database.IsNpgsql()) return null;
        var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var key = $"sales-task-planning:{db.CurrentTenantId:D}";
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))", ct);
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    private static SalesTaskPlanDto Describe(SalesTaskGoalPlan p)
    {
        var config = JsonSerializer.Deserialize<SalesTaskGoalConfiguration>(p.Configuration)!;
        return new(p.Id, p.MembershipId, p.Name, p.StartsOn, p.EndsOn,
            config with { Goals = TaskRuleGoals.Normalize(config.Goals) }, p.DeactivatedAt, p.Revision, p.Roles.Select(r => r.RoleId).ToArray());
    }

    private sealed record Recipient(Guid Member, Guid Plan, SalesTaskGoalConfiguration Configuration, bool Inherited = false, bool Priority = false);
    private sealed record Candidate(SalesWorkItem Work, string TargetType, Guid TargetId, string TaskType, string? Industry, string? RuleCode);

    private static bool MatchesIndustry(string[] industries, string? industry) =>
        industries.Length == 0 || industries.Contains(industry?.Trim(), StringComparer.OrdinalIgnoreCase);

    public static async Task<int> DistributeToDatabaseAsync(SalesPlattformDbContext db, DateTimeOffset now, CancellationToken ct)
    {
        // Phase 1: create the pool from all active CRM filters, independently of plans.
        await TaskRuleEngine.MaterializeAsync(db, now, ct);
        // Phase 2: route customer work directly and distribute acquisition work by quantities.
        var careAdded = await GenerateCustomerTasksAsync(db, now, ct);
        var today = LocalDay(now);
        await ApplyPriorityPeriodsAsync(db, now, ct);
        var recipients = await RecipientsAsync(db, today, ct);
        if (recipients.Length == 0) return careAdded;

        // A cap applies to a member/filter, never to the source plan. Switching plans
        // or matching additional profiles must not create another allowance.
        var previous = await (from a in db.SalesTaskAssignments.AsNoTracking()
                              join w in db.SalesWorkItems.AsNoTracking() on a.WorkItemId equals w.Id
                              where a.MembershipId != null && a.RuleScope != "crm"
                                  && (a.AssignedOn == today || ((w.Origin == "rule" || a.CrmCompletedAt == null)
                                      && (w.Status == "open" || w.Status == "scheduled" || w.Status == "snoozed")))
                              select new { Assignment = a, w.SourceRuleCode,
                                  Open = (w.Origin == "rule" || a.CrmCompletedAt == null)
                                      && (w.Status == "open" || w.Status == "scheduled" || w.Status == "snoozed") }).ToArrayAsync(ct);
        var counts = previous.GroupBy(x => (Member: x.Assignment.MembershipId!.Value,
                Rule: AssignmentRuleCode(x.Assignment, x.SourceRuleCode)))
            .ToDictionary(g => g.Key, g => (Today: g.Count(x => x.Assignment.AssignedOn == today), Open: g.Count(x => x.Open)));
        var limits = recipients.SelectMany(r => r.Configuration.Goals.Select(g => new { Recipient = r, Goal = g }))
            .GroupBy(x => (x.Recipient.Member, Rule: x.Goal.TaskType))
            .ToDictionary(g => g.Key, g => (Cap: g.Min(x => x.Goal.DailyTarget),
                Sources: g.Select(x => x.Recipient).OrderBy(r => r.Plan).ToArray()));
        int Remaining(Guid member, string code)
        {
            var count = counts.GetValueOrDefault((member, code));
            return limits[(member, code)].Cap - Math.Max(count.Today, count.Open);
        }
        var enabled = await db.SalesRuleDefinitions.AsNoTracking().Where(r => r.AutomationMode == TaskRuleEngine.Mode && r.IsEnabled).ToArrayAsync(ct);
        var rules = enabled.Where(rule => TaskRuleEngine.Read(rule).Scope == "acquisition"
                && !TaskRuleEngine.RoutesDirectlyToOwner(TaskRuleEngine.Read(rule).Source)
                && limits.Keys.Any(k => k.Rule == rule.Code && Remaining(k.Member, k.Rule) > 0))
            .OrderByDescending(r => TaskRuleEngine.Read(r).Priority).ThenBy(r => r.Id).ToArray();
        var candidates = await CandidatesAsync(db, now, ct, allowedRules: rules.Select(r => r.Code).ToHashSet());
        var added = careAdded;
        foreach (var rule in rules)
        {
            foreach (var candidate in candidates.Where(c => c.RuleCode == rule.Code))
            {
                // Prefer the least utilized eligible member; update counts immediately
                // so fairness and both limits also hold within this batch.
                var eligible = limits.Where(l => l.Key.Rule == rule.Code && Remaining(l.Key.Member, rule.Code) > 0)
                    .Select(l => new { Member = l.Key.Member, l.Value.Cap,
                        Source = l.Value.Sources.FirstOrDefault(r => MatchesIndustry(r.Configuration.Industries, candidate.Industry)),
                        Count = counts.GetValueOrDefault(l.Key), Priority = l.Value.Sources.Any(r => r.Priority) })
                    .Where(x => x.Source is not null)
                    .OrderByDescending(x => x.Priority).ThenBy(x => (double)Math.Max(x.Count.Today, x.Count.Open) / x.Cap)
                    .ThenBy(x => x.Count.Today).ThenBy(x => x.Member).FirstOrDefault();
                if (eligible is null) continue;
                db.SalesTaskAssignments.Add(new SalesTaskAssignment
                {
                    Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, MembershipId = eligible.Member, PlanId = eligible.Source!.Plan,
                    WorkItemId = candidate.Work.Id, TargetType = candidate.TargetType, TargetId = candidate.TargetId,
                    TaskType = candidate.TaskType, Title = candidate.Work.Title, Industry = candidate.Industry, AssignedOn = today,
                    RuleCode = candidate.RuleCode, RuleScope = "acquisition"
                });
                counts[(eligible.Member, rule.Code)] = (eligible.Count.Today + 1, eligible.Count.Open + 1);
                added++;
            }
        }
        await db.SaveChangesAsync(ct);
        return added;
    }

    internal static async Task<int> GenerateCustomerTasksAsync(SalesPlattformDbContext db, DateTimeOffset now, CancellationToken ct)
    {
        var definitions = await db.SalesRuleDefinitions.AsNoTracking().Where(r => r.AutomationMode == TaskRuleEngine.Mode && r.IsEnabled).ToArrayAsync(ct);
        var codes = definitions.Where(r => TaskRuleEngine.Read(r).Scope == "customer").Select(r => r.Code).ToHashSet();
        var candidates = await CandidatesAsync(db, now, ct, allowedRules: codes);
        var today = LocalDay(now);
        var workIds = new HashSet<Guid>();
        var added = 0;
        foreach (var c in candidates)
        {
            if (!workIds.Add(c.Work.Id)) continue;
            db.SalesTaskAssignments.Add(new SalesTaskAssignment { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId,
                WorkItemId = c.Work.Id, TargetType = c.TargetType, TargetId = c.TargetId, TaskType = c.RuleCode!,
                RuleCode = c.RuleCode, RuleScope = "customer", Title = c.Work.Title, Industry = c.Industry, AssignedOn = today,
                AssignmentIssue = "CRM-Zuständigkeit wird abgeglichen" });
            added++;
        }
        await db.SaveChangesAsync(ct);
        return added;
    }

    public static async Task<TaskRuleRow[]> PreviewAssignmentRuleAsync(SalesPlattformDbContext db, TaskRuleConfiguration configuration, DateTimeOffset now, CancellationToken ct)
    {
        TaskRuleEngine.Validate(configuration);
        var rows = new List<TaskRuleRow>();
        await CandidatesAsync(db, now, ct, configuration, rows);
        return rows.ToArray();
    }

    private static async Task<Candidate[]> CandidatesAsync(SalesPlattformDbContext db, DateTimeOffset now, CancellationToken ct,
        TaskRuleConfiguration? preview = null, List<TaskRuleRow>? previewRows = null, HashSet<string>? allowedRules = null)
    {
        var definitions = await db.SalesRuleDefinitions.AsNoTracking()
            .Where(r => r.AutomationMode == TaskRuleEngine.Mode && r.IsEnabled).ToArrayAsync(ct);
        var items = await db.SalesWorkItems.AsNoTracking().Include(w => w.Relations)
            .Where(w => w.Status == "open" || w.Status == "scheduled" || w.Status == "snoozed")
            .Where(w => w.Origin == "rule" || !(from link in db.IntegrationEntityLinks
                         join activity in db.SalesActivities on link.InternalEntityId equals activity.Id
                         where link.WorkItemId == w.Id && link.EntityType == CrmEntityTypes.Activity && link.SourceDeletedAt == null
                             && activity.ActivityType == "task" && activity.SourceDeletedAt == null && activity.Result != null
                             && CrmTaskStatus.CompletedValues.Contains(activity.Result.Trim().ToLower())
                         select link.Id).Any())
            .OrderByDescending(w => w.PriorityScore).ThenBy(w => w.DueAt).ThenBy(w => w.Id).ToArrayAsync(ct);
        var assignedWorkItems = await db.SalesTaskAssignments.AsNoTracking().Select(a => a.WorkItemId).ToHashSetAsync(ct);
        var related = items.Select(w => (Work: w, Target: w.Relations.FirstOrDefault(r => r.RelationRole == "primary")))
            .Where(x => x.Target is not null).Select(x => (x.Work, Target: x.Target!)).ToArray();
        var pendingSteps = related.Where(x => x.Work.PreviousWorkItemId != null || x.Work.WorkItemType == "call-not-reachable")
            .Select(x => (x.Target.TargetType, x.Target.TargetId)).ToHashSet();
        var leadIds = related.Where(x => x.Target.TargetType == "lead").Select(x => x.Target.TargetId).Distinct().ToArray();
        var contractIds = related.Where(x => x.Target.TargetType == "contract").Select(x => x.Target.TargetId).Distinct().ToArray();
        var otherIds = related.Where(x => x.Target.TargetType is not ("lead" or "contract" or "customer"))
            .Select(x => x.Target.TargetId).Distinct().ToArray();
        var leads = await db.SalesLeads.AsNoTracking().Include(l => l.Customer).Where(l => leadIds.Contains(l.Id)
            && l.IsActive && l.SourceDeletedAt == null).ToDictionaryAsync(l => l.Id, ct);
        var contracts = await db.SalesContracts.AsNoTracking().Include(c => c.Customer).Where(c => contractIds.Contains(c.Id)
            && c.IsActive && c.SourceDeletedAt == null && c.EndAt >= now).ToDictionaryAsync(c => c.Id, ct);
        var customers = await db.SalesCustomers.AsNoTracking().Where(c => c.IsActive && c.SourceDeletedAt == null)
            .ToDictionaryAsync(c => c.Id, c => c.Industry, ct);
        var otherTargets = await db.SalesOffers.Where(o => otherIds.Contains(o.Id) && o.IsActive && o.SourceDeletedAt == null)
            .Select(o => new { Type = "offer", o.Id, o.CustomerId })
            .Concat(db.SalesDeals.Where(o => otherIds.Contains(o.Id) && o.IsActive && o.SourceDeletedAt == null)
                .Select(o => new { Type = "deal", o.Id, o.CustomerId }))
            .Concat(db.SalesServiceCases.Where(o => otherIds.Contains(o.Id) && o.IsActive && o.SourceDeletedAt == null)
                .Select(o => new { Type = "service-case", o.Id, o.CustomerId }))
            .Concat(db.SalesOrders.Where(o => otherIds.Contains(o.Id) && o.IsActive && o.SourceDeletedAt == null)
                .Select(o => new { Type = "order", o.Id, o.CustomerId }))
            .Concat(db.SalesInvoices.Where(o => otherIds.Contains(o.Id) && o.IsActive && o.SourceDeletedAt == null)
                .Select(o => new { Type = "invoice", o.Id, o.CustomerId }))
            .ToDictionaryAsync(o => (o.Type, o.Id), o => o.CustomerId, ct);
        TaskRuleGraph? graph = null;
        var results = new List<Candidate>();
        var evaluated = new List<(SalesWorkItem Work, SalesWorkItemRelation Target, TaskRuleRow Row, string? Industry)>();
        foreach (var (work, target) in related)
        {
            if (assignedWorkItems.Contains(work.Id)) continue;
            if (work.AvailableFrom > now || work.SnoozedUntil > now) continue;
            var lead = target.TargetType == "lead" ? leads.GetValueOrDefault(target.TargetId) : null;
            if (target.TargetType == "lead" && (lead is null || !WorklistService.IsOpenStatus(lead.Status)
                || ExcludedLeadStatuses.Contains(lead.Status.Trim().Replace('_', ' ')))) continue;
            var contract = target.TargetType == "contract" ? contracts.GetValueOrDefault(target.TargetId) : null;
            if (target.TargetType == "contract" && contract is null) continue;
            if (target.TargetType == "customer" && !customers.ContainsKey(target.TargetId)) continue;
            if (target.TargetType is "offer" or "deal" or "service-case" or "order" or "invoice"
                && !otherTargets.ContainsKey((target.TargetType, target.TargetId))) continue;
            var hasOtherStep = work.PreviousWorkItemId is null && pendingSteps.Contains((target.TargetType, target.TargetId));
            string? relatedIndustry = otherTargets.TryGetValue((target.TargetType, target.TargetId), out var targetCustomer) && targetCustomer is Guid customerId
                ? customers.GetValueOrDefault(customerId) : null;
            var industry = target.TargetType switch
            {
                "lead" => string.IsNullOrWhiteSpace(lead?.Industry) ? lead?.Customer?.Industry : lead.Industry,
                "contract" => contract?.Customer?.Industry,
                "customer" => customers.GetValueOrDefault(target.TargetId),
                _ => relatedIndustry
            };
            var row = new TaskRuleRow { Id = work.Id, Name = work.Title, OwnerId = work.OwnerId,
                CustomerId = target.TargetType switch { "customer" => target.TargetId, "lead" => lead?.CustomerId,
                    "contract" => contract?.CustomerId, _ => otherTargets.GetValueOrDefault((target.TargetType, target.TargetId)) },
                Industry = industry,
                TargetType = target.TargetType, WorkType = work.WorkItemType, SourceRule = work.SourceRuleCode ?? "",
                LastContactAt = lead?.LastContactAt, Phone = lead?.Phone, OtherStep = hasOtherStep,
                PreviousStep = work.PreviousWorkItemId is not null, RequiresApproval = work.RequiresApproval, Status = work.Status };
            if (work.DueAt > now && work.PreviousWorkItemId is null && work.SourceRuleCode != "R-06") continue;
            evaluated.Add((work, target, row, industry));
        }
        var rows = evaluated.Select(e => e.Row).ToArray();
        if (preview is not null)
        {
            var matches = await TaskRuleEngine.MatchWorkRowsAsync(db, preview, rows, now, ct);
            foreach (var e in evaluated.Where(e => !e.Work.WorkItemType.StartsWith(TaskRuleEngine.WorkTypePrefix) && matches.ContainsKey(e.Work.Id)))
            {
                e.Row.MatchingGroups = matches[e.Work.Id];
                previewRows?.Add(e.Row);
                results.Add(new Candidate(e.Work, e.Target.TargetType, e.Target.TargetId, "PREVIEW", e.Industry, null));
            }
        }
        else foreach (var definition in definitions.Where(d => allowedRules is null || allowedRules.Contains(d.Code))
            .OrderByDescending(d => TaskRuleEngine.Read(d).Priority).ThenBy(d => d.Id))
        {
            var configuration = TaskRuleEngine.Read(definition);
            if (configuration.Source == "work-item")
            {
                // Historical selectors are retained for inspection, never distributed as generators.
                continue;
            }
            else
            {
                var matchingTargets = configuration.SchemaVersion == 2
                    ? (graph ??= await TaskRuleGraph.LoadAsync(db, now, ct)).Match(configuration, now, ct).Select(r => r.Id).ToHashSet()
                    : await TaskRuleEngine.Query(db, configuration, now).Select(r => r.Id).ToHashSetAsync(ct);
                foreach (var e in evaluated.Where(e => e.Work.WorkItemType.StartsWith(TaskRuleEngine.WorkTypePrefix)
                    && e.Work.SourceRuleCode == definition.Code && e.Target.TargetType == configuration.Source && matchingTargets.Contains(e.Target.TargetId)))
                    results.Add(new Candidate(e.Work, e.Target.TargetType, e.Target.TargetId, definition.Code, e.Industry, definition.Code));
            }
        }
        return results.ToArray();
    }
}

using System.Security.Claims;
using IdentityPlatform.Shared.Database;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Integrations.Abstractions;

namespace SalesPlattform.Backend.Services;

public sealed record SalesWeekTeam(Guid Id, string Name);
public sealed record SalesWeekMember(Guid Id, string Email, bool HasCrmMapping);
public sealed record SalesWeekEntry(Guid Id, string Kind, Guid MembershipId, string Title,
    string? Detail, DateOnly? Date, DateTimeOffset? At, DateTimeOffset? EndsAt, string? CrmUrl);
public sealed record SalesWeek(DateOnly StartsOn, DateOnly EndsOn, DateOnly Today, string TimeZone,
    bool HasCrmMapping, SalesWeekTeam[] Teams, Guid? TeamId, SalesWeekMember[] Members, SalesWeekEntry[] Entries);

internal readonly record struct SalesWeekPeriod(DateOnly StartsOn, DateOnly EndsOn, DateOnly Today,
    DateTimeOffset Start, DateTimeOffset End, DateTimeOffset Now)
{
    internal const string TimeZoneId = "Europe/Berlin";
    private static readonly TimeZoneInfo TimeZone = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);

    internal static SalesWeekPeriod Current(DateTimeOffset now)
    {
        var today = LocalDate(now);
        var daysSinceMonday = ((int)today.DayOfWeek + 6) % 7;
        var monday = today.AddDays(-daysSinceMonday);
        return new(monday, monday.AddDays(6), today, Midnight(monday), Midnight(monday.AddDays(7)), now);
    }

    internal static DateOnly LocalDate(DateTimeOffset value) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(value, TimeZone).DateTime);

    private static DateTimeOffset Midnight(DateOnly day) =>
        new(TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(TimeOnly.MinValue), TimeZone));
}

public sealed class SalesWeekService(PlatformTenantDbContextFactory<SalesPlattformDbContext> factory,
    SalesTeamDirectory directory, OwnerMappingService ownerMappings)
{
    public async Task<SalesWeek> ReadAsync(ClaimsPrincipal user, bool teamView, Guid? teamId, CancellationToken ct)
    {
        if (!PersonalSalesWorkspaceService.HasSalesAccess(user)) throw new UnauthorizedAccessException();
        var membershipId = await directory.CurrentMembershipAsync(user, ct);
        await using var session = await factory.OpenReadOnlyAsync(ct);
        var db = session.Context;
        var week = SalesWeekPeriod.Current(DateTimeOffset.UtcNow);
        var teams = teamView ? await TeamsForMember(db, membershipId).Include(t => t.UserMembers).ToArrayAsync(ct) : [];
        var team = teamId is { } selectedId
            ? teams.SingleOrDefault(t => t.Id == selectedId) ?? throw new KeyNotFoundException()
            : teams.FirstOrDefault();
        Guid[] memberIds = teamView ? team?.UserMembers.Select(m => m.MembershipId).ToArray() ?? [] : [membershipId];
        if (memberIds.Length == 0)
            return new(week.StartsOn, week.EndsOn, week.Today, SalesWeekPeriod.TimeZoneId, false, [], null, [], []);

        var activeOwners = await db.SalesOwners.AsNoTracking().Where(o => o.IsActive && o.SourceDeletedAt == null)
            .Select(o => o.Id).ToArrayAsync(ct);
        var mappings = await ownerMappings.RoutingAsync(db.CurrentTenantId, ct);
        var memberships = memberIds.ToHashSet();
        var owners = PersonalSalesWorkspaceService.SelectPrimaryOwnerMemberships(mappings, activeOwners)
            .Where(owner => memberships.Contains(owner.Value)).ToDictionary();
        var mappedMembers = owners.Values.ToHashSet();
        var members = team?.UserMembers.OrderBy(m => m.Email, StringComparer.OrdinalIgnoreCase)
            .Select(m => new SalesWeekMember(m.MembershipId, m.Email, mappedMembers.Contains(m.MembershipId))).ToArray() ?? [];
        var entries = await ReadEntriesAsync(db, week, memberIds, owners, ct);
        return new(week.StartsOn, week.EndsOn, week.Today, SalesWeekPeriod.TimeZoneId, mappedMembers.Contains(membershipId),
            teams.Select(t => new SalesWeekTeam(t.Id, t.Name)).ToArray(), team?.Id, members, entries);
    }

    internal static IQueryable<SalesTeam> TeamsForMember(SalesPlattformDbContext db, Guid membershipId) =>
        db.SalesTeams.AsNoTracking()
            .Where(t => t.IsActive && t.UserMembers.Any(m => m.MembershipId == membershipId))
            .OrderBy(t => t.Name).ThenBy(t => t.Id);

    internal static async Task<SalesWeekEntry[]> ReadEntriesAsync(SalesPlattformDbContext db, SalesWeekPeriod week,
        Guid[] memberIds, IReadOnlyDictionary<Guid, Guid> owners, CancellationToken ct)
    {
        var tasks = await (from a in db.SalesTaskAssignments.AsNoTracking()
            join w in db.SalesWorkItems.AsNoTracking() on a.WorkItemId equals w.Id
            where a.MembershipId.HasValue && memberIds.Contains(a.MembershipId.Value)
                && (a.CrmCompletedAt == null || w.Origin == "rule")
                && w.CompletedAt == null && (w.Status == "open" || w.Status == "scheduled" || w.Status == "snoozed")
                && (w.DueAt == null || w.DueAt < week.End)
                && (w.AvailableFrom == null || w.AvailableFrom < week.End)
                && (w.SnoozedUntil == null || w.SnoozedUntil < week.End)
            select new { a.Id, a.MembershipId, a.Title, a.TargetType, a.TargetId, a.WorkItemId,
                w.Reason, w.DueAt, w.AvailableFrom, w.SnoozedUntil }).ToArrayAsync(ct);
        var sources = new List<WeekSource>();
        foreach (var task in tasks)
        {
            var at = new[] { task.DueAt, task.AvailableFrom, task.SnoozedUntil }.Max();
            var entry = new SalesWeekEntry(task.Id, "task", task.MembershipId!.Value, task.Title, task.Reason,
                at is { } date ? SalesWeekPeriod.LocalDate(date) : null, at, null, null);
            sources.Add(new(entry, task.TargetType, task.TargetId, task.WorkItemId));
        }

        if (owners.Count > 0) await AddCrmEntriesAsync(db, week, owners, sources, ct);
        if (sources.Count == 0) return [];

        var recordIds = sources.Select(source => source.RecordId).Distinct().ToArray();
        var workIds = tasks.Select(task => task.WorkItemId).ToArray();
        var links = await db.IntegrationEntityLinks.AsNoTracking()
            .Where(link => link.SourceDeletedAt == null && link.TaskResetDeletedAt == null && link.ExternalUrl != null
                && (recordIds.Contains(link.InternalEntityId)
                    || (link.WorkItemId.HasValue && workIds.Contains(link.WorkItemId.Value) && link.EntityType == CrmEntityTypes.Activity)))
            .OrderByDescending(link => link.LastSeenAt).ThenBy(link => link.Id)
            .Select(link => new { link.InternalEntityType, link.InternalEntityId, link.WorkItemId, link.ExternalUrl }).ToArrayAsync(ct);
        var safeLinks = links.Where(link => Uri.TryCreate(link.ExternalUrl, UriKind.Absolute, out var url) && url.Scheme == Uri.UriSchemeHttps)
            .ToArray();
        var recordUrls = safeLinks.GroupBy(link => (link.InternalEntityType, link.InternalEntityId))
            .ToDictionary(group => group.Key, group => group.First().ExternalUrl);
        var taskUrls = safeLinks.Where(link => link.WorkItemId.HasValue && link.InternalEntityType == CrmEntityTypes.Activity)
            .GroupBy(link => link.WorkItemId!.Value).ToDictionary(group => group.Key, group => group.First().ExternalUrl);

        return sources.Select(source => source.Entry with {
                CrmUrl = (source.WorkItemId is { } id ? taskUrls.GetValueOrDefault(id) : null)
                    ?? recordUrls.GetValueOrDefault((source.RecordType, source.RecordId))
            })
            .OrderBy(entry => entry.At ?? DateTimeOffset.MaxValue).ThenBy(entry => entry.Title).ThenBy(entry => entry.Id).ToArray();
    }

    private static async Task AddCrmEntriesAsync(SalesPlattformDbContext db, SalesWeekPeriod week,
        IReadOnlyDictionary<Guid, Guid> owners, List<WeekSource> sources, CancellationToken ct)
    {
        var ownerIds = owners.Keys.ToArray();
        var calls = await db.SalesActivities.AsNoTracking()
            .Where(a => a.OwnerId.HasValue && ownerIds.Contains(a.OwnerId.Value) && a.SourceDeletedAt == null
                && a.ActivityType.ToLower() == "call" && a.OccurredAt >= week.Start && a.OccurredAt < week.End)
            .Select(a => new { a.Id, a.OwnerId, a.Subject, a.OccurredAt, a.ConnectionStatus, a.Result, a.DurationSeconds })
            .ToArrayAsync(ct);
        foreach (var call in calls.Where(a => IsPlannedCall(a.ConnectionStatus, a.Result, a.DurationSeconds, a.OccurredAt >= week.Now)))
        {
            var entry = new SalesWeekEntry(call.Id, "call", owners[call.OwnerId!.Value], call.Subject ?? "Anruf",
                null, SalesWeekPeriod.LocalDate(call.OccurredAt), call.OccurredAt, null, null);
            sources.Add(new(entry, CrmEntityTypes.Activity, call.Id));
        }

        var appointments = await db.SalesAppointments.AsNoTracking()
            .Where(a => a.OwnerId.HasValue && ownerIds.Contains(a.OwnerId.Value) && a.SourceDeletedAt == null
                && a.IsActive && a.StartsAt < week.End && (a.StartsAt >= week.Start || a.EndsAt > week.Start))
            .Select(a => new { a.Id, a.OwnerId, a.Subject, a.Status, a.StartsAt, a.EndsAt }).ToArrayAsync(ct);
        foreach (var appointment in appointments.Where(a => PersonalSalesWorkspaceService.IsRelevantAppointmentStatus(a.Status)
            && !CrmTaskStatus.IsCompleted(a.Status) && SalesReportService.AppointmentState(a.Status) == "planned"))
        {
            var date = appointment.StartsAt < week.Start ? week.StartsOn : SalesWeekPeriod.LocalDate(appointment.StartsAt);
            var entry = new SalesWeekEntry(appointment.Id, "appointment", owners[appointment.OwnerId!.Value],
                appointment.Subject ?? "Termin", null, date, appointment.StartsAt, appointment.EndsAt, null);
            sources.Add(new(entry, CrmEntityTypes.Appointment, appointment.Id));
        }
    }

    internal static bool IsPlannedCall(string? status, string? result, int? duration, bool upcoming)
    {
        if (duration > 0) return false;
        var state = (string.IsNullOrWhiteSpace(status) ? result : status)?.Trim().ToLowerInvariant();
        return state is "scheduled" or "planned" or "overdue" or "open" or "geplant" or "überfällig" or "offen"
            || (upcoming && string.IsNullOrEmpty(state));
    }

    private sealed record WeekSource(SalesWeekEntry Entry, string RecordType, Guid RecordId, Guid? WorkItemId = null);
}

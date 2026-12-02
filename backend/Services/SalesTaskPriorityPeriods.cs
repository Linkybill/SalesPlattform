using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;

namespace SalesPlattform.Backend.Services;

public sealed partial class SalesTaskPlanningService
{
    private static bool PeriodApplies(SalesTaskGoalPlan plan, Guid member, Guid? role)
        => plan.Roles.Count == 0 ? plan.Audience.Contains(member) : role is Guid id && plan.Roles.Any(r => r.RoleId == id);

    private static async Task ApplyPriorityPeriodsAsync(SalesPlattformDbContext db, DateTimeOffset now, CancellationToken ct)
    {
        var today = LocalDay(now);
        var periods = await db.SalesTaskGoalPlans.AsNoTracking().Include(p => p.Roles)
            .Where(p => p.MembershipId == null && p.DeactivatedAt == null && p.StartsOn <= today && p.EndsOn >= today && p.Roles.Any()).ToArrayAsync(ct);
        var roles = await db.SalesTaskEmployeeRoles.AsNoTracking().ToArrayAsync(ct);
        var active = roles.Select(r => new { r.MembershipId, Plan = periods.SingleOrDefault(p => PeriodApplies(p, r.MembershipId, r.RoleId)) })
            .Where(x => x.Plan is not null).ToDictionary(x => x.MembershipId, x => x.Plan!);
        var states = await db.SalesTaskPriorityStates.ToDictionaryAsync(s => s.MembershipId, ct);
        foreach (var member in active.Keys.Concat(states.Keys).Distinct())
        {
            var plan = active.GetValueOrDefault(member);
            var state = states.GetValueOrDefault(member);
            if (plan is not null && state?.PlanId == plan.Id && state.Revision == plan.Revision) continue;
            // Return open pool-distributed filter tasks only. CRM ownership and completed
            // cases remain untouched. Removing the assignment makes the same work item
            // available to the existing candidate query; no task is recreated.
            var released = await (from a in db.SalesTaskAssignments
                                  join w in db.SalesWorkItems on a.WorkItemId equals w.Id
                                  where a.MembershipId == member && a.RuleScope == "acquisition" && a.CustomerId == null
                                      && w.Origin == "rule" && (w.Status == "open" || w.Status == "scheduled" || w.Status == "snoozed")
                                  select new { Assignment = a, Work = w }).ToArrayAsync(ct);
            foreach (var row in released)
            {
                db.SalesWorkItemEvents.Add(new SalesWorkItemEvent {
                    Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, WorkItemId = row.Work.Id,
                    EventType = "priority-period-unassigned", OccurredAt = now, ActorSubject = "system:sales-task-distribution",
                    DetailsJson = JsonSerializer.Serialize(new { previousAssignmentId = row.Assignment.Id, membershipId = member,
                        previousPlanId = row.Assignment.PlanId, row.Assignment.AssignedOn, periodId = plan?.Id, revision = plan?.Revision,
                        reason = plan is null ? "Zeitraumpriorität beendet" : "Neuverteilung nach Zeitraumziel" }) });
                db.SalesTaskAssignments.Remove(row.Assignment);
            }
            if (plan is null)
            {
                if (state is not null) db.SalesTaskPriorityStates.Remove(state);
            }
            else
            {
                if (state is null)
                {
                    state = new SalesTaskPriorityState { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, MembershipId = member };
                    db.SalesTaskPriorityStates.Add(state);
                }
                state.PlanId = plan.Id; state.Revision = plan.Revision;
            }
        }
        await db.SaveChangesAsync(ct);
    }
}

using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;

namespace SalesPlattform.Backend.Services;

public sealed record SaveTaskEmployeeRole(Guid? RoleId);

public sealed partial class SalesTaskPlanningService
{
    public async Task SetEmployeeRoleAsync(Guid memberId, SaveTaskEmployeeRole input, ClaimsPrincipal user, CancellationToken ct)
    {
        var employees = await RequireAdminAsync(user, ct);
        if (!employees.Any(e => e.Id == memberId)) throw new KeyNotFoundException();
        var role = input.RoleId;
        await using var session = await factory.OpenAsync(ct);
        var db = session.Context;
        await using var transaction = await LockAsync(db, ct);
        await SalesTaskRoleCatalog.RequireRoleAsync(db, role, ct);
        var existing = await db.SalesTaskEmployeeRoles.SingleOrDefaultAsync(r => r.MembershipId == memberId, ct);
        if (role is null)
        {
            if (existing is not null) db.SalesTaskEmployeeRoles.Remove(existing);
        }
        else if (existing is not null) existing.RoleId = role.Value;
        else db.SalesTaskEmployeeRoles.Add(new SalesTaskEmployeeRole {
            Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, MembershipId = memberId, RoleId = role.Value });
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }

    public async Task ResetEmployeeGoalsAsync(Guid memberId, ClaimsPrincipal user, CancellationToken ct)
    {
        var employees = await RequireAdminAsync(user, ct);
        if (!employees.Any(e => e.Id == memberId)) throw new KeyNotFoundException();
        await using var session = await factory.OpenAsync(ct);
        var db = session.Context;
        await using var transaction = await LockAsync(db, ct);
        await ResetEmployeeGoalsInDatabaseAsync(db, memberId, ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }

    public static async Task ResetEmployeeGoalsInDatabaseAsync(SalesPlattformDbContext db, Guid memberId, CancellationToken ct)
    {
        var plan = await db.SalesTaskGoalPlans.SingleOrDefaultAsync(p => p.MembershipId == memberId, ct);
        if (plan is not null) db.SalesTaskGoalPlans.Remove(plan);
        await db.SaveChangesAsync(ct);
    }

    private static async Task<Recipient[]> RecipientsAsync(SalesPlattformDbContext db, DateOnly today, CancellationToken ct)
    {
        var plans = await db.SalesTaskGoalPlans.AsNoTracking().Include(p => p.Roles).Where(p => p.DeactivatedAt == null && (p.MembershipId != null
            || (p.StartsOn <= today && p.EndsOn >= today))).ToArrayAsync(ct);
        var periods = plans.Where(p => p.MembershipId == null).ToArray();
        var personal = plans.Where(p => p.MembershipId != null).ToDictionary(p => p.MembershipId!.Value);
        var roles = await db.SalesTaskEmployeeRoles.AsNoTracking().ToArrayAsync(ct);
        var profiles = await db.TaskGoalProfiles.AsNoTracking().Include(p => p.Items).Where(p => p.RoleId != null).ToArrayAsync(ct);
        var result = new List<Recipient>();
        foreach (var member in personal.Keys.Concat(roles.Select(r => r.MembershipId)).Concat(periods.SelectMany(p => p.Audience)).Distinct())
        {
            var memberRole = roles.SingleOrDefault(r => r.MembershipId == member)?.RoleId;
            var plan = periods.SingleOrDefault(p => PeriodApplies(p, member, memberRole)) ?? personal.GetValueOrDefault(member);
            if (plan is not null) result.Add(new Recipient(member, plan.Id, Describe(plan).Configuration, Priority: plan.MembershipId == null));
            else
            {
                var role = roles.SingleOrDefault(r => r.MembershipId == member)?.RoleId;
                foreach (var profile in profiles.Where(p => role is not null && p.RoleId == role))
                    result.Add(new Recipient(member, profile.Id, new SalesTaskGoalConfiguration(
                        TaskRuleGoals.Normalize(profile.Items.Select(i => new DailyTaskGoal(i.TaskType, i.DailyTarget)).ToArray()), profile.Industries), true));
            }
        }
        return result.ToArray();
    }
}

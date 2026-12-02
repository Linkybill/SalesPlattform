using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;

namespace SalesPlattform.Backend.Services;

public sealed record SaveTaskRole(string Name, Guid? Revision = null);
public sealed record TaskRoleDto(Guid Id, string Name, Guid Revision, int Employees, int Profiles, int Periods = 0);

public static class SalesTaskRoleCatalog
{
    public static async Task RequireRoleAsync(SalesPlattformDbContext db, Guid? roleId, CancellationToken ct)
    {
        if (roleId is Guid id && !await db.SalesTaskRoles.AnyAsync(r => r.Id == id, ct))
            throw new ArgumentException("Die ausgewählte Aufgabenrolle ist nicht verfügbar.");
    }

    public static async Task<SalesTaskRole> SaveAsync(SalesPlattformDbContext db, Guid? id, SaveTaskRole input, CancellationToken ct)
    {
        var name = TaskGoalProfileService.NormalizeRole(input.Name) ?? throw new ArgumentException("Bitte einen Rollennamen eingeben.");
        var normalized = name.ToUpperInvariant();
        if (await db.SalesTaskRoles.AnyAsync(r => r.Id != id && r.NormalizedName == normalized, ct))
            throw new ArgumentException("Eine Rolle mit diesem Namen existiert bereits.");
        var role = id is Guid existingId ? await db.SalesTaskRoles.SingleOrDefaultAsync(r => r.Id == existingId, ct)
            ?? throw new KeyNotFoundException() : new SalesTaskRole { Id = Guid.NewGuid(), TenantId = db.CurrentTenantId, Name = name, NormalizedName = normalized };
        if (id is not null && input.Revision != role.Revision)
            throw new SalesTaskPlanConflictException("Die Rolle wurde inzwischen geändert. Bitte neu laden.");
        if (id is null) db.SalesTaskRoles.Add(role);
        role.Name = name; role.NormalizedName = normalized; role.Revision = Guid.NewGuid();
        await db.SaveChangesAsync(ct);
        return role;
    }

    public static async Task DeleteAsync(SalesPlattformDbContext db, Guid id, CancellationToken ct)
    {
        var role = await db.SalesTaskRoles.SingleOrDefaultAsync(r => r.Id == id, ct) ?? throw new KeyNotFoundException();
        if (await db.SalesTaskEmployeeRoles.AnyAsync(r => r.RoleId == id, ct) || await db.TaskGoalProfiles.AnyAsync(p => p.RoleId == id, ct) || await db.SalesTaskPlanRoles.AnyAsync(p => p.RoleId == id, ct))
            throw new ArgumentException("Diese Rolle wird noch verwendet. Entferne zuerst die Zuordnungen an Mitarbeitern, Profilen und Zeitraumzielen.");
        db.SalesTaskRoles.Remove(role);
        await db.SaveChangesAsync(ct);
    }
}

public sealed partial class SalesTaskPlanningService
{
    public async Task<TaskRoleDto[]> ListRolesAsync(CancellationToken ct)
    {
        await using var session = await factory.OpenReadOnlyAsync(ct);
        var db = session.Context;
        return await db.SalesTaskRoles.AsNoTracking().OrderBy(r => r.Name).Select(r => new TaskRoleDto(r.Id, r.Name, r.Revision,
            db.SalesTaskEmployeeRoles.Count(e => e.RoleId == r.Id), db.TaskGoalProfiles.Count(p => p.RoleId == r.Id), db.SalesTaskPlanRoles.Count(p => p.RoleId == r.Id))).ToArrayAsync(ct);
    }

    public async Task SaveRoleAsync(Guid? id, SaveTaskRole input, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!await authorization.IsCurrentTenantAdminAsync(user, ct)) throw new UnauthorizedAccessException();
        await using var session = await factory.OpenAsync(ct);
        await using var transaction = await LockAsync(session.Context, ct);
        await SalesTaskRoleCatalog.SaveAsync(session.Context, id, input, ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }

    public async Task DeleteRoleAsync(Guid id, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!await authorization.IsCurrentTenantAdminAsync(user, ct)) throw new UnauthorizedAccessException();
        await using var session = await factory.OpenAsync(ct);
        await using var transaction = await LockAsync(session.Context, ct);
        await SalesTaskRoleCatalog.DeleteAsync(session.Context, id, ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }
}

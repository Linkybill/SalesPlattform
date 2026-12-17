using System.Security.Claims;
using IdentityPlatform.Shared.Authorization;
using SalesPlattform.Backend.Services;

internal static class PersonalSalesWorkspaceChecks
{
    public static void Run(Action<bool, string> check)
    {
        var tenant = Guid.NewGuid();
        ClaimsPrincipal User(string? role, Guid? roleTenant = null)
        {
            var claims = new List<Claim> { new("tenant_id", tenant.ToString()) };
            if (role is not null) claims.Add(new(ClaimTypes.Role, TenantApplicationRole.For(roleTenant ?? tenant, role)));
            return new(new ClaimsIdentity(claims, "synthetic"));
        }

        foreach (var role in new[] { "sales-user", "sales-manager", "sales-management", "sales-backoffice" })
            check(PersonalSalesWorkspaceService.HasSalesAccess(User(role)), $"{role} must access the personal workspace.");
        check(!PersonalSalesWorkspaceService.HasSalesAccess(User("TenantAdmin")), "Tenant administration alone does not grant Sales access.");
        check(!PersonalSalesWorkspaceService.HasSalesAccess(User("sales-manager", Guid.NewGuid())), "A role from another tenant cannot grant access.");
        check(!PersonalSalesWorkspaceService.HasSalesAccess(User(null)), "An unroled account cannot access personal data.");

        var memberA = Guid.NewGuid(); var memberB = Guid.NewGuid();
        var ownerA = Guid.NewGuid(); var ownerB = Guid.NewGuid(); var ownerC = Guid.NewGuid(); var inactiveOwner = Guid.NewGuid();
        var valid = new[]
        {
            new OwnershipMapping(ownerA, memberA, "primary"),
            new OwnershipMapping(ownerB, memberA, "primary"),
            new OwnershipMapping(ownerC, memberB, "primary"),
            new OwnershipMapping(inactiveOwner, memberA, "primary"),
        };
        var active = new[] { ownerA, ownerB, ownerC };
        check(PersonalSalesWorkspaceService.SelectPrimaryOwnerIds(valid, memberA, active).ToHashSet().SetEquals([ownerA, ownerB]),
            "A member may have multiple distinct active primary owners; inactive owners are excluded.");
        var conflict = valid.Append(new OwnershipMapping(ownerB, memberB, "representative")).ToArray();
        check(PersonalSalesWorkspaceService.SelectPrimaryOwnerIds(conflict, memberA, active).SequenceEqual([ownerA]),
            "A CRM owner mapped to more than one membership is excluded from personal data.");

        check(PersonalSalesWorkspaceService.UnambiguousCurrency([null, " eur ", "EUR"]) == "EUR",
            "Missing currencies follow the existing EUR default and normalize consistently.");
        check(PersonalSalesWorkspaceService.UnambiguousCurrency(["EUR", "USD"]) is null,
            "Mixed-currency customer revenue must not receive an arbitrary currency label.");
        foreach (var status in new[] { "Cancelled", "Abgesagt", "Rescheduled", "Verschoben", "No-Show", "Not Held", "Nicht erschienen", "Ausgefallen" })
            check(!PersonalSalesWorkspaceService.IsRelevantAppointmentStatus(status), $"A cancelled, failed or rescheduled appointment must not count as last contact ({status}).");
        check(PersonalSalesWorkspaceService.IsRelevantAppointmentStatus("completed"), "A completed appointment remains a valid contact.");
    }
}

using IdentityPlatform.Shared.Database;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Integrations.Abstractions;
using SalesPlattform.Backend.Services;

internal static class SalesWeekChecks
{
    internal static async Task RunAsync(Action<bool, string> check, bool postgres)
    {
        var now = new DateTimeOffset(2026, 10, 23, 12, 0, 0, TimeSpan.Zero);
        var week = SalesWeekPeriod.Current(now);
        check(week.StartsOn == new DateOnly(2026, 10, 19) && week.EndsOn == new DateOnly(2026, 10, 25),
            "The sales week runs from Monday through Sunday.");
        check(week.End - week.Start == TimeSpan.FromHours(169),
            "The end of daylight saving time extends the Berlin calendar week by an hour.");
        check(SalesWeekPeriod.Current(week.End.AddTicks(-1)).StartsOn == week.StartsOn
            && SalesWeekPeriod.Current(week.End).StartsOn == week.StartsOn.AddDays(7),
            "The week changes at midnight on Monday in Berlin.");

        var tenant = Guid.NewGuid();
        var options = new DbContextOptionsBuilder<SalesPlattformDbContext>();
        if (postgres) options.UseNpgsql("Host=127.0.0.1;Port=55447;Database=sales_week_test;Username=postgres;Password=synthetic-week-test");
        else options.UseInMemoryDatabase(Guid.NewGuid().ToString());
        await using var db = new SalesPlattformDbContext(options.Options);
        ((IPlatformTenantDbContext)db).SetPlatformTenant(tenant, true);
        if (postgres) await db.Database.MigrateAsync();
        var self = Guid.NewGuid();
        var colleague = Guid.NewGuid();
        var outsider = Guid.NewGuid();
        var myOwner = Guid.NewGuid();
        var colleagueOwner = Guid.NewGuid();
        var outsideOwner = Guid.NewGuid();
        var foreignOwner = Guid.NewGuid();
        foreach (var owner in new[] { myOwner, colleagueOwner, outsideOwner })
            db.SalesOwners.Add(new() { Id = owner, TenantId = tenant, DisplayName = $"{owner:N}" });

        void Team(string name, bool active, params Guid[] members)
        {
            var teamId = Guid.NewGuid();
            db.SalesTeams.Add(new() { Id = teamId, Key = name, Name = name, IsActive = active, TenantId = tenant,
                UserMembers = members.Select(member => new SalesTeamUserMember { Id = Guid.NewGuid(), TeamId = teamId,
                    MembershipId = member, TenantId = tenant, Email = $"{member:N}@example.test" }).ToList() });
        }

        Guid Task(string title, Guid member, DateTimeOffset? due, DateTimeOffset? snooze = null, bool crmDone = false)
        {
            var workId = Guid.NewGuid();
            db.SalesWorkItems.Add(new() { Id = workId, TenantId = tenant, Title = title, Status = snooze is null ? "open" : "snoozed",
                WorkItemType = "follow-up", DueAt = due, SnoozedUntil = snooze });
            db.SalesTaskAssignments.Add(new() { Id = Guid.NewGuid(), TenantId = tenant, MembershipId = member,
                WorkItemId = workId, TaskType = "lead", Title = title, TargetType = "lead", TargetId = Guid.NewGuid(),
                CrmCompletedAt = crmDone ? now : null });
            return workId;
        }

        Guid Call(string title, Guid owner, DateTimeOffset at, string? status, int? duration = null, bool deleted = false)
        {
            var id = Guid.NewGuid();
            db.SalesActivities.Add(new() { Id = id, TenantId = tenant, ActivityType = "call", Subject = title,
                OwnerId = owner, OccurredAt = at, ConnectionStatus = status, DurationSeconds = duration, SourceDeletedAt = deleted ? now : null });
            return id;
        }

        void Appointment(string title, Guid owner, DateTimeOffset start, DateTimeOffset end, string status = "planned")
        {
            db.SalesAppointments.Add(new() { Id = Guid.NewGuid(), TenantId = tenant, OwnerId = owner, Subject = title,
                StartsAt = start, EndsAt = end, Status = status });
        }

        Team("Nord", true, self, colleague);
        Team("Süd", true, outsider);
        Team("Archiv", false, self);
        var ownTask = Task("Eigene Aufgabe", self, week.Start);
        Task("Ohne Datum", self, null);
        Task("Überfällig", self, week.Start.AddDays(-1));
        Task("Vertretung einplanen", colleague, week.Start, snooze: now.AddDays(1));
        Task("Nächste Woche", colleague, week.Start, snooze: week.End);
        Task("Im CRM erledigt", self, now, crmDone: true);
        Task("Fremde Aufgabe", outsider, now);
        var ownCall = Call("Geplanter Anruf", myOwner, week.Start, "Scheduled", duration: 0);
        Call("Wochenende", colleagueOwner, week.End.AddMinutes(-1), "Scheduled");
        Call("Nächster Montag", myOwner, week.End, "Scheduled");
        Call("Protokollierter Anruf", myOwner, now.AddMinutes(-1), "Completed", duration: 60);
        Call("Gelöschter Anruf", myOwner, now.AddMinutes(1), "Scheduled", deleted: true);
        Call("Fremder Anruf", outsideOwner, now, "Scheduled");
        Appointment("Wochenübergreifender Termin", colleagueOwner, week.Start.AddHours(-2), week.Start.AddHours(1));
        Appointment("Termin", myOwner, now.AddHours(1), now.AddHours(2));
        Appointment("Abgesagter Termin", myOwner, now.AddHours(1), now.AddHours(2), "Abgesagt");
        Appointment("Abgeschlossener Termin", myOwner, week.Start.AddHours(3), week.Start.AddHours(4), "Held");
        Appointment("Termin der Vorwoche", myOwner, week.Start.AddHours(-2), week.Start);
        db.IntegrationEntityLinks.AddRange(
            new() { Id = Guid.NewGuid(), TenantId = tenant, ProviderKey = "test", EntityType = CrmEntityTypes.Activity,
                ExternalId = "task", InternalEntityType = CrmEntityTypes.Activity, InternalEntityId = Guid.NewGuid(),
                WorkItemId = ownTask, ExternalUrl = "https://crm.example.test/task" },
            new() { Id = Guid.NewGuid(), TenantId = tenant, ProviderKey = "test", EntityType = CrmEntityTypes.Activity,
                ExternalId = "call", InternalEntityType = CrmEntityTypes.Activity, InternalEntityId = ownCall,
                ExternalUrl = "javascript:alert(1)" });
        await db.SaveChangesAsync();

        var otherTenant = Guid.NewGuid();
        await using (var foreignDb = new SalesPlattformDbContext(options.Options))
        {
            ((IPlatformTenantDbContext)foreignDb).SetPlatformTenant(otherTenant, true);
            var team = new SalesTeam { Id = Guid.NewGuid(), TenantId = otherTenant, Key = "foreign", Name = "Fremder Mandant" };
            team.UserMembers.Add(new() { Id = Guid.NewGuid(), TenantId = otherTenant, TeamId = team.Id,
                MembershipId = self, Email = "other@example.test" });
            foreignDb.SalesTeams.Add(team);
            foreignDb.SalesOwners.Add(new() { Id = foreignOwner, TenantId = otherTenant, DisplayName = "Fremder Besitzer" });
            foreignDb.SalesActivities.Add(new() { Id = Guid.NewGuid(), TenantId = otherTenant, ActivityType = "call",
                OwnerId = foreignOwner, OccurredAt = now, Subject = "Anruf im fremden Mandanten", ConnectionStatus = "Scheduled" });
            await foreignDb.SaveChangesAsync();
        }

        var teams = await SalesWeekService.TeamsForMember(db, self).Include(t => t.UserMembers).ToArrayAsync();
        check(teams.Length == 1 && teams[0].Name == "Nord" && teams[0].UserMembers.Count == 2,
            "An employee only receives active teams they belong to in the current tenant.");
        var personal = await SalesWeekService.ReadEntriesAsync(db, week, [self], new Dictionary<Guid, Guid> { [myOwner] = self }, default);
        check(personal.Select(e => e.Title).ToHashSet().SetEquals(["Eigene Aufgabe", "Ohne Datum", "Überfällig", "Geplanter Anruf", "Termin"]),
            "The personal agenda limits tasks and activities to the employee and excludes cancelled, completed and deleted records.");
        var teamEntries = await SalesWeekService.ReadEntriesAsync(db, week, [self, colleague],
            new Dictionary<Guid, Guid> { [myOwner] = self, [colleagueOwner] = colleague, [foreignOwner] = self }, default);
        check(teamEntries.Select(e => e.Title).ToHashSet().SetEquals(personal.Select(e => e.Title)
            .Concat(["Wochenende", "Vertretung einplanen", "Wochenübergreifender Termin"])),
            "The team agenda includes colleagues' work through the end of Sunday without opening other teams or tenants.");
        check(teamEntries.Single(e => e.Title == "Vertretung einplanen") is { } snoozed
            && snoozed.MembershipId == colleague && snoozed.Date == week.Today.AddDays(1),
            "Snoozed tasks retain their assignee and move to the effective date.");
        check(teamEntries.Single(e => e.Title == "Wochenübergreifender Termin").Date == week.StartsOn,
            "Appointments already in progress at the start of the week appear on Monday.");
        check(personal.Single(e => e.Title == "Eigene Aufgabe").CrmUrl == "https://crm.example.test/task"
            && personal.Single(e => e.Title == "Geplanter Anruf").CrmUrl is null,
            "Task links resolve to the CRM task when available, and unsafe links are excluded.");
    }
}

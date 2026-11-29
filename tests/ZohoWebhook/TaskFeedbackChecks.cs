using System.Text.Json;
using IdentityPlatform.Shared.Database;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Services;
using SalesPlattform.Backend.Integrations.Abstractions;
using SalesPlattform.Backend.Integrations.Repositories;

internal static class TaskFeedbackChecks
{
    internal static async Task Run(Action<bool, string> check)
    {
        var tenant = Guid.NewGuid(); var member = Guid.NewGuid(); var now = DateTimeOffset.UtcNow;
        await using var db = new SalesPlattformDbContext(new DbContextOptionsBuilder<SalesPlattformDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        ((IPlatformTenantDbContext)db).SetPlatformTenant(tenant, true);
        var work = new SalesWorkItem { Id = Guid.NewGuid(), TenantId = tenant, Origin = "crm", WorkItemType = "crm-import",
            Status = "open", Title = "Imported task", Reason = "Original description", CreatedAt = now };
        var activity = new SalesActivity { Id = Guid.NewGuid(), TenantId = tenant, ActivityType = "task", Subject = work.Title,
            Description = work.Reason, Result = "Not Started", OccurredAt = now };
        var link = new IntegrationEntityLink { Id = Guid.NewGuid(), TenantId = tenant, ProviderKey = "test", EntityType = "activity",
            ExternalId = "task-feedback", InternalEntityType = "activity", InternalEntityId = activity.Id, WorkItemId = work.Id };
        var assignment = new SalesTaskAssignment { Id = Guid.NewGuid(), TenantId = tenant, WorkItemId = work.Id,
            MembershipId = member, RuleScope = "crm", TaskType = "crm-import", Title = work.Title,
            TargetType = "activity", TargetId = activity.Id, AssignedOn = DateOnly.FromDateTime(now.Date) };
        db.AddRange(work, activity, link, assignment); await db.SaveChangesAsync();
        var inbound = new CrmCanonicalActivity("test", "default", link.ExternalId, JsonSerializer.SerializeToElement(new { }), now, now,
            "task", work.Title, now, null, null, null, null, null, "Not Started", null, []) { Description = work.Reason };
        var repository = new SalesCrmRepositoryFactory().Create(db);
        await repository.UpsertAsync(inbound, Guid.NewGuid(), 20, default); await db.SaveChangesAsync();
        var baseline = link.LastOutboundTaskProjectionJson;
        var question = new SalesTaskFeedback(Guid.NewGuid(), "question", "Welche Unterlagen fehlen?");
        await SalesTaskPlanningService.RecordFeedbackAsync(db, assignment.Id, member, "Employee", question, now, default);
        check(work.Status == "open" && work.Reason!.Contains(question.Text) && activity.Description == work.Reason,
            "A question is an attributed task note and leaves the task open.");
        check(link.LastOutboundTaskProjectionJson == baseline, "Local feedback remains pending for outbound sync.");
        await SalesTaskPlanningService.RecordFeedbackAsync(db, assignment.Id, member, "Employee", question, now, default);
        check(await db.SalesWorkItemEvents.CountAsync() == 1, "Retrying feedback cannot duplicate a note.");
        await repository.UpsertAsync(inbound, Guid.NewGuid(), 20, default); await db.SaveChangesAsync();
        check(work.Reason!.Contains(question.Text), "An unchanged incoming CRM echo preserves pending local notes.");
        await repository.UpsertAsync(inbound with { Subject = "CRM changed title" }, Guid.NewGuid(), 20, default);
        await db.SaveChangesAsync();
        check(work.Title == "CRM changed title" && work.Reason!.Contains(question.Text),
            "An incoming title change is applied without overwriting a different locally changed field.");
        var local = CrmTaskFields.Read(link.LastOutboundTaskProjectionJson)! with { Description = work.Reason };
        check(CrmTaskFields.Changed(CrmTaskFields.Read(link.LastOutboundTaskProjectionJson), local).SequenceEqual(["Description"]),
            "Outbound patch contains only the locally changed description.");
        var complete = new SalesTaskFeedback(Guid.NewGuid(), "complete", "Unterlagen geprüft.");
        var denied = false;
        try { await SalesTaskPlanningService.RecordFeedbackAsync(db, assignment.Id, Guid.NewGuid(), "Other", complete, now, default); }
        catch (UnauthorizedAccessException) { denied = true; }
        check(denied && work.Status == "open", "Only the assigned employee may submit feedback.");
        work.Origin = "rule"; await db.SaveChangesAsync();
        var rejected = false;
        try { await SalesTaskPlanningService.RecordFeedbackAsync(db, assignment.Id, member, "Employee", complete, now, default); }
        catch (ArgumentException) { rejected = true; }
        check(rejected && work.Status == "open", "The API rejects manual feedback on rule-owned tasks.");
        work.Origin = "crm"; await db.SaveChangesAsync();
        await SalesTaskPlanningService.RecordFeedbackAsync(db, assignment.Id, member, "Employee", complete, now, default);
        check(work.Status == "completed" && activity.Result == "Completed" && assignment.CrmCompletedAt == now
            && work.Reason!.Contains(complete.Text), "Completion and comment are saved together for outbound sync.");
        local = local with { Description = work.Reason, Status = activity.Result };
        check(CrmTaskFields.Changed(CrmTaskFields.Read(link.LastOutboundTaskProjectionJson), local).ToHashSet()
            .SetEquals(["Description", "Status"]), "Completing sends status and comment, without rewriting other CRM fields.");
        // No conflict checks: an actual incoming change to the same field is simply applied.
        await repository.UpsertAsync(inbound with { Subject = work.Title, Description = "New CRM note", Result = "In Progress" }, Guid.NewGuid(), 20, default);
        await db.SaveChangesAsync();
        check(work.Reason == "New CRM note" && work.Status == "open" && assignment.CrmCompletedAt == null,
            "Actual CRM field changes overwrite local values without timestamp arbitration.");
        check(CrmTaskFields.Changed(CrmTaskFields.Read(link.LastOutboundTaskProjectionJson),
            CrmTaskFields.Incoming(inbound with { Subject = work.Title, Description = "New CRM note", Result = "In Progress" })).Length == 0,
            "Applied CRM changes do not echo back as outbound changes.");
        ((IPlatformTenantDbContext)db).SetPlatformTenant(Guid.NewGuid(), true);
        var hidden = false;
        try { await SalesTaskPlanningService.RecordFeedbackAsync(db, assignment.Id, member, "Employee", complete, now, default); }
        catch (KeyNotFoundException) { hidden = true; }
        check(hidden, "Feedback lookup is tenant isolated.");
        await using var schemaDb = new SalesPlattformDbContext(new DbContextOptionsBuilder<SalesPlattformDbContext>()
            .UseNpgsql("Host=127.0.0.1;Database=unused_schema_check;Username=unused").Options);
        check(!schemaDb.Database.HasPendingModelChanges(), "Task feedback fields are represented in the migration snapshot.");
    }
}

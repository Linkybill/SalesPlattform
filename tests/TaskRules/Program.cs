using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using IdentityPlatform.Shared.Database;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;
using SalesPlattform.Backend.Services;

var checks = 0;
void Check(bool ok, string message) { if (!ok) throw new Exception(message); checks++; }
async Task Reject<T>(Func<Task> action) where T : Exception
{ try { await action(); } catch (T) { checks++; return; } throw new Exception($"Expected {typeof(T).Name}"); }
var tenant = Guid.NewGuid();
var otherTenant = Guid.NewGuid();
var now = DateTimeOffset.UtcNow;
var options = new DbContextOptionsBuilder<SalesPlattformDbContext>()
    .UseNpgsql("Host=127.0.0.1;Port=55441;Database=sales_rules_test;Username=postgres;Password=synthetic-rules-test").Options;
SalesPlattformDbContext Open(Guid id)
{ var db = new SalesPlattformDbContext(options); ((IPlatformTenantDbContext)db).SetPlatformTenant(id, true); return db; }
await using var db = Open(tenant);
await GenerationMigrationChecks.Run(db, Check);
await db.Database.MigrateAsync();
var pipeline = new SalesPipeline { Id = Guid.NewGuid(), TenantId = tenant, Key = "customers", Name = "Bestandskunden" };
var stage = new SalesPipelineStage { Id = Guid.NewGuid(), TenantId = tenant, PipelineId = pipeline.Id, Key = "follow-up", Name = "Nachfassen", StageType = "open" };
var customer = new SalesCustomer { Id = Guid.NewGuid(), TenantId = tenant, Name = "Testkunde", Industry = "Handel", LastContactAt = now.AddDays(-45) };
db.AddRange(pipeline, stage, customer);
SalesDeal Deal(string name, string status = "open") => new() { Id = Guid.NewGuid(), TenantId = tenant,
    Name = name, PipelineId = pipeline.Id, PipelineStageId = stage.Id, CustomerId = customer.Id, Status = status };
var deal = Deal("Passender Deal");
var closed = Deal("Abgeschlossen", "closed_won");
var removed = Deal("Gelöscht"); removed.SourceDeletedAt = now;
db.AddRange(deal, closed, removed);
var lead = new SalesLead { Id = Guid.NewGuid(), TenantId = tenant, Name = "Kaltkontakt", Phone = "123", Industry = "Handel" };
var blocked = new SalesLead { Id = Guid.NewGuid(), TenantId = tenant, Name = "Gesperrt", Status = "do_not_contact", Phone = "123" };
db.AddRange(lead, blocked);
await db.SaveChangesAsync();
var configuration = new TaskRuleConfiguration("deal", "follow-up", "Bestandskunde anrufen", 75,
    [[new("pipeline", "eq", pipeline.Id.ToString()), new("stage", "eq", stage.Id.ToString()), new("lastContact", "olderThan", "30")]]);
var saved = await TaskRuleService.SaveToDatabaseAsync(db, null, new("Kunden nachfassen", 0, configuration), "tester", default);
Check(!saved.Enabled && saved.Version == 1, "New rules are inactive drafts.");
var rule = await db.SalesRuleDefinitions.SingleAsync(r => r.Id == saved.Id);
Check(await TaskRuleEngine.Query(db, configuration, now).CountAsync() == 1, "Pipeline, stage and customer contact filters execute in PostgreSQL, excluding closed/deleted targets.");
Check(await TaskRuleEngine.Available(db, rule, configuration, now).CountAsync() == 1, "Preview sees one eligible new task.");
Check(!await db.SalesWorkItems.AnyAsync(), "Preview is read only.");
Check(await TaskRuleEngine.MaterializeAsync(db, now, default) == 0, "Drafts never generate work.");

var orConfig = configuration with { Groups = [[new("industry", "eq", "missing")], [new("status", "eq", "open")]] };
Check(await TaskRuleEngine.Query(db, orConfig, now).CountAsync() == 1, "OR groups work in SQL.");
var noContact = configuration with { Source = "lead", Category = "cold-call", Groups = [[new("lastContact", "missing", ""), new("phone", "present", "")]] };
Check(await TaskRuleEngine.Query(db, noContact, now).CountAsync() == 1, "Lead phone/contact selection excludes blocked leads.");
Check(await TaskRuleEngine.Query(db, noContact with { Groups = [[new("lastContact", "olderThan", "1")]] }, now).CountAsync() == 0, "Missing contact is not an old contact.");
Check(await TaskRuleEngine.Query(db, noContact with { Groups = [[new("industry", "eq", "Handel' OR 1=1 --")]] }, now).CountAsync() == 0, "Filter values remain data, not SQL.");
await Reject<ArgumentException>(() => { TaskRuleEngine.Validate(configuration with { Groups = [[new("sql", "eq", "1=1")]] }); return Task.CompletedTask; });
await Reject<ArgumentException>(() => { TaskRuleEngine.Validate(noContact with { Groups = [[new("pipeline", "eq", pipeline.Id.ToString())]] }); return Task.CompletedTask; });
await Reject<ArgumentException>(() => { TaskRuleEngine.Validate(configuration with { Groups = [] }); return Task.CompletedTask; });

await using (var other = Open(otherTenant))
{
    Check(await TaskRuleEngine.Query(other, configuration, now).CountAsync() == 0, "Queries cannot read another tenant's data.");
    Check(!await other.SalesRuleDefinitions.AnyAsync(), "Rule definitions are tenant isolated.");
    await Reject<KeyNotFoundException>(() => TaskRuleService.SaveToDatabaseAsync(other, saved.Id, new("Wrong tenant", 1, noContact), "other", default));
    await Reject<ArgumentException>(() => TaskRuleEngine.ValidateReferencesAsync(other, configuration, default));
}
await Reject<TaskRuleConflictException>(() => TaskRuleService.SaveToDatabaseAsync(db, saved.Id, new("Old version", 0, configuration), "tester", default));

var protector = new EphemeralDataProtectionProvider();
var service = new TaskRuleService(null!, null!, protector);
var token = protector.CreateProtector("Sales.TaskRules.Preview.v1").Protect(JsonSerializer.Serialize(new {
    Tenant = tenant, Subject = "tester", Id = rule.Id, Version = rule.Version,
    Hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rule.Name + "\n" + rule.Description + "\n" + rule.ParametersJson))), Expires = now.AddMinutes(10)
}));
service.ValidateProof(token, rule, tenant, "tester", now); checks++;
await Reject<TaskRuleConflictException>(() => { service.ValidateProof(token, rule, otherTenant, "tester", now); return Task.CompletedTask; });
await Reject<TaskRuleConflictException>(() => { service.ValidateProof(token, rule, tenant, "other", now); return Task.CompletedTask; });
await Reject<TaskRuleConflictException>(() => { service.ValidateProof(token, rule, tenant, "tester", now.AddMinutes(11)); return Task.CompletedTask; });
await Reject<TaskRuleConflictException>(() => { service.ValidateProof("tampered", rule, tenant, "tester", now); return Task.CompletedTask; });

await TaskRuleDefaults.EnsureAsync(db, default);
foreach (var seeded in await db.SalesRuleDefinitions.Where(r => r.Code.StartsWith("DEFAULT-")).ToArrayAsync()) seeded.IsEnabled = false;
rule.IsEnabled = true; await db.SaveChangesAsync();
Check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now, default) == 0 && await db.SalesWorkItems.CountAsync() == 1 && !await db.SalesTaskAssignments.AnyAsync(), "An active filter creates its task pool even without any distribution plan.");
Check(await TaskRuleEngine.MaterializeAsync(db, now, default) == 0, "Repeated independent generation is idempotent.");
Check(await TaskRuleEngine.MaterializeAsync(db, now, default, new HashSet<string> { rule.Code }) == 0, "An explicit filter selection cannot duplicate the existing pool.");
Check(await TaskRuleEngine.MaterializeAsync(db, now, default, new HashSet<string> { rule.Code }) == 0, "Repeated evaluation does not duplicate tasks.");
Check(await TaskRuleEngine.Available(db, rule, configuration, now).CountAsync() == 0, "Existing task is excluded from potential new tasks.");
var work = await db.SalesWorkItems.SingleAsync();
Check(work.SourceRuleCode == rule.Code && work.WorkItemType == "custom-task:" + rule.Code && work.Relations.Single().TargetId == deal.Id, "Task retains stable rule and deal identity.");
Check(await db.SalesWorkItemEvents.AnyAsync(e => e.WorkItemId == work.Id), "Creation captures rule configuration for traceability.");
var second = await TaskRuleService.SaveToDatabaseAsync(db, null, new("Überlappung", 0, configuration with { Priority = 10 }), "tester", default);
var secondEntity = await db.SalesRuleDefinitions.SingleAsync(r => r.Id == second.Id);
secondEntity.IsEnabled = true; await db.SaveChangesAsync();
Check(await TaskRuleEngine.MaterializeAsync(db, now, default, new HashSet<string> { secondEntity.Code }) == 1, "An independent matching rule creates its own task for the same deal.");
Check(await TaskRuleEngine.MaterializeAsync(db, now, default, new HashSet<string> { secondEntity.Code }) == 0, "The second rule still deduplicates its own occurrence.");

var member = Guid.NewGuid();
db.SalesTaskGoalPlans.Add(new SalesTaskGoalPlan { Id = Guid.NewGuid(), TenantId = tenant, MembershipId = member,
    Name = "Testziele", Configuration = JsonSerializer.Serialize(new SalesTaskGoalConfiguration(
        [new DailyTaskGoal(rule.Code, 1), new DailyTaskGoal(secondEntity.Code, 1)], [])) });
await db.SaveChangesAsync();
Check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now, default) == 2, "Both rules assign their distinct tasks for the same deal and day.");
Check(await SalesTaskPlanningService.DistributeToDatabaseAsync(db, now, default) == 0, "Repeated distribution does not duplicate assignments.");
var distributed = await db.SalesTaskAssignments.ToArrayAsync();
Check(distributed.Length == 2 && distributed.Select(a => a.WorkItemId).Distinct().Count() == 2
    && distributed.All(a => a.MembershipId == member && a.TargetId == deal.Id), "Each assignment keeps its own work item and the same deal.");
Check(distributed.All(a => a.TaskType == a.RuleCode) && distributed.Select(a => a.RuleCode).ToHashSet().SetEquals([rule.Code, secondEntity.Code]),
    "Automatic assignment persists each originating custom rule and uses it as the category.");
var updated = await TaskRuleService.SaveToDatabaseAsync(db, rule.Id, new("Geändert", rule.Version, configuration), "tester", default);
Check(!updated.Enabled && updated.Version == 2, "Editing disables the rule and increments its revision.");
await Reject<TaskRuleConflictException>(() => { service.ValidateProof(token, rule, tenant, "tester", now); return Task.CompletedTask; });
await TaskRuleEngine.MaterializeAsync(db, now, default);
Check(work.Status == "resolved", "Deactivation closes assigned rule cases too.");
deal.SourceDeletedAt = now; await db.SaveChangesAsync();
await TaskRuleEngine.MaterializeAsync(db, now, default);
Check(work.Status == "resolved", "Deleted targets resolve even previously assigned custom tasks.");

var version = rule.Version;
async Task<bool> ConcurrentSave(string name)
{
    await using var concurrent = Open(tenant);
    await using var transaction = await SalesTaskPlanningService.LockAsync(concurrent, default);
    try
    {
        await TaskRuleService.SaveToDatabaseAsync(concurrent, rule.Id, new(name, version, configuration), "tester", default);
        await transaction!.CommitAsync(); return true;
    }
    catch (TaskRuleConflictException) { return false; }
}
Check((await Task.WhenAll(ConcurrentSave("Änderung A"), ConcurrentSave("Änderung B"))).Count(success => success) == 1,
    "Concurrent edits under the tenant lock permit only one writer for a version.");

var leadRule = await TaskRuleService.SaveToDatabaseAsync(db, null, new("Kaltkontakte", 0, noContact), "tester", default);
var leadEntity = await db.SalesRuleDefinitions.SingleAsync(r => r.Id == leadRule.Id);
leadEntity.IsEnabled = true; await db.SaveChangesAsync();
Check(await TaskRuleEngine.MaterializeAsync(db, now, default, new HashSet<string> { leadEntity.Code }) == 1, "Lead rule creates a task without a pipeline.");
lead.Phone = null; await db.SaveChangesAsync();
await TaskRuleEngine.MaterializeAsync(db, now, default);
var leadWork = await db.SalesWorkItems.SingleAsync(w => w.SourceRuleCode == leadEntity.Code);
Check(leadWork.Status == "resolved", "Unassigned tasks are resolved when the rule stops matching.");
lead.Phone = "123"; await db.SaveChangesAsync();
Check(await TaskRuleEngine.MaterializeAsync(db, now, default, new HashSet<string> { leadEntity.Code }) == 0, "Closed rule-target occurrences are not silently reopened.");
var high = await TaskRuleService.SaveToDatabaseAsync(db, null, new("Vorrang", 0, configuration with { Priority = 95 }), "tester", default);
var highEntity = await db.SalesRuleDefinitions.SingleAsync(r => r.Id == high.Id);
highEntity.IsEnabled = true;
db.SalesDeals.AddRange(Enumerable.Range(1, 501).Select(i => Deal($"Stapel {i}")));
await db.SaveChangesAsync();
var batchRules = new HashSet<string> { highEntity.Code, secondEntity.Code };
var existingSecondCount = await db.SalesWorkItems.CountAsync(w => w.SourceRuleCode == secondEntity.Code);
Check(await TaskRuleEngine.MaterializeAsync(db, now, default, batchRules) == 1000, "Each matching rule creates up to 500 tasks in the same run.");
Check(await db.SalesWorkItems.CountAsync(w => w.SourceRuleCode == highEntity.Code) == 500
    && await db.SalesWorkItems.CountAsync(w => w.SourceRuleCode == secondEntity.Code) == existingSecondCount + 500,
    "The batch limit is applied to each rule separately.");
Check(await TaskRuleEngine.MaterializeAsync(db, now, default, batchRules) == 2, "Each rule continues with its remaining match.");
Check(await db.SalesWorkItems.CountAsync(w => w.SourceRuleCode == highEntity.Code) == 501
    && await db.SalesWorkItems.CountAsync(w => w.SourceRuleCode == secondEntity.Code) == existingSecondCount + 501,
    "Every batch target is created exactly once per rule.");
await Reject<UnauthorizedAccessException>(() => new TaskRuleService(null!,
    new SalesPlattform.Backend.Authorization.TenantAdminAccessService(null!, new Microsoft.AspNetCore.Http.HttpContextAccessor(),
        Microsoft.Extensions.Options.Options.Create(new IdentityPlatform.Shared.ApplicationSettings.ApplicationSettingsOptions())), protector)
    .ListAsync(new System.Security.Claims.ClaimsPrincipal(), default));
Console.WriteLine($"Task rules: {checks} PostgreSQL checks passed (filters, tenant isolation, activation proof, lifecycle and distribution; no CRM calls).");
await using (var defaultsDb = Open(Guid.NewGuid()))
{
    await TaskRuleDefaults.EnsureAsync(defaultsDb, default);
    await TaskRuleDefaults.EnsureAsync(defaultsDb, default);
    var defaults = await defaultsDb.SalesRuleDefinitions.ToArrayAsync();
    Check(defaults.Length == 4 && defaults.Count(r => r.IsEnabled) == 3 && defaults.All(r => !string.IsNullOrWhiteSpace(r.Description)), "Three CRM generators and one disabled historical follow-up definition are seeded idempotently.");
    var changedDefault = defaults.Single(r => r.Code == "DEFAULT-COLD-CALL");
    changedDefault.Name = "Eigener Titel"; changedDefault.Description = "Eigene Beschreibung";
    changedDefault.IsEnabled = false; changedDefault.Version = 7;
    changedDefault.ParametersJson = JsonSerializer.Serialize(TaskRuleEngine.Read(changedDefault) with { Priority = 25 });
    await defaultsDb.SaveChangesAsync();
    await TaskRuleDefaults.EnsureAsync(defaultsDb, default);
    Check(changedDefault.Name == "Eigener Titel" && changedDefault.Description == "Eigene Beschreibung" && !changedDefault.IsEnabled
        && changedDefault.Version == 7 && TaskRuleEngine.Read(changedDefault).Priority == 25, "Seeding preserves edits and deactivation.");
    var deletedDefault = defaults.Single(r => r.Code == "DEFAULT-FOLLOW-UP");
    var originalId = deletedDefault.Id;
    defaultsDb.Remove(deletedDefault); await defaultsDb.SaveChangesAsync();
    await TaskRuleDefaults.EnsureAsync(defaultsDb, default);
    Check(await defaultsDb.SalesRuleDefinitions.CountAsync() == 4 && await defaultsDb.SalesRuleDefinitions.AnyAsync(r => r.Id == originalId), "Missing defaults are repaired with stable IDs.");
    var tenantId = defaultsDb.CurrentTenantId;
    var defaultLead = new SalesLead { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Default-Testlead", Phone = "123" };
    var defaultWork = new SalesWorkItem { Id = Guid.NewGuid(), TenantId = tenantId, Title = "Erstkontakt", WorkItemType = "lead-first-response",
        Status = "open", CreatedAt = now, UpdatedAt = now, DueAt = now, SourceRuleCode = "R-09" };
    defaultWork.WorkItemChainId = defaultWork.Id;
    defaultWork.Relations.Add(new SalesWorkItemRelation { Id = Guid.NewGuid(), TenantId = tenantId, WorkItemId = defaultWork.Id,
        TargetType = "lead", TargetId = defaultLead.Id, RelationRole = "primary" });
    defaultsDb.AddRange(defaultLead, defaultWork, new SalesTaskGoalPlan { Id = Guid.NewGuid(), TenantId = tenantId, MembershipId = Guid.NewGuid(),
        Name = "Datenbankdefinition prüfen", Configuration = JsonSerializer.Serialize(new SalesTaskGoalConfiguration(
            TaskGoalProfileService.Types.Select(t => new DailyTaskGoal(t.Key, 1)).ToArray(), [])) });
    await defaultsDb.SaveChangesAsync();
    Check(await SalesTaskPlanningService.DistributeToDatabaseAsync(defaultsDb, now, default) == 0, "Disabled default prevents category assignment without a hidden code fallback.");
    changedDefault.IsEnabled = true;
    changedDefault.ParametersJson = JsonSerializer.Serialize(TaskRuleEngine.Read(changedDefault) with { Category = "follow-up" });
    await defaultsDb.SaveChangesAsync();
    Check(await TaskRuleEngine.Query(defaultsDb, TaskRuleEngine.Read(changedDefault), now).CountAsync() == 1,
        "Default preview selects CRM leads, not existing work items.");
    Check(await SalesTaskPlanningService.DistributeToDatabaseAsync(defaultsDb, now, default) == 1
        && (await defaultsDb.SalesTaskAssignments.SingleAsync()).TaskType == changedDefault.Code, "Distribution uses the stable rule as category.");
    Check((await defaultsDb.SalesTaskAssignments.SingleAsync()).RuleCode == changedDefault.Code, "Standard assignment records the matching rule even after category edits.");
    Check(await defaultsDb.SalesWorkItems.CountAsync() == 2 && (await defaultsDb.SalesTaskAssignments.SingleAsync()).WorkItemId != defaultWork.Id, "Default creates a new CRM-based task and leaves the historical workflow task untouched.");
}
await using (var scoped = Open(Guid.NewGuid()))
{
    await TaskRuleDefaults.EnsureAsync(scoped, default);
    var config = TaskRuleDefaults.Definitions.Single(d => d.Code == "DEFAULT-COLD-CALL").Configuration;
    var firstRule = await TaskRuleService.SaveToDatabaseAsync(scoped, null, new("Regel A", 0, config with { Priority = 100, Groups = [[new("industry", "eq", "A"), new("phone", "present", "")]] }), "test", default);
    var secondRule = await TaskRuleService.SaveToDatabaseAsync(scoped, null, new("Regel B", 0, config with { Priority = 90, Groups = [[new("industry", "eq", "B"), new("phone", "present", "")]] }), "test", default);
    foreach (var entity in await scoped.SalesRuleDefinitions.ToArrayAsync()) entity.IsEnabled = true;
    var profile = await TaskGoalProfileService.SaveToDatabaseAsync(scoped, null,
        new("Zwei Regeln derselben Kategorie", null, [new(firstRule.Code, null, null, 1, null), new(secondRule.Code, null, null, 1, null)], null), default);
    Check(profile.Items.Length == 2 && profile.Items.All(i => i.DailyTarget == 1), "Profiles store separate quantities for two rules in the same category.");
    await Reject<ArgumentException>(() => TaskGoalProfileService.SaveToDatabaseAsync(scoped, null,
        new("Unbekannte Regel", null, [new("USR-unknown", null, null, 1, null)], null), default));
    var person = Guid.NewGuid(); var outside = Guid.NewGuid(); var day = SalesTaskPlanningService.LocalDay(now);
    var team = new[] { new SalesTeamUser(person, "person@test"), new SalesTeamUser(outside, "outside@test") };
    await SalesTaskPlanningService.SaveToDatabaseAsync(scoped, person, null, new("Persönlich", null, null, profile.Id, null, null), team, day, default);
    await SalesTaskPlanningService.SaveToDatabaseAsync(scoped, outside, null, new("Außerhalb", [new("cold-call", 1)], [], null, null, null), team, day, default);
    var periodRole = new SalesTaskRole { Id = Guid.NewGuid(), TenantId = scoped.CurrentTenantId,
        Name = "Zeitraum", NormalizedName = "ZEITRAUM" };
    scoped.AddRange(periodRole, new SalesTaskEmployeeRole { Id = Guid.NewGuid(), TenantId = scoped.CurrentTenantId,
        MembershipId = person, RoleId = periodRole.Id });
    await scoped.SaveChangesAsync();
    var active = await SalesTaskPlanningService.SaveToDatabaseAsync(scoped, null, null,
        new("Nur heute", [new(secondRule.Code, 1)], [], null, day, day, RoleIds: [periodRole.Id]), team, day, default);
    for (var n = 0; n < 9; n++)
    {
        var target = new SalesLead { Id = Guid.NewGuid(), TenantId = scoped.CurrentTenantId, Name = $"Scope {n}", Industry = n % 3 == 0 ? "A" : n % 3 == 1 ? "B" : "C", Phone = "123" };
        var item = new SalesWorkItem { Id = Guid.NewGuid(), TenantId = scoped.CurrentTenantId, Title = "Scope", WorkItemType = "lead-first-response", Status = "open", CreatedAt = now, UpdatedAt = now };
        item.WorkItemChainId = item.Id;
        item.Relations.Add(new SalesWorkItemRelation { Id = Guid.NewGuid(), TenantId = scoped.CurrentTenantId, WorkItemId = item.Id, TargetType = "lead", TargetId = target.Id, RelationRole = "primary" });
        scoped.AddRange(target, item);
    }
    await scoped.SaveChangesAsync();
    Check(await SalesTaskPlanningService.DistributeToDatabaseAsync(scoped, now, default) == 2, "Active period overrides the selected role while personal assignments outside the role still run.");
    Check(await scoped.SalesTaskAssignments.AnyAsync(a => a.MembershipId == person && a.RuleCode == secondRule.Code)
        && !await scoped.SalesTaskAssignments.AnyAsync(a => a.RuleCode == firstRule.Code), "Only the currently effective rule receives the period quantity.");
    Check(await SalesTaskPlanningService.DistributeToDatabaseAsync(scoped, now, default) == 0, "Repeated execution respects quantities per rule.");
    var outsideAssignmentId = await scoped.SalesTaskAssignments.Where(a => a.MembershipId == outside).Select(a => a.Id).SingleAsync();
    await SalesTaskPlanningService.DeactivatePeriodInDatabaseAsync(scoped, active.Id, now, default);
    Check(await SalesTaskPlanningService.DistributeToDatabaseAsync(scoped, now, default) == 2
        && await scoped.SalesTaskAssignments.CountAsync(a => a.MembershipId == person) == 2
        && await scoped.SalesTaskAssignments.AnyAsync(a => a.Id == outsideAssignmentId),
        "Deactivation returns the expired role's work to the pool and applies both personal rules without changing the outside assignment.");
    Check(await SalesTaskPlanningService.DistributeToDatabaseAsync(scoped, now.AddDays(1), default) == 0, "Open work still counts toward each rule's capacity the next day.");
}
await using (var scheduled = Open(Guid.NewGuid()))
{
    var scheduledRule = await TaskRuleService.SaveToDatabaseAsync(scheduled, null, new("Geplante Regel", 0, noContact), "test", default);
    (await scheduled.SalesRuleDefinitions.SingleAsync()).IsEnabled = true;
    await TaskRuleDefaults.EnsureAsync(scheduled, default);
    foreach (var seeded in await scheduled.SalesRuleDefinitions.Where(r => r.Code.StartsWith("DEFAULT-")).ToArrayAsync()) seeded.IsEnabled = false;
    scheduled.SalesLeads.Add(new SalesLead { Id = Guid.NewGuid(), TenantId = scheduled.CurrentTenantId, Name = "Zeitplantest", Phone = "123" });
    var date = SalesTaskPlanningService.LocalDay(now).AddDays(1);
    var plan = new SalesTaskGoalPlan { Id = Guid.NewGuid(), TenantId = scheduled.CurrentTenantId, Name = "Morgen", StartsOn = date, EndsOn = date,
        Audience = [Guid.NewGuid()], Configuration = JsonSerializer.Serialize(new SalesTaskGoalConfiguration([new(scheduledRule.Code, 1)], [])) };
    scheduled.Add(plan); await scheduled.SaveChangesAsync();
    Check(await SalesTaskPlanningService.DistributeToDatabaseAsync(scheduled, now, default) == 0 && await scheduled.SalesWorkItems.CountAsync() == 1 && !await scheduled.SalesTaskAssignments.AnyAsync(), "Future schedules do not assign tasks; active filters already create the pool.");
    plan.DeactivatedAt = now; await scheduled.SaveChangesAsync();
    Check(await SalesTaskPlanningService.DistributeToDatabaseAsync(scheduled, now.AddDays(1), default) == 0 && await scheduled.SalesWorkItems.CountAsync() == 1 && !await scheduled.SalesTaskAssignments.AnyAsync(), "Deactivated schedules leave the generated pool unassigned.");
    plan.DeactivatedAt = null; await scheduled.SaveChangesAsync();
    Check(await SalesTaskPlanningService.DistributeToDatabaseAsync(scheduled, now.AddDays(2), default) == 0 && await scheduled.SalesWorkItems.CountAsync() == 1 && !await scheduled.SalesTaskAssignments.AnyAsync(), "Expired schedules leave the generated pool unassigned.");
    Check(await SalesTaskPlanningService.DistributeToDatabaseAsync(scheduled, now.AddDays(1), default) == 1, "A current schedule generates and assigns its referenced rule without a personal plan.");
}
await using (var switching = Open(Guid.NewGuid()))
{
    var tenantId = switching.CurrentTenantId;
    var original = await TaskRuleService.SaveToDatabaseAsync(switching, null, new("Quellenwechsel", 0, noContact), "test", default);
    var entity = await switching.SalesRuleDefinitions.SingleAsync();
    entity.IsEnabled = true;
    switching.SalesLeads.AddRange(Enumerable.Range(0, 2).Select(n => new SalesLead { Id = Guid.NewGuid(), TenantId = tenantId, Name = $"Wechsel {n}", Phone = "123" }));
    await switching.SaveChangesAsync();
    Check(await TaskRuleEngine.MaterializeAsync(switching, now, default, new HashSet<string> { entity.Code }) == 2, "Source-switch fixture creates two tasks.");
    var generated = await switching.SalesWorkItems.Include(w => w.Relations).OrderBy(w => w.Id).ToArrayAsync();
    switching.SalesTaskAssignments.Add(new SalesTaskAssignment { Id = Guid.NewGuid(), TenantId = tenantId, MembershipId = Guid.NewGuid(),
        WorkItemId = generated[0].Id, TargetType = "lead", TargetId = generated[0].Relations.Single().TargetId,
        TaskType = "cold-call", Title = "Bereits zugewiesen", AssignedOn = SalesTaskPlanningService.LocalDay(now), RuleCode = entity.Code });
    await switching.SaveChangesAsync();
    var selection = TaskRuleDefaults.LegacyDefinitions.Single(d => d.Code == "DEFAULT-COLD-CALL").Configuration;
    await Reject<ArgumentException>(() => TaskRuleService.SaveToDatabaseAsync(switching, entity.Id,
        new("Quellenwechsel", entity.Version, selection), "test", default));
    var changed = await TaskRuleService.SaveToDatabaseAsync(switching, entity.Id,
        new("Umbenannter Filter", entity.Version, noContact with { Source = "customer", Groups = [[new("lastContact", "missing", "")]] }), "test", default);
    Check(!changed.Enabled && changed.Code == original.Code, "Changing CRM source preserves stable filter identity and requires reactivation.");
    entity.IsEnabled = true; await switching.SaveChangesAsync();
    Check(await TaskRuleEngine.MaterializeAsync(switching, now, default) == 0
        && generated[0].Status == "resolved" && generated[1].Status == "resolved", "Source change retires all obsolete cases, including assigned tasks.");

}
var matchers = TaskRuleDefaults.LegacyDefinitions.OrderByDescending(d => d.Configuration.Priority)
    .Select(d => (d.Configuration.Category, Match: TaskRuleEngine.Predicate(d.Configuration, now).Compile())).ToArray();
var equivalenceCases = 0;
foreach (var target in new[] { "lead", "contract", "offer" })
foreach (var type in new[] { "lead-reactivation", "lead-first-response", "call-follow-up", "call-long-runner", "offer-follow-up", "other" })
foreach (var r06 in new[] { false, true })
foreach (var contact in new[] { false, true })
foreach (var phone in new[] { false, true })
foreach (var previous in new[] { false, true })
foreach (var otherStep in new[] { false, true })
foreach (var approval in new[] { false, true })
{
    var row = new TaskRuleRow { TargetType = target, WorkType = type, SourceRule = r06 ? "R-06" : "R-07",
        LastContactAt = target == "lead" && contact ? now : null, Phone = target == "lead" && phone ? "123" : null,
        PreviousStep = previous, OtherStep = !previous && otherStep, RequiresApproval = approval };
    string? old = r06 && target == "contract" && !row.OtherStep ? "renewal-conversation"
        : type == "lead-reactivation" && row.LastContactAt != null && row.Phone != null && !row.OtherStep ? "lead-reactivation-call"
        : type is "lead-first-response" or "call-follow-up" or "call-long-runner" && target == "lead" && row.LastContactAt == null && row.Phone != null && !row.OtherStep ? "cold-call"
        : previous && !approval ? "follow-up"
        : type is "offer-follow-up" or "call-follow-up" or "call-long-runner" && !approval && !row.OtherStep ? "follow-up" : null;
    if (matchers.FirstOrDefault(m => m.Match(row)).Category != old) throw new Exception("Default rules differ from previous category assignment.");
    equivalenceCases++;
}
Check(equivalenceCases == 1152, "All former category branches and precedence combinations are equivalent.");
AssignedSalesTask DisplayTask(string code) => new(Guid.NewGuid(), "cold-call", "Test", null, DateOnly.FromDateTime(now.UtcDateTime), null, null, null, null) { RuleCode = code };
SalesRuleDefinition NavigationRule(string code, string name, bool enabled) => new() { Id = Guid.NewGuid(), TenantId = tenant,
    Code = code, Name = name, AutomationMode = TaskRuleEngine.Mode, IsEnabled = enabled };
var nav = SalesTaskPlanningService.BuildMyRuleNavigation([DisplayTask("A"), DisplayTask("A"), DisplayTask("B")],
    [NavigationRule("A", "Umbenannte Kampagne", true), NavigationRule("B", "Inaktive Kampagne", false), NavigationRule("C", "Leere Kampagne", true), NavigationRule("D", "Inaktiv ohne Aufgaben", false)]);
Check(nav.Single(r => r.Code == "A").Count == 2 && nav.Single(r => r.Code == "A").Title == "Umbenannte Kampagne", "Navigation uses current rule titles and stable codes, not categories.");
Check(nav.Single(r => r.Code == "B").Count == 1 && nav.Single(r => r.Code == "C").Count == 0 && nav.All(r => r.Code != "D"), "Inactive rules with tasks and active empty rules remain visible.");
Check(nav.Sum(r => r.Count) == 3, "Rule counts partition the personal task list without duplicates.");
Check(SalesTaskPlanningService.BuildMyRuleNavigation([DisplayTask("A")],
    [NavigationRule("A", "Bestand", false), NavigationRule("B", "Zugewiesen", true), NavigationRule("C", "Unzugewiesen", true)],
    new HashSet<string> { "B" }).Select(r => r.Code).ToHashSet().SetEquals(["A", "B"]), "Navigation shows effective assigned rules and historical tasks, excluding unrelated active rules.");
Check(SalesTaskPlanningService.BuildMyRuleNavigation([DisplayTask("deleted")], []).Single().Count == 1, "Tasks remain accessible when a rule definition is absent.");
await OwnershipChecks.Run(db, pipeline.Id, stage.Id, Check);
await using (var referenceDb = Open(Guid.NewGuid())) await ReferenceChecks.Run(referenceDb, Check);
await using (var importDb = Open(Guid.NewGuid())) await CrmImportChecks.Run(importDb, Check);
await using (var combinedDb = Open(Guid.NewGuid())) await CombinedRuleChecks.Run(combinedDb, Check);
await using (var generationDb = Open(Guid.NewGuid())) await GenerationChecks.Run(generationDb, Check);
await using (var other = Open(otherTenant))
{
    Check(!await other.SalesTaskAssignments.AnyAsync(a => a.CustomerId != null), "Owner-routed assignments remain tenant isolated.");
    Check(await other.SalesOwnershipReconciliations.AllAsync(s => s.TenantId == otherTenant), "Durable reconciliation state is tenant isolated.");
}
Console.WriteLine($"Including defaults and ownership: {checks} checks passed, plus {equivalenceCases} equivalent category combinations.");

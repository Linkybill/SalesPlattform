using System.Text.Json;
using SalesPlattform.Backend.Integrations.Abstractions;

namespace SalesPlattform.Backend.Services;

internal static class CrmTaskFields
{
    internal static string? Id(string? id) => string.IsNullOrWhiteSpace(id) ? null : id.Trim().Split(':')[^1];
    internal static CrmTaskProjection? Read(string? json)
    {
        try { return json is null ? null : JsonSerializer.Deserialize<CrmTaskProjection>(json); }
        catch (JsonException) { return null; }
    }
    internal static CrmTaskProjection Incoming(CrmCanonicalActivity record)
    {
        var target = record.Relations.FirstOrDefault();
        return new(record.Subject ?? "CRM-Aufgabe", string.IsNullOrWhiteSpace(record.Description) ? null : record.Description, Id(record.OwnerExternalId),
            target?.EntityType, Id(target?.ExternalId)) {
            Status = record.Result ?? "Not Started", DueDate = record.TaskDueAt?.ToString("yyyy-MM-dd") };
    }
    internal static string[] Changed(CrmTaskProjection? before, CrmTaskProjection after)
    {
        var fields = new List<string>();
        if (before is null || before.Subject != after.Subject) fields.Add("Subject");
        if (before is null || before.Description != after.Description) fields.Add("Description");
        if (before is null || before.OwnerExternalId != after.OwnerExternalId) fields.Add("OwnerExternalId");
        if (before is null || before.TargetEntityType != after.TargetEntityType || before.TargetExternalId != after.TargetExternalId) fields.Add("TargetExternalId");
        if (before is null || before.Status != after.Status || before.Completed != after.Completed) fields.Add("Status");
        if (before is null || before.DueDate != after.DueDate) fields.Add("DueDate");
        return fields.ToArray();
    }
}

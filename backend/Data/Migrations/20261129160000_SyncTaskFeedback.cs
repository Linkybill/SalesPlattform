using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace SalesPlattform.Backend.Data.Migrations;

[DbContext(typeof(SalesPlattformDbContext))]
[Migration("20261129160000_SyncTaskFeedback")]
public sealed class SyncTaskFeedback : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>("Description", "sales_activities", type: "text", nullable: true);
        migrationBuilder.AddColumn<DateTimeOffset>("TaskDueAt", "sales_activities", type: "timestamp with time zone", nullable: true);
        // Preserve already imported task descriptions before the first local comment is appended.
        migrationBuilder.Sql("""
            UPDATE sales_activities a
            SET "Description" = r."PayloadJson"->>'Description',
                "TaskDueAt" = CASE WHEN NULLIF(r."PayloadJson"->>'Due_Date', '') IS NOT NULL THEN a."OccurredAt" ELSE NULL END
            FROM integration_entity_links l
            JOIN integration_raw_records r ON r."TenantId" = l."TenantId" AND r."ProviderKey" = l."ProviderKey"
                AND r."ConnectionKey" = l."ConnectionKey" AND r."EntityType" = l."EntityType" AND r."ExternalId" = l."ExternalId"
            WHERE l."TenantId" = a."TenantId" AND l."InternalEntityId" = a."Id" AND l."InternalEntityType" = 'activity'
                AND l."ProviderKey" = 'zoho' AND a."ActivityType" = 'task';
            UPDATE sales_work_items w SET "Reason" = a."Description"
            FROM integration_entity_links l JOIN sales_activities a ON a."TenantId" = l."TenantId" AND a."Id" = l."InternalEntityId"
            WHERE l."TenantId" = w."TenantId" AND l."WorkItemId" = w."Id" AND w."Origin" <> 'rule'
                AND a."ActivityType" = 'task' AND NULLIF(w."Reason", '') IS NULL;
            """);
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn("Description", "sales_activities");
        migrationBuilder.DropColumn("TaskDueAt", "sales_activities");
    }
}

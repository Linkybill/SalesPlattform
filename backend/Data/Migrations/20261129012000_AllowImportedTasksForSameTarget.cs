using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace SalesPlattform.Backend.Data.Migrations;

[DbContext(typeof(SalesPlattformDbContext))]
[Migration("20261129012000_AllowImportedTasksForSameTarget")]
public sealed class AllowImportedTasksForSameTarget : Migration
{
    private const string Index = "IX_sales_task_assignments_TenantId_AssignedOn_TargetType_Targe~";
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(Index, "sales_task_assignments");
        migrationBuilder.CreateIndex(Index, "sales_task_assignments",
            new[] { "TenantId", "AssignedOn", "TargetType", "TargetId" }, unique: true,
            filter: "\"RuleScope\" IS DISTINCT FROM 'crm'");
        // The unique (TenantId, WorkItemId) index still prevents multiple recipients per task.
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(Index, "sales_task_assignments");
        migrationBuilder.CreateIndex(Index, "sales_task_assignments",
            new[] { "TenantId", "AssignedOn", "TargetType", "TargetId" }, unique: true);
    }
}

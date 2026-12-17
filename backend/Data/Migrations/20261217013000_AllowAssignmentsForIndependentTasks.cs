using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace SalesPlattform.Backend.Data.Migrations;

[DbContext(typeof(SalesPlattformDbContext))]
[Migration("20261217013000_AllowAssignmentsForIndependentTasks")]
public sealed class AllowAssignmentsForIndependentTasks : Migration
{
    private const string Index = "IX_sales_task_assignments_TenantId_AssignedOn_TargetType_Targe~";
    private const string Table = "sales_task_assignments";

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(Index, Table);
        migrationBuilder.CreateIndex(Index, Table, ["TenantId", "AssignedOn", "TargetType", "TargetId"]);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(Index, Table);
        migrationBuilder.CreateIndex(Index, Table, ["TenantId", "AssignedOn", "TargetType", "TargetId"],
            unique: true, filter: "\"RuleScope\" IS DISTINCT FROM 'crm'");
    }
}

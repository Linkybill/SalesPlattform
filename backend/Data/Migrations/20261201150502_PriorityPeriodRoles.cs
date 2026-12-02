using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalesPlattform.Backend.Data.Migrations
{
    /// <inheritdoc />
    public partial class PriorityPeriodRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_sales_task_goal_plans_TenantId_Id",
                table: "sales_task_goal_plans",
                columns: new[] { "TenantId", "Id" });

            migrationBuilder.CreateTable(
                name: "sales_task_plan_roles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sales_task_plan_roles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sales_task_plan_roles_sales_task_goal_plans_TenantId_PlanId",
                        columns: x => new { x.TenantId, x.PlanId },
                        principalTable: "sales_task_goal_plans",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_sales_task_plan_roles_sales_task_roles_TenantId_RoleId",
                        columns: x => new { x.TenantId, x.RoleId },
                        principalTable: "sales_task_roles",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sales_task_priority_states",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MembershipId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sales_task_priority_states", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_sales_task_plan_roles_TenantId_PlanId_RoleId",
                table: "sales_task_plan_roles",
                columns: new[] { "TenantId", "PlanId", "RoleId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sales_task_plan_roles_TenantId_RoleId",
                table: "sales_task_plan_roles",
                columns: new[] { "TenantId", "RoleId" });

            migrationBuilder.CreateIndex(
                name: "IX_sales_task_priority_states_TenantId_MembershipId",
                table: "sales_task_priority_states",
                columns: new[] { "TenantId", "MembershipId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sales_task_plan_roles");

            migrationBuilder.DropTable(
                name: "sales_task_priority_states");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_sales_task_goal_plans_TenantId_Id",
                table: "sales_task_goal_plans");
        }
    }
}

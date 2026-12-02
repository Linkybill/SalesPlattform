using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalesPlattform.Backend.Data.Migrations
{
    /// <inheritdoc />
    public partial class CentralTaskRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "RoleId",
                table: "sales_task_goal_profiles",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RoleId",
                table: "sales_task_employee_roles",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "sales_task_roles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Revision = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sales_task_roles", x => x.Id);
                    table.UniqueConstraint("AK_sales_task_roles_TenantId_Id", x => new { x.TenantId, x.Id });
                });

            migrationBuilder.Sql("""
                INSERT INTO sales_task_roles ("Id", "TenantId", "Name", "NormalizedName", "Revision")
                SELECT gen_random_uuid(), "TenantId", min(trim("Role")), upper(trim("Role")), gen_random_uuid()
                FROM (
                    SELECT "TenantId", "Role" FROM sales_task_goal_profiles
                    UNION ALL SELECT "TenantId", "Role" FROM sales_task_employee_roles
                ) old_roles WHERE "Role" IS NOT NULL AND trim("Role") <> ''
                GROUP BY "TenantId", upper(trim("Role"));
                UPDATE sales_task_goal_profiles p SET "RoleId" = r."Id"
                FROM sales_task_roles r WHERE p."TenantId" = r."TenantId" AND upper(trim(p."Role")) = r."NormalizedName";
                DELETE FROM sales_task_employee_roles WHERE trim("Role") = '';
                UPDATE sales_task_employee_roles e SET "RoleId" = r."Id"
                FROM sales_task_roles r WHERE e."TenantId" = r."TenantId" AND upper(trim(e."Role")) = r."NormalizedName";
                """);

            migrationBuilder.DropColumn(
                name: "Role",
                table: "sales_task_goal_profiles");

            migrationBuilder.DropColumn(
                name: "Role",
                table: "sales_task_employee_roles");

            migrationBuilder.CreateIndex(
                name: "IX_sales_task_goal_profiles_TenantId_RoleId",
                table: "sales_task_goal_profiles",
                columns: new[] { "TenantId", "RoleId" });

            migrationBuilder.CreateIndex(
                name: "IX_sales_task_employee_roles_TenantId_RoleId",
                table: "sales_task_employee_roles",
                columns: new[] { "TenantId", "RoleId" });

            migrationBuilder.CreateIndex(
                name: "IX_sales_task_roles_TenantId_NormalizedName",
                table: "sales_task_roles",
                columns: new[] { "TenantId", "NormalizedName" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_sales_task_employee_roles_sales_task_roles_TenantId_RoleId",
                table: "sales_task_employee_roles",
                columns: new[] { "TenantId", "RoleId" },
                principalTable: "sales_task_roles",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_sales_task_goal_profiles_sales_task_roles_TenantId_RoleId",
                table: "sales_task_goal_profiles",
                columns: new[] { "TenantId", "RoleId" },
                principalTable: "sales_task_roles",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_sales_task_employee_roles_sales_task_roles_TenantId_RoleId",
                table: "sales_task_employee_roles");

            migrationBuilder.DropForeignKey(
                name: "FK_sales_task_goal_profiles_sales_task_roles_TenantId_RoleId",
                table: "sales_task_goal_profiles");

            migrationBuilder.AddColumn<string>(
                name: "Role",
                table: "sales_task_goal_profiles",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Role",
                table: "sales_task_employee_roles",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");
            migrationBuilder.Sql("""
                UPDATE sales_task_goal_profiles p SET "Role" = r."Name"
                FROM sales_task_roles r WHERE p."TenantId" = r."TenantId" AND p."RoleId" = r."Id";
                UPDATE sales_task_employee_roles e SET "Role" = r."Name"
                FROM sales_task_roles r WHERE e."TenantId" = r."TenantId" AND e."RoleId" = r."Id";
                """);

            migrationBuilder.DropTable(
                name: "sales_task_roles");

            migrationBuilder.DropIndex(
                name: "IX_sales_task_goal_profiles_TenantId_RoleId",
                table: "sales_task_goal_profiles");

            migrationBuilder.DropIndex(
                name: "IX_sales_task_employee_roles_TenantId_RoleId",
                table: "sales_task_employee_roles");

            migrationBuilder.DropColumn(
                name: "RoleId",
                table: "sales_task_goal_profiles");

            migrationBuilder.DropColumn(
                name: "RoleId",
                table: "sales_task_employee_roles");


        }
    }
}

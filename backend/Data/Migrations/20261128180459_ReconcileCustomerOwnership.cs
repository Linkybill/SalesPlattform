using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalesPlattform.Backend.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReconcileCustomerOwnership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "MembershipId",
                table: "sales_task_assignments",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<string>(
                name: "AssignmentIssue",
                table: "sales_task_assignments",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AssignmentOwnerId",
                table: "sales_task_assignments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CustomerId",
                table: "sales_task_assignments",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "sales_ownership_reconciliation",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<Guid>(type: "uuid", nullable: false),
                    CompletedRevision = table.Column<Guid>(type: "uuid", nullable: true),
                    CheckedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sales_ownership_reconciliation", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_sales_task_assignments_TenantId_CustomerId",
                table: "sales_task_assignments",
                columns: new[] { "TenantId", "CustomerId" });

            migrationBuilder.CreateIndex(
                name: "IX_sales_ownership_reconciliation_TenantId",
                table: "sales_ownership_reconciliation",
                column: "TenantId",
                unique: true);
            migrationBuilder.Sql("""
                ALTER TABLE sales_ownership_reconciliation ENABLE ROW LEVEL SECURITY;
                CREATE POLICY sales_ownership_tenant ON sales_ownership_reconciliation
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::uuid);
                CREATE FUNCTION request_sales_ownership() RETURNS trigger LANGUAGE plpgsql AS $$
                DECLARE tenant uuid;
                BEGIN
                    tenant := CASE WHEN TG_OP = 'DELETE' THEN OLD."TenantId" ELSE NEW."TenantId" END;
                    INSERT INTO sales_ownership_reconciliation ("Id", "TenantId", "Revision")
                    VALUES (tenant, tenant, gen_random_uuid())
                    ON CONFLICT ("TenantId") DO UPDATE SET "Revision" = EXCLUDED."Revision";
                    RETURN NULL;
                END;
                $$;
                CREATE TRIGGER ownership_request AFTER INSERT OR UPDATE OF "OwnerId", "IsActive", "SourceDeletedAt" OR DELETE ON sales_customers
                    FOR EACH ROW EXECUTE FUNCTION request_sales_ownership();
                CREATE TRIGGER ownership_request AFTER INSERT OR UPDATE OF "Status", "CustomerId", "SourceDeletedAt" OR DELETE ON sales_deals
                    FOR EACH ROW EXECUTE FUNCTION request_sales_ownership();
                CREATE TRIGGER ownership_request AFTER INSERT OR UPDATE OF "CustomerId" OR DELETE ON sales_leads
                    FOR EACH ROW EXECUTE FUNCTION request_sales_ownership();
                CREATE TRIGGER ownership_request AFTER INSERT OR UPDATE OF "CustomerId" OR DELETE ON sales_contracts
                    FOR EACH ROW EXECUTE FUNCTION request_sales_ownership();
                CREATE TRIGGER ownership_request AFTER INSERT OR UPDATE OF "CustomerId" OR DELETE ON sales_offers
                    FOR EACH ROW EXECUTE FUNCTION request_sales_ownership();
                CREATE TRIGGER ownership_request AFTER INSERT OR UPDATE OF "CustomerId" OR DELETE ON sales_orders
                    FOR EACH ROW EXECUTE FUNCTION request_sales_ownership();
                CREATE TRIGGER ownership_request AFTER INSERT OR UPDATE OF "CustomerId" OR DELETE ON sales_invoices
                    FOR EACH ROW EXECUTE FUNCTION request_sales_ownership();
                CREATE TRIGGER ownership_request AFTER INSERT OR UPDATE OF "CustomerId" OR DELETE ON sales_service_cases
                    FOR EACH ROW EXECUTE FUNCTION request_sales_ownership();
                CREATE TRIGGER ownership_request AFTER INSERT OR UPDATE OF "IsActive", "SourceDeletedAt" OR DELETE ON sales_owners
                    FOR EACH ROW EXECUTE FUNCTION request_sales_ownership();
                CREATE TRIGGER ownership_request AFTER INSERT OR UPDATE OF "TargetType", "TargetId" OR DELETE ON sales_task_assignments
                    FOR EACH ROW EXECUTE FUNCTION request_sales_ownership();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Do not invent an assignee for unresolved tasks when rolling back.
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS (SELECT 1 FROM sales_task_assignments WHERE "MembershipId" IS NULL) THEN
                        RAISE EXCEPTION 'Resolve unassigned customer tasks before rolling back ownership migration';
                    END IF;
                END $$;
                DROP TRIGGER ownership_request ON sales_customers;
                DROP TRIGGER ownership_request ON sales_deals;
                DROP TRIGGER ownership_request ON sales_leads;
                DROP TRIGGER ownership_request ON sales_contracts;
                DROP TRIGGER ownership_request ON sales_offers;
                DROP TRIGGER ownership_request ON sales_orders;
                DROP TRIGGER ownership_request ON sales_invoices;
                DROP TRIGGER ownership_request ON sales_service_cases;
                DROP TRIGGER ownership_request ON sales_owners;
                DROP TRIGGER ownership_request ON sales_task_assignments;
                DROP FUNCTION request_sales_ownership();
                """);
            migrationBuilder.DropTable(
                name: "sales_ownership_reconciliation");

            migrationBuilder.DropIndex(
                name: "IX_sales_task_assignments_TenantId_CustomerId",
                table: "sales_task_assignments");

            migrationBuilder.DropColumn(
                name: "AssignmentIssue",
                table: "sales_task_assignments");

            migrationBuilder.DropColumn(
                name: "AssignmentOwnerId",
                table: "sales_task_assignments");

            migrationBuilder.DropColumn(
                name: "CustomerId",
                table: "sales_task_assignments");

            migrationBuilder.AlterColumn<Guid>(
                name: "MembershipId",
                table: "sales_task_assignments",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}

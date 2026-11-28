using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalesPlattform.Backend.Data.Migrations
{
    /// <inheritdoc />
    public partial class ConfigurableTaskGenerationKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "GenerationContractEndAt",
                table: "sales_work_items",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GenerationKey",
                table: "sales_work_items",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "GenerationLastContactAt",
                table: "sales_work_items",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "GenerationPipelineId",
                table: "sales_work_items",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "GenerationStageId",
                table: "sales_work_items",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GenerationStatus",
                table: "sales_work_items",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "HasGenerationSnapshot",
                table: "sales_work_items",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_sales_work_items_TenantId_GenerationKey",
                table: "sales_work_items",
                columns: new[] { "TenantId", "GenerationKey" },
                unique: true);

            // Recover the values at creation, never today's CRM values. Unknown history stays reserved.
            migrationBuilder.Sql("""
                UPDATE sales_work_items AS w
                SET "HasGenerationSnapshot" = true,
                    "GenerationContractEndAt" = (e."DetailsJson"->'Target'->>'EndAt')::timestamptz,
                    "GenerationLastContactAt" = (e."DetailsJson"->'Target'->>'LastContactAt')::timestamptz,
                    "GenerationStatus" = e."DetailsJson"->'Target'->>'Status',
                    "GenerationPipelineId" = (e."DetailsJson"->'Target'->>'PipelineId')::uuid,
                    "GenerationStageId" = (e."DetailsJson"->'Target'->>'StageId')::uuid
                FROM sales_work_item_events AS e
                WHERE e."TenantId" = w."TenantId" AND e."WorkItemId" = w."Id"
                  AND e."EventType" = 'custom-rule-created'
                  AND w."WorkItemType" LIKE 'custom-task:%'
                  AND e."DetailsJson"->'Target' ?& ARRAY['Status','LastContactAt','PipelineId','StageId'];
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_sales_work_items_TenantId_GenerationKey",
                table: "sales_work_items");

            migrationBuilder.DropColumn(
                name: "GenerationContractEndAt",
                table: "sales_work_items");

            migrationBuilder.DropColumn(
                name: "GenerationKey",
                table: "sales_work_items");

            migrationBuilder.DropColumn(
                name: "GenerationLastContactAt",
                table: "sales_work_items");

            migrationBuilder.DropColumn(
                name: "GenerationPipelineId",
                table: "sales_work_items");

            migrationBuilder.DropColumn(
                name: "GenerationStageId",
                table: "sales_work_items");

            migrationBuilder.DropColumn(
                name: "GenerationStatus",
                table: "sales_work_items");

            migrationBuilder.DropColumn(
                name: "HasGenerationSnapshot",
                table: "sales_work_items");
        }
    }
}

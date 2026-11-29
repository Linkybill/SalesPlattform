using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace SalesPlattform.Backend.Data.Migrations;

[DbContext(typeof(SalesPlattformDbContext))]
[Migration("20261129011500_TrackTaskOrigins")]
public sealed class TrackTaskOrigins : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>("Origin", "sales_work_items", type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "manual");
        migrationBuilder.AddColumn<Guid>("SourceRuleDefinitionId", "sales_work_items", type: "uuid", nullable: true);
        migrationBuilder.AddColumn<int>("SourceRuleVersion", "sales_work_items", type: "integer", nullable: true);
        migrationBuilder.Sql("UPDATE sales_work_items SET \"Origin\" = 'rule' WHERE \"SourceRuleCode\" IS NOT NULL;");
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn("Origin", "sales_work_items");
        migrationBuilder.DropColumn("SourceRuleDefinitionId", "sales_work_items");
        migrationBuilder.DropColumn("SourceRuleVersion", "sales_work_items");
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

namespace FlipFlow.Infrastructure.Migrations;

public partial class ListingDraftContent : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<long>("AiEstimateHigh", "items", "INTEGER", nullable: true);
        migrationBuilder.AddColumn<long>("AiEstimateLow", "items", "INTEGER", nullable: true);
        migrationBuilder.AddColumn<string>("ConditionNotes", "items", "TEXT", nullable: false, defaultValue: "");
        migrationBuilder.AddColumn<long>("PurchaseCost", "items", "INTEGER", nullable: true);
        migrationBuilder.AddColumn<string>("Brand", "listing_drafts", "TEXT", nullable: false, defaultValue: "");
        migrationBuilder.AddColumn<string>("Category", "listing_drafts", "TEXT", nullable: false, defaultValue: "");
        migrationBuilder.AddColumn<string>("ConditionNotes", "listing_drafts", "TEXT", nullable: false, defaultValue: "");
        migrationBuilder.AddColumn<string>("MissingInfoJson", "listing_drafts", "TEXT", nullable: false, defaultValue: "[]");
        migrationBuilder.AddColumn<string>("Model", "listing_drafts", "TEXT", nullable: false, defaultValue: "");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn("AiEstimateHigh", "items");
        migrationBuilder.DropColumn("AiEstimateLow", "items");
        migrationBuilder.DropColumn("ConditionNotes", "items");
        migrationBuilder.DropColumn("PurchaseCost", "items");
        migrationBuilder.DropColumn("Brand", "listing_drafts");
        migrationBuilder.DropColumn("Category", "listing_drafts");
        migrationBuilder.DropColumn("ConditionNotes", "listing_drafts");
        migrationBuilder.DropColumn("MissingInfoJson", "listing_drafts");
        migrationBuilder.DropColumn("Model", "listing_drafts");
    }
}

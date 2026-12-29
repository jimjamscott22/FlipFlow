using Microsoft.EntityFrameworkCore.Migrations;

namespace FlipFlow.Infrastructure.Migrations;

public partial class AddAppSettings : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "app_settings",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false),
                LmStudioBaseUrl = table.Column<string>(type: "TEXT", maxLength: 2048, nullable: true),
                LmStudioModel = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                LmStudioTimeoutSeconds = table.Column<int>(type: "INTEGER", nullable: true),
                LmStudioMaxImages = table.Column<int>(type: "INTEGER", nullable: true),
                DefaultPickupNote = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                Currency = table.Column<string>(type: "TEXT", maxLength: 3, nullable: true),
                Locale = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                PhotoRetentionMode = table.Column<int>(type: "INTEGER", nullable: true),
                PhotoRetentionDays = table.Column<int>(type: "INTEGER", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_app_settings", x => x.Id);
                table.CheckConstraint("CK_app_settings_single_row", "\"Id\" = 1");
            });

        migrationBuilder.InsertData(table: "app_settings", column: "Id", value: 1);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("app_settings");
    }
}

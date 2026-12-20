using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlipFlow.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PhotoCoverAndModelCopy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // IsPrimary becomes IsCover: a rename, so existing cover choices are kept.
            migrationBuilder.RenameColumn(
                name: "IsPrimary",
                table: "item_photos",
                newName: "IsCover");

            migrationBuilder.AddColumn<int>(
                name: "Width",
                table: "item_photos",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Height",
                table: "item_photos",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ModelRelativePath",
                table: "item_photos",
                type: "TEXT",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "Width", table: "item_photos");
            migrationBuilder.DropColumn(name: "Height", table: "item_photos");
            migrationBuilder.DropColumn(name: "ModelRelativePath", table: "item_photos");

            migrationBuilder.RenameColumn(
                name: "IsCover",
                table: "item_photos",
                newName: "IsPrimary");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LinkPulse.Server.Migrations
{
    public partial class AddLinkOwnership : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "OwnerId",
                table: "Links",
                type: "TEXT",
                maxLength: 64,
                nullable: false,
                defaultValue: "legacy");

            migrationBuilder.CreateIndex(
                name: "IX_Links_OwnerId_CreatedAt",
                table: "Links",
                columns: new[] { "OwnerId", "CreatedAt" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Links_OwnerId_CreatedAt",
                table: "Links");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                table: "Links");
        }
    }
}

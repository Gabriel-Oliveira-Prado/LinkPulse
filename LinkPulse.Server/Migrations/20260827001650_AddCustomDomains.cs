using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LinkPulse.Server.Migrations
{
    public partial class AddCustomDomains : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CustomDomain",
                table: "Links",
                type: "TEXT",
                maxLength: 253,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Links_CustomDomain_Slug",
                table: "Links",
                columns: new[] { "CustomDomain", "Slug" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Links_CustomDomain_Slug",
                table: "Links");

            migrationBuilder.DropColumn(
                name: "CustomDomain",
                table: "Links");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LinkPulse.Server.Migrations
{
    /// <inheritdoc />
    public partial class TrackClickAccessSource : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AccessSource",
                table: "PendingClicks",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "direct");

            migrationBuilder.AddColumn<string>(
                name: "AccessSource",
                table: "Clicks",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "direct");

            migrationBuilder.CreateIndex(
                name: "IX_Clicks_LinkId_AccessSource",
                table: "Clicks",
                columns: new[] { "LinkId", "AccessSource" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Clicks_LinkId_AccessSource",
                table: "Clicks");

            migrationBuilder.DropColumn(
                name: "AccessSource",
                table: "PendingClicks");

            migrationBuilder.DropColumn(
                name: "AccessSource",
                table: "Clicks");
        }
    }
}

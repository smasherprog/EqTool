using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EQToolApis.Migrations
{
    /// <inheritdoc />
    public partial class AddLookupIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_EqToolExceptions_Server_DateCreated_IpAddress",
                table: "EqToolExceptions",
                columns: new[] { "Server", "DateCreated", "IpAddress" });

            migrationBuilder.CreateIndex(
                name: "IX_EQAuctionPlayersV2_Name_Server",
                table: "EQAuctionPlayersV2",
                columns: new[] { "Name", "Server" });

            migrationBuilder.CreateIndex(
                name: "IX_DiscordUsers_ApiToken",
                table: "DiscordUsers",
                column: "ApiToken");

            migrationBuilder.CreateIndex(
                name: "IX_DiscordUsers_DiscordId",
                table: "DiscordUsers",
                column: "DiscordId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EqToolExceptions_Server_DateCreated_IpAddress",
                table: "EqToolExceptions");

            migrationBuilder.DropIndex(
                name: "IX_EQAuctionPlayersV2_Name_Server",
                table: "EQAuctionPlayersV2");

            migrationBuilder.DropIndex(
                name: "IX_DiscordUsers_ApiToken",
                table: "DiscordUsers");

            migrationBuilder.DropIndex(
                name: "IX_DiscordUsers_DiscordId",
                table: "DiscordUsers");
        }
    }
}

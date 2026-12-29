using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EQToolApis.Migrations
{
    /// <inheritdoc />
    public partial class BoatNewestSightingIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The other indexes start with Server too, so nothing needs this one.
            migrationBuilder.DropIndex(
                name: "IX_EQBoatActivites_Server",
                table: "EQBoatActivites");

            migrationBuilder.CreateIndex(
                name: "IX_EQBoatActivites_Server_Boat_EQBoatActivityId",
                table: "EQBoatActivites",
                columns: new[] { "Server", "Boat", "EQBoatActivityId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EQBoatActivites_Server_Boat_EQBoatActivityId",
                table: "EQBoatActivites");

            migrationBuilder.CreateIndex(
                name: "IX_EQBoatActivites_Server",
                table: "EQBoatActivites",
                column: "Server");
        }
    }
}

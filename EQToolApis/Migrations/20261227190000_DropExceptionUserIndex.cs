using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EQToolApis.Migrations
{
    /// <inheritdoc />
    public partial class DropExceptionUserIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Only the home page's count of users needed it, and that count is gone.
            migrationBuilder.DropIndex(
                name: "IX_EqToolExceptions_Server_DateCreated_IpAddress",
                table: "EqToolExceptions");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_EqToolExceptions_Server_DateCreated_IpAddress",
                table: "EqToolExceptions",
                columns: new[] { "Server", "DateCreated", "IpAddress" });
        }
    }
}
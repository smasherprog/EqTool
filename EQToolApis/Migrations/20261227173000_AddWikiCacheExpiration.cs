using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EQToolApis.Migrations
{
    /// <inheritdoc />
    public partial class AddWikiCacheExpiration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // When the existing pages were fetched is not known, so their month starts now.
            migrationBuilder.AddColumn<DateTime>(
                name: "ExpiresAtUtc",
                table: "P99WikiByNames",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "DATEADD(month, 1, SYSUTCDATETIME())");

            // Disambiguation and other pages the mob window cannot show are due right away.
            migrationBuilder.Sql("UPDATE P99WikiByNames SET ExpiresAtUtc = SYSUTCDATETIME() WHERE Data NOT LIKE '%| name%'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExpiresAtUtc",
                table: "P99WikiByNames");
        }
    }
}

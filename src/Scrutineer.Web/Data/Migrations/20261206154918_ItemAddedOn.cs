using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Scrutineer.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class ItemAddedOn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "AddedAtUtc",
                table: "Items",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "AddedOn",
                table: "Items",
                type: "date",
                nullable: true);

            // Existing items: outing checks with no entries yet count from now (the owner's date in the UK).
            migrationBuilder.Sql("""
                UPDATE Items
                SET AddedAtUtc = SYSUTCDATETIME(),
                    AddedOn = CAST(SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'GMT Standard Time' AS date)
                WHERE AddedOn IS NULL
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AddedAtUtc",
                table: "Items");

            migrationBuilder.DropColumn(
                name: "AddedOn",
                table: "Items");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Scrutineer.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveTestDay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Test days are no longer offered, leaving Track day as the only type. Anything that refers to them moves off first.

            // A logged test day becomes a track day at the same intensity (both counted as one track day's wear),
            // with a note saying what it was.
            migrationBuilder.Sql("""
                UPDATE Uses
                SET Notes = LEFT(CONCAT('Logged as a test day.', CASE WHEN Notes IS NULL THEN '' ELSE ' ' + Notes END), 1000),
                    UseTypeId = 1
                WHERE UseTypeId = 4
                """);

            // Item lives given for test days go; a wear limit left with no life at all goes too.
            migrationBuilder.Sql("DELETE FROM WearLives WHERE UseTypeId = 4");
            migrationBuilder.Sql("""
                DELETE FROM Limits
                WHERE LimitKind = 'Wear' AND RoadMilesLife IS NULL
                  AND NOT EXISTS (SELECT 1 FROM WearLives w WHERE w.WearLimitRecordId = Limits.Id)
                """);

            // "Every N outings" filters drop test days; a filter left empty counts track days.
            migrationBuilder.Sql("""
                UPDATE Limits
                SET UseTypeIds = COALESCE(
                    (SELECT '[' + STRING_AGG(j.value, ',') + ']' FROM OPENJSON(Limits.UseTypeIds) j WHERE j.value <> '4'),
                    '[1]')
                WHERE LimitKind = 'Outings'
                  AND EXISTS (SELECT 1 FROM OPENJSON(Limits.UseTypeIds) j WHERE j.value = '4')
                """);

            migrationBuilder.DeleteData(
                table: "UseTypes",
                keyColumn: "Id",
                keyValue: 4);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "UseTypes",
                columns: new[] { "Id", "Name", "OwnerId", "PluralName", "SortOrder", "TrackDayEquivalent" },
                values: new object[] { 4, "Test day", null, "Test days", 4, 1.0m });
        }
    }
}

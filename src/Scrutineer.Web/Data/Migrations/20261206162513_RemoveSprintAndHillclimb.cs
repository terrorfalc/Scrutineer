using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Scrutineer.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveSprintAndHillclimb : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Sprints and hillclimbs are no longer offered. Anything that refers to them is moved off them first.

            // A logged sprint or hillclimb becomes a light track day (the nearest remaining type, erring towards
            // earlier maintenance), with a note saying what it was.
            migrationBuilder.Sql("""
                UPDATE Uses
                SET Notes = LEFT(CONCAT(CASE UseTypeId WHEN 2 THEN 'Logged as a sprint.' ELSE 'Logged as a hillclimb.' END,
                                        CASE WHEN Notes IS NULL THEN '' ELSE ' ' + Notes END), 1000),
                    UseTypeId = 1,
                    Intensity = 'Light'
                WHERE UseTypeId IN (2, 3)
                """);

            // Item lives given for them go; a wear limit left with no life at all goes too.
            migrationBuilder.Sql("DELETE FROM WearLives WHERE UseTypeId IN (2, 3)");
            migrationBuilder.Sql("""
                DELETE FROM Limits
                WHERE LimitKind = 'Wear' AND RoadMilesLife IS NULL
                  AND NOT EXISTS (SELECT 1 FROM WearLives w WHERE w.WearLimitRecordId = Limits.Id)
                """);

            // "Every N outings" filters drop them; a filter that was only sprints or hillclimbs counts track days.
            migrationBuilder.Sql("""
                UPDATE Limits
                SET UseTypeIds = COALESCE(
                    (SELECT '[' + STRING_AGG(j.value, ',') + ']' FROM OPENJSON(Limits.UseTypeIds) j WHERE j.value NOT IN ('2', '3')),
                    '[1]')
                WHERE LimitKind = 'Outings'
                  AND EXISTS (SELECT 1 FROM OPENJSON(Limits.UseTypeIds) j WHERE j.value IN ('2', '3'))
                """);

            migrationBuilder.DeleteData(
                table: "UseTypes",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "UseTypes",
                keyColumn: "Id",
                keyValue: 3);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "UseTypes",
                columns: new[] { "Id", "Name", "OwnerId", "PluralName", "SortOrder", "TrackDayEquivalent" },
                values: new object[,]
                {
                    { 2, "Sprint", null, "Sprints", 2, 0.3m },
                    { 3, "Hillclimb", null, "Hillclimbs", 3, 0.3m }
                });
        }
    }
}

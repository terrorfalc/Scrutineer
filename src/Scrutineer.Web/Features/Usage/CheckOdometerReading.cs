using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Data;

namespace Scrutineer.Web.Features.Usage;

/// <summary>
/// Checks a mileage against everything the car's odometer has recorded: its readings and the mileages logged with work.
/// A mileage can't be lower than one recorded on or before its date, or higher than one recorded after it.
/// </summary>
public sealed class CheckOdometerReading(ScrutineerDbContext db)
{
    private const int MaxMiles = 2_000_000;
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-GB");

    private sealed record Recorded(DateOnly Date, int Miles);

    /// <summary>
    /// Returns an error message, or null when the mileage fits. The caller has already checked the car is owned.
    /// Pass the reading's or the log entry's own id when correcting it, so its old value is not counted.
    /// </summary>
    public async Task<string?> Execute(
        int carId, DateOnly date, int miles, int? ignoreReadingId = null, int? ignoreEntryId = null, CancellationToken ct = default)
    {
        if (miles is < 0 or > MaxMiles)
            return "Enter the mileage shown on the odometer.";

        var readings = await db.Readings
            .Where(r => r.CarId == carId && r.Id != ignoreReadingId)
            .Select(r => new Recorded(r.Date, r.Miles))
            .ToListAsync(ct);
        var logged = await db.Entries
            .Where(e => e.Odometer != null && e.Id != ignoreEntryId && db.Items.Any(i => i.Id == e.ServiceItemId && i.CarId == carId))
            .Select(e => new Recorded(e.Date, e.Odometer!.Value))
            .ToListAsync(ct);
        var recorded = readings.Concat(logged).ToList();

        var earlier = recorded.Where(r => r.Date <= date).OrderByDescending(r => r.Miles).ThenByDescending(r => r.Date).FirstOrDefault();
        if (earlier is not null && miles < earlier.Miles)
            return string.Create(Culture, $"That's lower than the {earlier.Miles:N0} miles recorded on {earlier.Date:d MMM yyyy}.");

        var later = recorded.Where(r => r.Date > date).OrderBy(r => r.Miles).ThenBy(r => r.Date).FirstOrDefault();
        if (later is not null && miles > later.Miles)
            return string.Create(Culture, $"That's higher than the {later.Miles:N0} miles recorded on {later.Date:d MMM yyyy}.");

        return null;
    }
}

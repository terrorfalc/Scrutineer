using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Data;

namespace Scrutineer.Web.Features.Usage;

public sealed class CheckOdometerReading(ScrutineerDbContext db)
{
    private const int MaxMiles = 2_000_000;
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-GB");

    /// <summary>Returns an error message, or null when the reading fits. The caller has already checked the car is owned.</summary>
    public async Task<string?> Execute(int carId, DateOnly date, int miles, int? ignoreReadingId = null, CancellationToken ct = default)
    {
        if (miles is < 0 or > MaxMiles)
            return "Enter the mileage shown on the odometer.";

        var others = db.Readings.Where(r => r.CarId == carId && r.Id != ignoreReadingId);

        var earlier = await others
            .Where(r => r.Date <= date)
            .OrderByDescending(r => r.Miles).ThenByDescending(r => r.Date)
            .FirstOrDefaultAsync(ct);
        if (earlier is not null && miles < earlier.Miles)
            return string.Create(Culture, $"That's lower than the {earlier.Miles:N0} miles recorded on {earlier.Date:d MMM yyyy}.");

        var later = await others
            .Where(r => r.Date > date)
            .OrderBy(r => r.Miles).ThenBy(r => r.Date)
            .FirstOrDefaultAsync(ct);
        if (later is not null && miles > later.Miles)
            return string.Create(Culture, $"That's higher than the {later.Miles:N0} miles recorded on {later.Date:d MMM yyyy}.");

        return null;
    }
}

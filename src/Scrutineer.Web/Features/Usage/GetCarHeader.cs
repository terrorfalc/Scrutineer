using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Data;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.Usage;

/// <param name="LastMileage">The latest mileage recorded for the car (a reading, or one logged with work), shown as a reminder.</param>
public sealed record CarHeader(int CarId, string CarName, DateOnly Today, LastMileage? LastMileage = null);

public sealed record LastMileage(DateOnly Date, int Miles);

public sealed class GetCarHeader(ScrutineerDbContext db, Clock clock)
{
    public async Task<CarHeader?> Execute(string userId, int carId, CancellationToken ct = default)
    {
        var name = await db.Cars.OwnedBy(userId)
            .Where(c => c.Id == carId)
            .Select(c => c.Name)
            .FirstOrDefaultAsync(ct);

        if (name is null)
            return null;

        var reading = await db.Readings.Where(r => r.CarId == carId)
            .OrderByDescending(r => r.Date).ThenByDescending(r => r.Miles)
            .Select(r => new LastMileage(r.Date, r.Miles))
            .FirstOrDefaultAsync(ct);
        var logged = await db.Entries.Where(e => e.Odometer != null && db.Items.Any(i => i.Id == e.ServiceItemId && i.CarId == carId))
            .OrderByDescending(e => e.Date).ThenByDescending(e => e.Odometer)
            .Select(e => new LastMileage(e.Date, e.Odometer!.Value))
            .FirstOrDefaultAsync(ct);
        var last = new[] { reading, logged }.OfType<LastMileage>().OrderByDescending(m => m.Date).ThenByDescending(m => m.Miles).FirstOrDefault();

        return new CarHeader(carId, name, clock.Today(), last);
    }
}

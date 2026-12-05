using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Data;

namespace Scrutineer.Web.Features.Cars;

public sealed record CarSummary(int Id, string Name, string? Registration);

public sealed class ListCars(ScrutineerDbContext db)
{
    public async Task<IReadOnlyList<CarSummary>> Execute(string userId, CancellationToken ct = default)
    {
        var cars = await db.Cars.OwnedBy(userId)
            .Select(c => new
            {
                c.Id,
                c.Name,
                c.Registration,
                LatestUse = c.Uses.Select(u => (DateOnly?)u.Date).Max(),
            })
            .ToListAsync(ct);

        // An owner has few cars, so sort in memory. Cars never used sort last.
        return cars
            .OrderByDescending(c => c.LatestUse.HasValue)
            .ThenByDescending(c => c.LatestUse)
            .ThenByDescending(c => c.Id)
            .Select(c => new CarSummary(c.Id, c.Name, c.Registration))
            .ToList();
    }
}

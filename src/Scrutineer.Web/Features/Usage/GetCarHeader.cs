using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Data;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.Usage;

public sealed record CarHeader(int CarId, string CarName, DateOnly Today);

public sealed class GetCarHeader(ScrutineerDbContext db, Clock clock)
{
    public async Task<CarHeader?> Execute(string userId, int carId, CancellationToken ct = default)
    {
        var name = await db.Cars.OwnedBy(userId)
            .Where(c => c.Id == carId)
            .Select(c => c.Name)
            .FirstOrDefaultAsync(ct);

        return name is null ? null : new CarHeader(carId, name, clock.Today());
    }
}

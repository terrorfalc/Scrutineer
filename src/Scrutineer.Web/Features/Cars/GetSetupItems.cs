using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Items;
using Scrutineer.Web.Data;

namespace Scrutineer.Web.Features.Cars;

public sealed record SetupItem(int ItemId, string Name, ItemKind Kind);

public sealed record SetupView(int CarId, string CarName, IReadOnlyList<SetupItem> Items);

public sealed class GetSetupItems(ScrutineerDbContext db)
{
    public async Task<SetupView?> Execute(string userId, int carId, CancellationToken ct = default)
    {
        var car = await db.Cars.OwnedBy(userId)
            .Where(c => c.Id == carId)
            .Select(c => new
            {
                c.Id,
                c.Name,
                Items = c.Items
                    .Where(i => !i.Entries.Any())
                    .OrderBy(i => i.SortOrder)
                    .Select(i => new SetupItem(i.Id, i.Name, i.Kind))
                    .ToList(),
            })
            .SingleOrDefaultAsync(ct);

        return car is null ? null : new SetupView(car.Id, car.Name, car.Items);
    }
}

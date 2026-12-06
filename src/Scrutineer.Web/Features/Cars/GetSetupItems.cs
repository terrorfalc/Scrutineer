using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Due;
using Scrutineer.Domain.Items;
using Scrutineer.Web.Data;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.Cars;

public sealed record SetupItem(int ItemId, string Name, ItemKind Kind);

public sealed record SetupView(int CarId, string CarName, IReadOnlyList<SetupItem> Items);

public sealed class GetSetupItems(ScrutineerDbContext db, EvaluateCar evaluate)
{
    /// <summary>Lists the items with a limit (a rough guide included) that still needs a starting point, however many entries they already have.</summary>
    public async Task<SetupView?> Execute(string userId, int carId, CancellationToken ct = default)
    {
        var car = await db.Cars.OwnedBy(userId).WithMaintenanceData().FirstOrDefaultAsync(c => c.Id == carId, ct);
        if (car is null)
            return null;

        var useTypes = await db.UseTypes.VisibleTo(userId).ToListAsync(ct);
        var items = evaluate.Execute(car, useTypes).Items
            .Where(e => e.Result.MissingStartingPoint)
            .OrderBy(e => e.Item.SortOrder)
            .Select(e => new SetupItem(e.Item.Id, e.Item.Name, e.Item.Kind))
            .ToList();

        return new SetupView(car.Id, car.Name, items);
    }
}

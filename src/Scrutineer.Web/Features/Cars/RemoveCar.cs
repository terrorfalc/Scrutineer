using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Data;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.Cars;

public sealed class RemoveCar(ScrutineerDbContext db)
{
    /// <summary>Deletes the car with its items, log entries, uses and readings.</summary>
    public async Task<CommandResult> Execute(string userId, int carId, CancellationToken ct = default)
    {
        var car = await db.Cars.OwnedBy(userId).WithMaintenanceData().FirstOrDefaultAsync(c => c.Id == carId, ct);
        if (car is null)
            return CommandResult.NotFound();

        db.Cars.Remove(car);
        await db.SaveChangesAsync(ct);
        return CommandResult.Ok();
    }
}

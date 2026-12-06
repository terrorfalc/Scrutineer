using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Data;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.Cars;

public sealed class UpdateCar(ScrutineerDbContext db, Clock clock)
{
    /// <summary>Renames or corrects the car's details. Its items and history are left alone.</summary>
    public async Task<CommandResult> Execute(string userId, int carId, AddCarCommand command, CancellationToken ct = default)
    {
        var car = await db.Cars.OwnedBy(userId).FirstOrDefaultAsync(c => c.Id == carId, ct);
        if (car is null)
            return CommandResult.NotFound();

        var fields = CheckCarFields.Execute(command, clock.Today());
        if (fields.Errors.Count > 0)
            return CommandResult.Invalid(fields.Errors);

        car.Name = fields.Name;
        car.Registration = fields.Registration;
        car.Make = fields.Make;
        car.Model = fields.Model;
        car.Year = command.Year;
        await db.SaveChangesAsync(ct);
        return CommandResult.Ok();
    }
}

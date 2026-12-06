using Scrutineer.Web.Data;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.Cars;

public sealed record AddCarCommand(string Name, string? Registration, string? Make, string? Model, int? Year);

public sealed class AddCar(ScrutineerDbContext db, Clock clock)
{
    public async Task<CommandResult<int>> Execute(string userId, AddCarCommand command, CancellationToken ct = default)
    {
        var fields = CheckCarFields.Execute(command, clock.Today());
        if (fields.Errors.Count > 0)
            return new CommandResult<int>(true, fields.Errors, 0);

        var car = new CarRecord
        {
            OwnerId = userId,
            Name = fields.Name,
            Registration = fields.Registration,
            Make = fields.Make,
            Model = fields.Model,
            Year = command.Year,
            Items = TrackCarTemplate.CreateItems(),
        };
        foreach (var item in car.Items)
            (item.AddedOn, item.AddedAtUtc) = (clock.Today(), clock.UtcNow());

        db.Cars.Add(car);
        await db.SaveChangesAsync(ct);
        return CommandResult<int>.Ok(car.Id);
    }
}

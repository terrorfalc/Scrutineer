using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Data;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.Usage;

public sealed record RecordOdometerCommand(int CarId, DateOnly Date, int Miles);

public sealed class RecordOdometer(ScrutineerDbContext db, Clock clock, CheckOdometerReading check)
{
    public async Task<CommandResult> Execute(string userId, RecordOdometerCommand command, CancellationToken ct = default)
    {
        var owned = await db.Cars.OwnedBy(userId).AnyAsync(c => c.Id == command.CarId, ct);
        if (!owned)
            return CommandResult.NotFound();

        if (command.Date > clock.Today())
            return CommandResult.Invalid("Date", "That date is in the future.");

        var message = await check.Execute(command.CarId, command.Date, command.Miles, ct: ct);
        if (message is not null)
            return CommandResult.Invalid("Miles", message);

        db.Readings.Add(new OdometerRecord { CarId = command.CarId, Date = command.Date, Miles = command.Miles });
        await db.SaveChangesAsync(ct);
        return CommandResult.Ok();
    }
}

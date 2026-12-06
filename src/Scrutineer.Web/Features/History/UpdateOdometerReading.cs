using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Data;
using Scrutineer.Web.Features.Shared;
using Scrutineer.Web.Features.Usage;

namespace Scrutineer.Web.Features.History;

public sealed record UpdateReadingCommand(int Id, DateOnly Date, int Miles);

public sealed class UpdateOdometerReading(ScrutineerDbContext db, Clock clock, CheckOdometerReading check)
{
    /// <summary>Corrects the reading and returns its car id.</summary>
    public async Task<CommandResult<int>> Execute(string userId, UpdateReadingCommand command, CancellationToken ct = default)
    {
        var reading = await db.Readings
            .FirstOrDefaultAsync(r => r.Id == command.Id && db.Cars.Any(c => c.Id == r.CarId && c.OwnerId == userId), ct);
        if (reading is null)
            return CommandResult<int>.NotFound();

        if (command.Date > clock.Today())
            return new CommandResult<int>(true, new Dictionary<string, string> { ["Date"] = "That date is in the future." }, 0);

        var message = await check.Execute(reading.CarId, command.Date, command.Miles, ignoreReadingId: reading.Id, ct: ct);
        if (message is not null)
            return new CommandResult<int>(true, new Dictionary<string, string> { ["Miles"] = message }, 0);

        reading.Date = command.Date;
        reading.Miles = command.Miles;
        await db.SaveChangesAsync(ct);

        return CommandResult<int>.Ok(reading.CarId);
    }
}

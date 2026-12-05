using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Items;
using Scrutineer.Web.Data;
using Scrutineer.Web.Features.Checklist;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.History;

public sealed record UpdateEntryCommand(int Id, DateOnly Date, LogOutcome Outcome, int? Odometer, string? Notes, string? PartUsed);

public sealed class UpdateLogEntry(ScrutineerDbContext db, Clock clock)
{
    /// <summary>Corrects the entry and returns its car id. The recorded time is left alone.</summary>
    public async Task<CommandResult<int>> Execute(string userId, UpdateEntryCommand command, CancellationToken ct = default)
    {
        var found = await db.Entries
            .Where(e => e.Id == command.Id)
            .Join(db.Items, e => e.ServiceItemId, i => i.Id, (e, i) => new { Entry = e, i.CarId, i.Kind })
            .Where(x => db.Cars.Any(c => c.Id == x.CarId && c.OwnerId == userId))
            .FirstOrDefaultAsync(ct);
        if (found is null)
            return CommandResult<int>.NotFound();

        var fields = CheckLogEntryFields.Execute(
            found.Kind, command.Outcome, command.Date, clock.Today(), command.Odometer, command.Notes, command.PartUsed);
        if (fields.Errors.Count > 0)
            return new CommandResult<int>(true, fields.Errors, 0);

        var entry = found.Entry;
        entry.Date = command.Date;
        entry.Outcome = command.Outcome;
        entry.Odometer = command.Odometer;
        entry.Notes = fields.Notes;
        entry.PartUsed = fields.Part;
        await db.SaveChangesAsync(ct);

        return CommandResult<int>.Ok(found.CarId);
    }
}

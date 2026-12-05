using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Items;
using Scrutineer.Web.Data;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Shared;
using Scrutineer.Web.Features.Usage;

namespace Scrutineer.Web.Features.Checklist;

public sealed record TickCommand(int ItemId, LogOutcome Outcome, DateOnly Date, int? Odometer, string? Notes, string? PartUsed);

public sealed class TickServiceItem(ScrutineerDbContext db, Clock clock, CheckOdometerReading checkOdometer)
{
    /// <summary>Logs the work against the item and returns the item's car id.</summary>
    public async Task<CommandResult<int>> Execute(string userId, TickCommand command, CancellationToken ct = default)
    {
        var item = await db.Cars.OwnedBy(userId)
            .SelectMany(c => c.Items)
            .FirstOrDefaultAsync(i => i.Id == command.ItemId, ct);
        if (item is null)
            return new CommandResult<int>(false, new Dictionary<string, string>(), 0);

        var fields = CheckLogEntryFields.Execute(
            item.Kind, command.Outcome, command.Date, clock.Today(), command.Odometer, command.Notes, command.PartUsed);
        var errors = new Dictionary<string, string>(fields.Errors);
        if (command.Odometer is { } miles && !errors.ContainsKey("Odometer"))
        {
            var message = await checkOdometer.Execute(item.CarId, command.Date, miles, ct: ct);
            if (message is not null)
                errors["Odometer"] = message;
        }
        if (errors.Count > 0)
            return new CommandResult<int>(true, errors, 0);

        db.Entries.Add(new LogEntryRecord
        {
            ServiceItemId = item.Id,
            Date = command.Date,
            Outcome = command.Outcome,
            Odometer = command.Odometer,
            Notes = fields.Notes,
            PartUsed = fields.Part,
            RecordedAtUtc = clock.UtcNow(),
        });
        await db.SaveChangesAsync(ct);

        return CommandResult<int>.Ok(item.CarId);
    }
}

using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.Usage;

public sealed record LogUseCommand(
    int CarId, int UseTypeId, DateOnly Date, string? Venue, Intensity Intensity, int? Odometer, string? Notes);

public sealed class LogUse(ScrutineerDbContext db, Clock clock, CheckOdometerReading check)
{
    public async Task<CommandResult> Execute(string userId, LogUseCommand command, CancellationToken ct = default)
    {
        var owned = await db.Cars.OwnedBy(userId).AnyAsync(c => c.Id == command.CarId, ct);
        if (!owned)
            return CommandResult.NotFound();

        var useTypeVisible = await db.UseTypes.VisibleTo(userId).AnyAsync(t => t.Id == command.UseTypeId, ct);
        var fields = CheckUseFields.Execute(useTypeVisible, command.Intensity, command.Date, clock.Today(), command.Venue, command.Notes);
        var errors = new Dictionary<string, string>(fields.Errors);

        if (command.Odometer is { } miles)
        {
            var message = await check.Execute(command.CarId, command.Date, miles, ct: ct);
            if (message is not null)
                errors["Odometer"] = message;
        }

        if (errors.Count > 0)
            return CommandResult.Invalid(errors);

        db.Uses.Add(new UseRecord
        {
            CarId = command.CarId,
            UseTypeId = command.UseTypeId,
            Date = command.Date,
            Venue = await db.MatchVenueSpelling(userId, fields.Venue, ct: ct),
            Intensity = command.Intensity,
            Notes = fields.Notes,
            RecordedAtUtc = clock.UtcNow(),
        });

        if (command.Odometer is { } reading)
            db.Readings.Add(new OdometerRecord { CarId = command.CarId, Date = command.Date, Miles = reading });

        await db.SaveChangesAsync(ct);
        return CommandResult.Ok();
    }
}

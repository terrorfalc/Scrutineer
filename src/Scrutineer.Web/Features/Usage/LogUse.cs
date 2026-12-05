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
    private const int MaxVenueLength = 100;
    private const int MaxNotesLength = 1000;

    public async Task<CommandResult> Execute(string userId, LogUseCommand command, CancellationToken ct = default)
    {
        var owned = await db.Cars.OwnedBy(userId).AnyAsync(c => c.Id == command.CarId, ct);
        if (!owned)
            return CommandResult.NotFound();

        var errors = new Dictionary<string, string>();

        var useTypeVisible = await db.UseTypes.VisibleTo(userId).AnyAsync(t => t.Id == command.UseTypeId, ct);
        if (!useTypeVisible)
            errors["UseTypeId"] = "Choose what kind of outing it was.";

        if (command.Date > clock.Today())
            errors["Date"] = "That date is in the future.";

        var venue = Normalise(command.Venue);
        if (venue is { Length: > MaxVenueLength })
            errors["Venue"] = $"Keep the venue to {MaxVenueLength} characters or fewer.";

        var notes = Normalise(command.Notes);
        if (notes is { Length: > MaxNotesLength })
            errors["Notes"] = $"Keep the notes to {MaxNotesLength} characters or fewer.";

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
            Venue = venue,
            Intensity = command.Intensity,
            Notes = notes,
            RecordedAtUtc = clock.UtcNow(),
        });

        if (command.Odometer is { } reading)
            db.Readings.Add(new OdometerRecord { CarId = command.CarId, Date = command.Date, Miles = reading });

        await db.SaveChangesAsync(ct);
        return CommandResult.Ok();
    }

    private static string? Normalise(string? text)
    {
        var trimmed = text?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}

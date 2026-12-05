using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.History;

public sealed record UpdateUseCommand(int Id, int UseTypeId, DateOnly Date, string? Venue, Intensity Intensity, string? Notes);

public sealed class UpdateUse(ScrutineerDbContext db, Clock clock)
{
    private const int MaxVenueLength = 100;
    private const int MaxNotesLength = 1000;

    /// <summary>Corrects the use and returns its car id. The recorded time and odometer readings are left alone.</summary>
    public async Task<CommandResult<int>> Execute(string userId, UpdateUseCommand command, CancellationToken ct = default)
    {
        var use = await db.Uses
            .FirstOrDefaultAsync(u => u.Id == command.Id && db.Cars.Any(c => c.Id == u.CarId && c.OwnerId == userId), ct);
        if (use is null)
            return CommandResult<int>.NotFound();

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

        if (errors.Count > 0)
            return new CommandResult<int>(true, errors, 0);

        use.UseTypeId = command.UseTypeId;
        use.Date = command.Date;
        use.Venue = venue;
        use.Intensity = command.Intensity;
        use.Notes = notes;
        await db.SaveChangesAsync(ct);

        return CommandResult<int>.Ok(use.CarId);
    }

    private static string? Normalise(string? text)
    {
        var trimmed = text?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}

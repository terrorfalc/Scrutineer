using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Items;
using Scrutineer.Web.Data;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.History;

public sealed record UpdateEntryCommand(int Id, DateOnly Date, LogOutcome Outcome, int? Odometer, string? Notes, string? PartUsed);

public sealed class UpdateLogEntry(ScrutineerDbContext db, Clock clock)
{
    private const int MaxOdometer = 2_000_000;
    private const int MaxNotesLength = 1000;
    private const int MaxPartLength = 100;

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

        var errors = new Dictionary<string, string>();

        if (!Accepts(found.Kind, command.Outcome))
            errors["Outcome"] = "Choose what you did.";

        if (command.Date > clock.Today())
            errors["Date"] = "That date is in the future.";

        if (command.Odometer is < 0 or > MaxOdometer)
            errors["Odometer"] = $"Enter a mileage between 0 and {MaxOdometer:N0}.";

        var notes = Normalise(command.Notes);
        if (notes is { Length: > MaxNotesLength })
            errors["Notes"] = $"Keep the notes to {MaxNotesLength} characters or fewer.";

        var part = Normalise(command.PartUsed);
        if (part is { Length: > MaxPartLength })
            errors["PartUsed"] = $"Keep the part to {MaxPartLength} characters or fewer.";

        if (errors.Count > 0)
            return new CommandResult<int>(true, errors, 0);

        var entry = found.Entry;
        entry.Date = command.Date;
        entry.Outcome = command.Outcome;
        entry.Odometer = command.Odometer;
        entry.Notes = notes;
        entry.PartUsed = part;
        await db.SaveChangesAsync(ct);

        return CommandResult<int>.Ok(found.CarId);
    }

    private static bool Accepts(ItemKind kind, LogOutcome outcome) => kind switch
    {
        ItemKind.Service => outcome == LogOutcome.Done,
        _ => outcome is LogOutcome.Checked or LogOutcome.Replaced,
    };

    private static string? Normalise(string? text)
    {
        var trimmed = text?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}

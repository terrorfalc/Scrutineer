using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Items;
using Scrutineer.Web.Data;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.Checklist;

public sealed record TickCommand(int ItemId, LogOutcome Outcome, DateOnly Date, int? Odometer, string? Notes, string? PartUsed);

public sealed class TickServiceItem(ScrutineerDbContext db, Clock clock)
{
    private const int MaxOdometer = 2_000_000;
    private const int MaxNotesLength = 1000;
    private const int MaxPartLength = 100;

    /// <summary>Logs the work against the item and returns the item's car id.</summary>
    public async Task<CommandResult<int>> Execute(string userId, TickCommand command, CancellationToken ct = default)
    {
        var item = await db.Cars.OwnedBy(userId)
            .SelectMany(c => c.Items)
            .FirstOrDefaultAsync(i => i.Id == command.ItemId, ct);
        if (item is null)
            return new CommandResult<int>(false, new Dictionary<string, string>(), 0);

        var errors = new Dictionary<string, string>();

        if (!Accepts(item.Kind, command.Outcome))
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

        db.Entries.Add(new LogEntryRecord
        {
            ServiceItemId = item.Id,
            Date = command.Date,
            Outcome = command.Outcome,
            Odometer = command.Odometer,
            Notes = notes,
            PartUsed = part,
            RecordedAtUtc = clock.UtcNow(),
        });
        await db.SaveChangesAsync(ct);

        return CommandResult<int>.Ok(item.CarId);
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

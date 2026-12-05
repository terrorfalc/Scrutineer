using Scrutineer.Domain.Items;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.Checklist;

public sealed record LogEntryFieldsResult(IReadOnlyDictionary<string, string> Errors, string? Notes, string? Part);

public static class CheckLogEntryFields
{
    private const int MaxOdometer = 2_000_000;
    private const int MaxNotesLength = 1000;
    private const int MaxPartLength = 100;

    public static LogEntryFieldsResult Execute(
        ItemKind kind, LogOutcome outcome, DateOnly date, DateOnly today, int? odometer, string? notes, string? partUsed)
    {
        var errors = new Dictionary<string, string>();

        if (!Accepts(kind, outcome))
            errors["Outcome"] = "Choose what you did.";

        if (date > today)
            errors["Date"] = "That date is in the future.";

        if (odometer is < 0 or > MaxOdometer)
            errors["Odometer"] = $"Enter a mileage between 0 and {MaxOdometer:N0}.";

        var cleanNotes = NormaliseText.Execute(notes);
        if (cleanNotes is { Length: > MaxNotesLength })
            errors["Notes"] = $"Keep the notes to {MaxNotesLength} characters or fewer.";

        var part = NormaliseText.Execute(partUsed);
        if (part is { Length: > MaxPartLength })
            errors["PartUsed"] = $"Keep the part to {MaxPartLength} characters or fewer.";

        return new LogEntryFieldsResult(errors, cleanNotes, part);
    }

    // An undefined outcome fails both arms below, so it is refused with the same message.
    private static bool Accepts(ItemKind kind, LogOutcome outcome) => kind switch
    {
        ItemKind.Service => outcome == LogOutcome.Done,
        _ => outcome is LogOutcome.Checked or LogOutcome.Replaced,
    };
}

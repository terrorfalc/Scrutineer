using Scrutineer.Domain.Usage;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.Usage;

public sealed record UseFieldsResult(IReadOnlyDictionary<string, string> Errors, string? Venue, string? Notes);

public static class CheckUseFields
{
    private const int MaxVenueLength = 100;
    private const int MaxNotesLength = 1000;

    public static UseFieldsResult Execute(
        bool useTypeVisible, Intensity intensity, DateOnly date, DateOnly today, string? venue, string? notes)
    {
        var errors = new Dictionary<string, string>();

        if (!useTypeVisible)
            errors["UseTypeId"] = "Choose what kind of outing it was.";

        if (!Enum.IsDefined(intensity))
            errors["Intensity"] = "Choose how hard you drove.";

        if (date > today)
            errors["Date"] = "That date is in the future.";

        var cleanVenue = NormaliseText.Execute(venue);
        if (cleanVenue is { Length: > MaxVenueLength })
            errors["Venue"] = $"Keep the venue to {MaxVenueLength} characters or fewer.";

        var cleanNotes = NormaliseText.Execute(notes);
        if (cleanNotes is { Length: > MaxNotesLength })
            errors["Notes"] = $"Keep the notes to {MaxNotesLength} characters or fewer.";

        return new UseFieldsResult(errors, cleanVenue, cleanNotes);
    }
}

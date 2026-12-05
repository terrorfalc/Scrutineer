namespace Scrutineer.Web.Features.Cars;

public sealed record CarFieldsResult(
    IReadOnlyDictionary<string, string> Errors, string Name, string? Registration, string? Make, string? Model);

public static class CheckCarFields
{
    private const int MaxNameLength = 60;
    private const int MaxRegistrationLength = 8;
    private const int MaxMakeOrModelLength = 40;

    public static CarFieldsResult Execute(AddCarCommand command, DateOnly today)
    {
        var errors = new Dictionary<string, string>();

        var name = command.Name?.Trim() ?? "";
        if (name.Length == 0 || name.Length > MaxNameLength)
            errors["Name"] = name.Length == 0 ? "Give the car a name." : $"Keep the name to {MaxNameLength} characters or fewer.";

        var registration = string.Concat((command.Registration ?? "").Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant();
        if (registration.Length > MaxRegistrationLength)
            errors["Registration"] = $"Registrations are at most {MaxRegistrationLength} characters.";

        var make = command.Make?.Trim();
        if (make?.Length > MaxMakeOrModelLength)
            errors["Make"] = $"Keep the make to {MaxMakeOrModelLength} characters or fewer.";

        var model = command.Model?.Trim();
        if (model?.Length > MaxMakeOrModelLength)
            errors["Model"] = $"Keep the model to {MaxMakeOrModelLength} characters or fewer.";

        var latestYear = today.Year + 1;
        if (command.Year is { } year && (year < 1900 || year > latestYear))
            errors["Year"] = $"Enter a year between 1900 and {latestYear}.";

        return new CarFieldsResult(
            errors,
            name,
            registration.Length == 0 ? null : registration,
            string.IsNullOrEmpty(make) ? null : make,
            string.IsNullOrEmpty(model) ? null : model);
    }
}

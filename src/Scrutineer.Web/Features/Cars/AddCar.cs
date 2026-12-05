using Scrutineer.Web.Data;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.Cars;

public sealed record AddCarCommand(string Name, string? Registration, string? Make, string? Model, int? Year);

public sealed class AddCar(ScrutineerDbContext db, Clock clock)
{
    public async Task<CommandResult<int>> Execute(string userId, AddCarCommand command, CancellationToken ct = default)
    {
        var errors = new Dictionary<string, string>();

        var name = command.Name?.Trim() ?? "";
        if (name.Length == 0 || name.Length > 60)
            errors["Name"] = name.Length == 0 ? "Give the car a name." : "Keep the name to 60 characters or fewer.";

        var registration = string.Concat((command.Registration ?? "").Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant();
        if (registration.Length > 8)
            errors["Registration"] = "Registrations are at most 8 characters.";

        var make = command.Make?.Trim();
        if (make?.Length > 40)
            errors["Make"] = "Keep the make to 40 characters or fewer.";

        var model = command.Model?.Trim();
        if (model?.Length > 40)
            errors["Model"] = "Keep the model to 40 characters or fewer.";

        var latestYear = clock.Today().Year + 1;
        if (command.Year is { } year && (year < 1900 || year > latestYear))
            errors["Year"] = $"Enter a year between 1900 and {latestYear}.";

        if (errors.Count > 0)
            return new CommandResult<int>(true, errors, 0);

        var car = new CarRecord
        {
            OwnerId = userId,
            Name = name,
            Registration = registration.Length == 0 ? null : registration,
            Make = string.IsNullOrEmpty(make) ? null : make,
            Model = string.IsNullOrEmpty(model) ? null : model,
            Year = command.Year,
            Items = TrackCarTemplate.CreateItems(),
        };

        db.Cars.Add(car);
        await db.SaveChangesAsync(ct);
        return CommandResult<int>.Ok(car.Id);
    }
}

using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Data;

namespace Scrutineer.Web.Features.Cars;

/// <summary>A car's own fields, and how much history it holds (so removing it can say what goes with it).</summary>
public sealed record CarDetails(
    int Id, string Name, string? Registration, string? Make, string? Model, int? Year, int Uses, int Entries, int Readings);

public sealed class GetCarDetails(ScrutineerDbContext db)
{
    public Task<CarDetails?> Execute(string userId, int carId, CancellationToken ct = default)
        => db.Cars.OwnedBy(userId)
            .Where(c => c.Id == carId)
            .Select(c => new CarDetails(
                c.Id, c.Name, c.Registration, c.Make, c.Model, c.Year,
                c.Uses.Count, c.Items.SelectMany(i => i.Entries).Count(), c.Readings.Count))
            .FirstOrDefaultAsync(ct);
}

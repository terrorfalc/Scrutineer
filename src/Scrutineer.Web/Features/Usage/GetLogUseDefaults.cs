using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.Usage;

public sealed record UseTypeOption(int Id, string Name);

public sealed record LogUseDefaults(
    int CarId,
    string CarName,
    IReadOnlyList<UseTypeOption> UseTypes,
    int SelectedUseTypeId,
    IReadOnlyList<string> RecentVenues,
    DateOnly Today);

public sealed class GetLogUseDefaults(ScrutineerDbContext db, Clock clock)
{
    private const int VenueSampleSize = 200;
    private const int MaxRecentVenues = 10;

    public async Task<LogUseDefaults?> Execute(string userId, int carId, CancellationToken ct = default)
    {
        var carName = await db.Cars.OwnedBy(userId)
            .Where(c => c.Id == carId)
            .Select(c => c.Name)
            .FirstOrDefaultAsync(ct);
        if (carName is null)
            return null;

        var useTypes = await db.UseTypes.VisibleTo(userId)
            .OrderBy(t => t.SortOrder)
            .Select(t => new UseTypeOption(t.Id, t.Name))
            .ToListAsync(ct);

        var lastUseTypeId = await db.Uses
            .Where(u => u.CarId == carId)
            .OrderByDescending(u => u.Date).ThenByDescending(u => u.RecordedAtUtc)
            .Select(u => (int?)u.UseTypeId)
            .FirstOrDefaultAsync(ct);

        var venues = await db.Uses
            .Where(u => u.Venue != null && db.Cars.Any(c => c.Id == u.CarId && c.OwnerId == userId))
            .OrderByDescending(u => u.Date).ThenByDescending(u => u.RecordedAtUtc)
            .Select(u => u.Venue!)
            .Take(VenueSampleSize)
            .ToListAsync(ct);

        return new LogUseDefaults(
            carId,
            carName,
            useTypes,
            lastUseTypeId ?? UseTypeIds.TrackDay,
            venues.DistinctBy(v => v.ToUpperInvariant()).Take(MaxRecentVenues).ToList(),
            clock.Today());
    }
}

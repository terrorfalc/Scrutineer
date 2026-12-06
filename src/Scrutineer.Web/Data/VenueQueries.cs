using Microsoft.EntityFrameworkCore;

namespace Scrutineer.Web.Data;

public static class VenueQueries
{
    /// <summary>
    /// The spelling the owner last used for this venue, ignoring case ("curborough" becomes "Curborough"), or the venue as given.
    /// <paramref name="ignoreUseId"/> leaves out the use being corrected, so retyping its own venue can change the case.
    /// </summary>
    public static async Task<string?> MatchVenueSpelling(
        this ScrutineerDbContext db, string userId, string? venue, int? ignoreUseId = null, CancellationToken ct = default)
    {
        if (venue is null)
            return null;

        var upper = venue.ToUpperInvariant();
        var known = await db.Uses
            .Where(u => u.Venue != null && u.Id != ignoreUseId && u.Venue.ToUpper() == upper
                        && db.Cars.Any(c => c.Id == u.CarId && c.OwnerId == userId))
            .OrderByDescending(u => u.Date).ThenByDescending(u => u.RecordedAtUtc)
            .Select(u => u.Venue)
            .FirstOrDefaultAsync(ct);
        return known ?? venue;
    }
}

using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Data.Records;

namespace Scrutineer.Web.Data;

public static class ItemQueries
{
    /// <summary>True when the car already has another item with this name, ignoring case and surrounding spaces.</summary>
    public static Task<bool> AnyNamedAsync(
        this IQueryable<ServiceItemRecord> items, int carId, string name, int? exceptItemId = null, CancellationToken ct = default)
    {
        var upper = name.Trim().ToUpperInvariant();
        return items.AnyAsync(i => i.CarId == carId && i.Id != exceptItemId && i.Name.ToUpper() == upper, ct);
    }
}

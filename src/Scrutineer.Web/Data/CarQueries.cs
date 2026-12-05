using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Data.Records;

namespace Scrutineer.Web.Data;

public static class CarQueries
{
    public static IQueryable<CarRecord> OwnedBy(this IQueryable<CarRecord> cars, string userId)
        => cars.Where(c => c.OwnerId == userId);

    public static IQueryable<CarRecord> WithMaintenanceData(this IQueryable<CarRecord> cars)
        => cars
            .Include(c => c.Uses)
            .Include(c => c.Readings)
            .Include(c => c.Items).ThenInclude(i => i.Limits).ThenInclude(l => ((WearLimitRecord)l).Lives)
            .Include(c => c.Items).ThenInclude(i => i.Entries)
            .AsSplitQuery();

    public static IQueryable<UseTypeRecord> VisibleTo(this IQueryable<UseTypeRecord> useTypes, string userId)
        => useTypes.Where(t => t.OwnerId == null || t.OwnerId == userId);
}

using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Data;

namespace Scrutineer.Web.Features.History;

public sealed record ReadingEditView(int Id, int CarId, DateOnly Date, int Miles);

public sealed class GetReadingForEdit(ScrutineerDbContext db)
{
    public async Task<ReadingEditView?> Execute(string userId, int readingId, CancellationToken ct = default)
        => await db.Readings
            .Where(r => r.Id == readingId && db.Cars.Any(c => c.Id == r.CarId && c.OwnerId == userId))
            .Select(r => new ReadingEditView(r.Id, r.CarId, r.Date, r.Miles))
            .FirstOrDefaultAsync(ct);
}

using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Data;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.History;

public sealed class DeleteOdometerReading(ScrutineerDbContext db)
{
    public async Task<CommandResult<int>> Execute(string userId, int readingId, CancellationToken ct = default)
    {
        var reading = await db.Readings
            .FirstOrDefaultAsync(r => r.Id == readingId && db.Cars.Any(c => c.Id == r.CarId && c.OwnerId == userId), ct);
        if (reading is null)
            return CommandResult<int>.NotFound();

        db.Readings.Remove(reading);
        await db.SaveChangesAsync(ct);

        return CommandResult<int>.Ok(reading.CarId);
    }
}

using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Data;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.History;

public sealed class DeleteLogEntry(ScrutineerDbContext db)
{
    public async Task<CommandResult<int>> Execute(string userId, int entryId, CancellationToken ct = default)
    {
        var found = await db.Entries
            .Where(e => e.Id == entryId)
            .Join(db.Items, e => e.ServiceItemId, i => i.Id, (e, i) => new { Entry = e, i.CarId })
            .Where(x => db.Cars.Any(c => c.Id == x.CarId && c.OwnerId == userId))
            .FirstOrDefaultAsync(ct);
        if (found is null)
            return CommandResult<int>.NotFound();

        db.Entries.Remove(found.Entry);
        await db.SaveChangesAsync(ct);

        return CommandResult<int>.Ok(found.CarId);
    }
}

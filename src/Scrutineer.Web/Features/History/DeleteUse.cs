using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Data;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.History;

public sealed class DeleteUse(ScrutineerDbContext db)
{
    public async Task<CommandResult<int>> Execute(string userId, int useId, CancellationToken ct = default)
    {
        var use = await db.Uses
            .FirstOrDefaultAsync(u => u.Id == useId && db.Cars.Any(c => c.Id == u.CarId && c.OwnerId == userId), ct);
        if (use is null)
            return CommandResult<int>.NotFound();

        db.Uses.Remove(use);
        await db.SaveChangesAsync(ct);

        return CommandResult<int>.Ok(use.CarId);
    }
}

using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Features.Shared;
using Scrutineer.Web.Data;

namespace Scrutineer.Web.Features.Items;

public sealed class RemoveServiceItem(ScrutineerDbContext db)
{
    public async Task<CommandResult<int>> Execute(string userId, int itemId, CancellationToken ct = default)
    {
        var item = await db.Items
            .FirstOrDefaultAsync(i => i.Id == itemId && db.Cars.Any(c => c.Id == i.CarId && c.OwnerId == userId), ct);
        if (item is null)
            return new CommandResult<int>(false, new Dictionary<string, string>(), 0);

        db.Items.Remove(item);
        await db.SaveChangesAsync(ct);

        return CommandResult<int>.Ok(item.CarId);
    }
}

using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Items;
using Scrutineer.Web.Data;
using Scrutineer.Web.Features.Usage;

namespace Scrutineer.Web.Features.Items;

public sealed class GetNewItemForm(ScrutineerDbContext db)
{
    public async Task<ItemFormView?> Execute(string userId, int carId, CancellationToken ct = default)
    {
        if (!await db.Cars.OwnedBy(userId).AnyAsync(c => c.Id == carId, ct))
            return null;

        var useTypes = await db.UseTypes.VisibleTo(userId)
            .OrderBy(t => t.SortOrder)
            .Select(t => new UseTypeOption(t.Id, t.Name))
            .ToListAsync(ct);

        return new ItemFormView(0, carId, new ItemForm { Kind = ItemKind.Service }, useTypes);
    }
}

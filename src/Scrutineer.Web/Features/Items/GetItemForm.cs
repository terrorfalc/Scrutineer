using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Data;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Usage;

namespace Scrutineer.Web.Features.Items;

public sealed record ItemFormView(int ItemId, int CarId, ItemForm Form, IReadOnlyList<UseTypeOption> UseTypes);

public sealed class GetItemForm(ScrutineerDbContext db)
{
    public async Task<ItemFormView?> Execute(string userId, int itemId, CancellationToken ct = default)
    {
        var item = await db.Items
            .Include(i => i.Limits).ThenInclude(l => ((WearLimitRecord)l).Lives)
            .AsSplitQuery()
            .FirstOrDefaultAsync(i => i.Id == itemId && db.Cars.Any(c => c.Id == i.CarId && c.OwnerId == userId), ct);
        if (item is null)
            return null;

        var useTypes = await db.UseTypes.VisibleTo(userId)
            .OrderBy(t => t.SortOrder)
            .Select(t => new UseTypeOption(t.Id, t.Name))
            .ToListAsync(ct);

        return new ItemFormView(item.Id, item.CarId, ItemForm.FromRecord(item), useTypes);
    }
}

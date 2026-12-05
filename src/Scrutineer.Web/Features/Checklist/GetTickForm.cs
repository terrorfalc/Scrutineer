using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Items;
using Scrutineer.Web.Data;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.Checklist;

public sealed record TickFormView(int ItemId, int CarId, string ItemName, ItemKind Kind, DateOnly Today);

public sealed class GetTickForm(ScrutineerDbContext db, Clock clock)
{
    public async Task<TickFormView?> Execute(string userId, int itemId, CancellationToken ct = default)
    {
        var item = await db.Cars.OwnedBy(userId)
            .SelectMany(c => c.Items)
            .Where(i => i.Id == itemId)
            .Select(i => new { i.Id, i.CarId, i.Name, i.Kind })
            .FirstOrDefaultAsync(ct);

        return item is null ? null : new TickFormView(item.Id, item.CarId, item.Name, item.Kind, clock.Today());
    }
}

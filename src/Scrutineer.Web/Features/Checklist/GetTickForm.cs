using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Items;
using Scrutineer.Web.Data;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.Checklist;

/// <param name="LastOuting">The date of the car's latest logged use, offered as a shortcut when ticking off afterwards.</param>
public sealed record TickFormView(int ItemId, int CarId, string ItemName, ItemKind Kind, DateOnly Today, DateOnly? LastOuting = null);

public sealed class GetTickForm(ScrutineerDbContext db, Clock clock)
{
    public async Task<TickFormView?> Execute(string userId, int itemId, CancellationToken ct = default)
    {
        var item = await db.Cars.OwnedBy(userId)
            .SelectMany(c => c.Items)
            .Where(i => i.Id == itemId)
            .Select(i => new { i.Id, i.CarId, i.Name, i.Kind })
            .FirstOrDefaultAsync(ct);

        if (item is null)
            return null;

        var today = clock.Today();
        var lastOuting = await db.Uses.Where(u => u.CarId == item.CarId && u.Date <= today)
            .MaxAsync(u => (DateOnly?)u.Date, ct);
        return new TickFormView(item.Id, item.CarId, item.Name, item.Kind, today, lastOuting);
    }
}

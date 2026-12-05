using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Items;
using Scrutineer.Web.Data;

namespace Scrutineer.Web.Features.History;

public sealed record EntryEditView(
    int Id,
    int CarId,
    string ItemName,
    ItemKind Kind,
    DateOnly Date,
    LogOutcome Outcome,
    int? Odometer,
    string? Notes,
    string? PartUsed);

public sealed class GetEntryForEdit(ScrutineerDbContext db)
{
    public async Task<EntryEditView?> Execute(string userId, int entryId, CancellationToken ct = default)
        => await db.Entries
            .Where(e => e.Id == entryId)
            .Join(db.Items, e => e.ServiceItemId, i => i.Id, (e, i) => new { Entry = e, Item = i })
            .Where(x => db.Cars.Any(c => c.Id == x.Item.CarId && c.OwnerId == userId))
            .Select(x => new EntryEditView(
                x.Entry.Id, x.Item.CarId, x.Item.Name, x.Item.Kind, x.Entry.Date, x.Entry.Outcome,
                x.Entry.Odometer, x.Entry.Notes, x.Entry.PartUsed))
            .FirstOrDefaultAsync(ct);
}

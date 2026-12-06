using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Data;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.Items;

public sealed class AddServiceItem(ScrutineerDbContext db, BuildItemLimits build, Clock clock)
{
    public async Task<CommandResult<int>> Execute(string userId, int carId, ItemForm form, CancellationToken ct = default)
    {
        if (!await db.Cars.OwnedBy(userId).AnyAsync(c => c.Id == carId, ct))
            return CommandResult<int>.NotFound();

        var useTypeIds = await db.UseTypes.VisibleTo(userId).Select(t => t.Id).ToListAsync(ct);
        var built = build.Execute(form, useTypeIds);
        if (built.Errors.Count > 0)
            return new CommandResult<int>(true, built.Errors, 0);
        if (await db.Items.AnyNamedAsync(carId, form.Name, ct: ct))
            return new CommandResult<int>(true, new Dictionary<string, string> { ["Name"] = DuplicateName.Message(form.Name) }, 0);

        var lastOrder = await db.Items.Where(i => i.CarId == carId).MaxAsync(i => (int?)i.SortOrder, ct);
        var item = new ServiceItemRecord
        {
            CarId = carId,
            Name = form.Name.Trim(),
            Kind = form.Kind,
            SortOrder = (lastOrder ?? -1) + 1,
            Limits = [.. built.Limits],
            AddedOn = clock.Today(),
            AddedAtUtc = clock.UtcNow(),
        };
        db.Items.Add(item);
        await db.SaveChangesAsync(ct);

        return CommandResult<int>.Ok(item.Id);
    }
}

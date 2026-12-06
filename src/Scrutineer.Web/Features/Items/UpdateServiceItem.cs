using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Data;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.Items;

public sealed class UpdateServiceItem(ScrutineerDbContext db, BuildItemLimits build)
{
    public async Task<CommandResult> Execute(string userId, int itemId, ItemForm form, CancellationToken ct = default)
    {
        var item = await db.Items
            .Include(i => i.Limits).ThenInclude(l => ((WearLimitRecord)l).Lives)
            .AsSplitQuery()
            .FirstOrDefaultAsync(i => i.Id == itemId && db.Cars.Any(c => c.Id == i.CarId && c.OwnerId == userId), ct);
        if (item is null)
            return CommandResult.NotFound();

        var useTypeIds = await db.UseTypes.VisibleTo(userId).Select(t => t.Id).ToListAsync(ct);
        var built = build.Execute(form, useTypeIds);
        if (built.Errors.Count > 0)
            return CommandResult.Invalid(built.Errors);
        if (await db.Items.AnyNamedAsync(item.CarId, form.Name, item.Id, ct))
            return CommandResult.Invalid("Name", DuplicateName.Message(form.Name));

        db.Limits.RemoveRange(item.Limits);
        item.Name = form.Name.Trim();
        item.Kind = form.Kind;
        foreach (var limit in built.Limits)
            item.Limits.Add(limit);

        await db.SaveChangesAsync(ct);
        return CommandResult.Ok();
    }
}

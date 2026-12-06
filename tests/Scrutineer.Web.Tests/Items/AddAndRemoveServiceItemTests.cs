using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Items;
using Scrutineer.Web.Features.Shared;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.Items;

public class AddAndRemoveServiceItemTests
{
    private static async Task<CommandResult<int>> Add(TestDatabase db, string userId, int carId, ItemForm form)
    {
        await using var ctx = db.NewContext();
        return await new AddServiceItem(ctx, new BuildItemLimits(), TestClock.On(new DateOnly(2027, 6, 1))).Execute(userId, carId, form);
    }

    private static async Task<CommandResult<int>> Remove(TestDatabase db, string userId, int itemId)
    {
        await using var ctx = db.NewContext();
        return await new RemoveServiceItem(ctx).Execute(userId, itemId);
    }

    private static ItemForm Clutch()
    {
        var form = new ItemForm { Name = "Clutch", Kind = ItemKind.Service };
        form.WearLife[UseTypeIds.TrackDay] = 20;
        return form;
    }

    [Test]
    public async Task Adds_a_clutch_item_last()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);

        var result = await Add(db, TestDatabase.UserA, carId, Clutch());

        Assert.That(result.Succeeded, Is.True);
        await using var ctx = db.NewContext();
        var item = await ctx.Items.Include(i => i.Limits).SingleAsync(i => i.Id == result.Value);
        Assert.That(item.Name, Is.EqualTo("Clutch"));
        Assert.That(item.CarId, Is.EqualTo(carId));
        Assert.That(item.SortOrder, Is.EqualTo(6));
        Assert.That(item.Limits, Has.Count.EqualTo(1));
        Assert.That(item.AddedOn, Is.EqualTo(new DateOnly(2027, 6, 1)));
        Assert.That(item.AddedAtUtc, Is.Not.Null);
    }

    [Test]
    public async Task Removing_an_item_deletes_its_entries()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        int itemId;
        await using (var ctx = db.NewContext())
        {
            var item = await ctx.Items.SingleAsync(i => i.CarId == carId && i.Name == "Brake fluid");
            itemId = item.Id;
            item.Entries.Add(new LogEntryRecord
            {
                Date = new DateOnly(2027, 3, 1), Outcome = LogOutcome.Done,
                RecordedAtUtc = new DateTime(2027, 3, 1, 9, 0, 0, DateTimeKind.Utc),
            });
            await ctx.SaveChangesAsync();
        }

        var result = await Remove(db, TestDatabase.UserA, itemId);

        Assert.That(result.Succeeded, Is.True);
        Assert.That(result.Value, Is.EqualTo(carId));
        await using var check = db.NewContext();
        Assert.That(await check.Items.AnyAsync(i => i.Id == itemId), Is.False);
        Assert.That(await check.Entries.AnyAsync(e => e.ServiceItemId == itemId), Is.False);
        Assert.That(await check.Limits.AnyAsync(l => l.ServiceItemId == itemId), Is.False);
    }

    [Test]
    public async Task Another_users_car_or_item_is_not_found()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        int itemId;
        await using (var ctx = db.NewContext())
            itemId = await ctx.Items.Where(i => i.CarId == carId).Select(i => i.Id).FirstAsync();

        var add = await Add(db, TestDatabase.UserB, carId, Clutch());
        var remove = await Remove(db, TestDatabase.UserB, itemId);

        Assert.That(add.Found, Is.False);
        Assert.That(remove.Found, Is.False);
        await using var check = db.NewContext();
        Assert.That(await check.Items.CountAsync(i => i.CarId == carId), Is.EqualTo(6));
    }

    [Test]
    public async Task A_second_item_with_the_same_name_is_refused()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var form = Clutch();
        form.Name = " brake FLUID ";

        var result = await Add(db, TestDatabase.UserA, carId, form);

        Assert.That(result.Errors["Name"], Is.EqualTo("This car already has an item called brake FLUID."));
        var other = await db.AddTemplateCarAsync(TestDatabase.UserA, "Caterham");
        Assert.That((await Add(db, TestDatabase.UserA, other, Clutch())).Succeeded, Is.True, "names only need to differ within a car");
    }
}

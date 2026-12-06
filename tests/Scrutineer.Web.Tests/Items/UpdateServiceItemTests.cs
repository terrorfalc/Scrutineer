using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Due;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Limits;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Checklist;
using Scrutineer.Web.Features.Items;
using Scrutineer.Web.Features.Shared;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.Items;

public class UpdateServiceItemTests
{
    private static readonly DateOnly June1 = new(2027, 6, 1);

    private static async Task<int> ItemId(TestDatabase db, int carId, string name)
    {
        await using var ctx = db.NewContext();
        return await ctx.Items.Where(i => i.CarId == carId && i.Name == name).Select(i => i.Id).SingleAsync();
    }

    private static async Task<ItemForm> FormFor(TestDatabase db, int itemId)
    {
        await using var ctx = db.NewContext();
        var item = await ctx.Items.Include(i => i.Limits).ThenInclude(l => ((WearLimitRecord)l).Lives).SingleAsync(i => i.Id == itemId);
        return ItemForm.FromRecord(item);
    }

    private static async Task<CommandResult> Update(TestDatabase db, string userId, int itemId, ItemForm form)
    {
        await using var ctx = db.NewContext();
        return await new UpdateServiceItem(ctx, new BuildItemLimits()).Execute(userId, itemId, form);
    }

    private static async Task Seed(TestDatabase db, int carId)
    {
        await using var ctx = db.NewContext();
        var car = await ctx.Cars.Include(c => c.Items).Include(c => c.Uses).SingleAsync(c => c.Id == carId);
        car.Items.Single(i => i.Name == "Brake fluid").Entries.Add(new LogEntryRecord
        {
            Date = new DateOnly(2027, 3, 1), Outcome = LogOutcome.Done,
            RecordedAtUtc = new DateTime(2027, 3, 1, 9, 0, 0, DateTimeKind.Utc),
        });
        foreach (var day in new[] { new DateOnly(2027, 4, 10), new DateOnly(2027, 5, 10) })
            car.Uses.Add(new UseRecord
            {
                UseTypeId = UseTypeIds.TrackDay, Date = day, Intensity = Intensity.Typical,
                RecordedAtUtc = day.ToDateTime(new TimeOnly(18, 0), DateTimeKind.Utc),
            });
        await ctx.SaveChangesAsync();
    }

    private static async Task<ChecklistLine> BrakeFluid(TestDatabase db, string userId, int carId)
    {
        await using var ctx = db.NewContext();
        var handler = new GetChecklist(ctx, TestServices.EvaluateCar(TestClock.On(June1)), new DescribeChecklistItem(new DescribeLimit()));
        var view = await handler.Execute(userId, carId);
        return view!.Lines.Single(l => l.Name == "Brake fluid");
    }

    [Test]
    public async Task Changing_brake_fluid_to_two_track_days_applies_to_past_uses()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        await Seed(db, carId);
        var itemId = await ItemId(db, carId, "Brake fluid");
        Assert.That((await BrakeFluid(db, TestDatabase.UserA, carId)).Status, Is.EqualTo(DueStatus.Ok));

        var form = await FormFor(db, itemId);
        form.WearLife[UseTypeIds.TrackDay] = 2;
        var result = await Update(db, TestDatabase.UserA, itemId, form);

        Assert.That(result.Succeeded, Is.True);
        Assert.That((await BrakeFluid(db, TestDatabase.UserA, carId)).Status, Is.EqualTo(DueStatus.Due));
    }

    [Test]
    public async Task Invalid_form_changes_nothing()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(db, carId, "Brake fluid");

        var form = await FormFor(db, itemId);
        form.TimeAmount = 0;
        var result = await Update(db, TestDatabase.UserA, itemId, form);

        Assert.That(result.Errors, Does.ContainKey("TimeAmount"));
        var stored = await FormFor(db, itemId);
        Assert.That(stored.TimeAmount, Is.EqualTo(12));
        Assert.That(stored.WearLife[UseTypeIds.TrackDay], Is.EqualTo(3));
    }

    [Test]
    public async Task Form_round_trips_through_FromRecord()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(db, carId, "Brake fluid");

        var form = await FormFor(db, itemId);

        Assert.That(form.WearLife[UseTypeIds.TrackDay], Is.EqualTo(3));
        Assert.That(form.WearLife.Keys, Is.EqualTo(new[] { UseTypeIds.TrackDay }));
        Assert.That(form.TimeAmount, Is.EqualTo(12));
        Assert.That(form.TimeUnit, Is.EqualTo(TimeUnit.Months));
    }

    [Test]
    public async Task Another_users_item_is_not_found()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(db, carId, "Brake fluid");
        var form = await FormFor(db, itemId);
        form.Name = "Hacked";

        var result = await Update(db, TestDatabase.UserB, itemId, form);

        Assert.That(result.Found, Is.False);
        await using var ctx = db.NewContext();
        Assert.That(await ctx.Items.Where(i => i.Id == itemId).Select(i => i.Name).SingleAsync(), Is.EqualTo("Brake fluid"));
    }

    [Test]
    public async Task Renaming_to_another_items_name_is_refused_but_keeping_its_own_name_is_fine()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(db, carId, "Brake fluid");
        var form = await FormFor(db, itemId);

        Assert.That((await Update(db, TestDatabase.UserA, itemId, form)).Succeeded, Is.True);
        form.Name = "Gearbox oil";
        Assert.That((await Update(db, TestDatabase.UserA, itemId, form)).Errors["Name"], Is.EqualTo("This car already has an item called Gearbox oil."));
    }
}

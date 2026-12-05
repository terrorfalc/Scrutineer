using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Due;
using Scrutineer.Domain.Items;
using Scrutineer.Web.Features.Cars;
using Scrutineer.Web.Features.Checklist;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.Cars;

public class SetStartingPointsTests
{
    private static readonly DateOnly Today = new(2027, 6, 1);

    private static async Task<int> AddCar(TestDatabase db, string userId = TestDatabase.UserA)
    {
        using var ctx = db.NewContext();
        var result = await new AddCar(ctx, TestClock.On(Today)).Execute(userId, new AddCarCommand("Civic", null, null, null, null));
        return result.Value;
    }

    private static int ItemId(TestDatabase db, int carId, string name)
    {
        using var ctx = db.NewContext();
        return ctx.Items.Single(i => i.CarId == carId && i.Name == name).Id;
    }

    private static async Task<Scrutineer.Web.Features.Shared.CommandResult> Set(
        TestDatabase db, string userId, int carId, params StartingPoint[] points)
    {
        using var ctx = db.NewContext();
        return await new SetStartingPoints(ctx, TestClock.On(Today), TestServices.EvaluateCar(TestClock.On(Today))).Execute(userId, carId, points);
    }

    [Test]
    public async Task Service_items_get_done_and_inspect_items_get_replaced()
    {
        using var db = new TestDatabase();
        var carId = await AddCar(db);
        var fluid = ItemId(db, carId, "Brake fluid");
        var pads = ItemId(db, carId, "Brake pads (front)");
        var date = new DateOnly(2027, 3, 1);

        var result = await Set(db, TestDatabase.UserA, carId, new StartingPoint(fluid, date), new StartingPoint(pads, date));

        Assert.That(result.Succeeded, Is.True);
        using var ctx = db.NewContext();
        var entries = ctx.Entries.ToList();
        Assert.That(entries, Has.Count.EqualTo(2));
        Assert.That(entries.Single(e => e.ServiceItemId == fluid).Outcome, Is.EqualTo(LogOutcome.Done));
        Assert.That(entries.Single(e => e.ServiceItemId == pads).Outcome, Is.EqualTo(LogOutcome.Replaced));
        Assert.That(entries.All(e => e.Date == date), Is.True);
    }

    [Test]
    public async Task Not_sure_leaves_the_item_without_an_entry()
    {
        using var db = new TestDatabase();
        var carId = await AddCar(db);
        var fluid = ItemId(db, carId, "Brake fluid");

        var result = await Set(db, TestDatabase.UserA, carId, new StartingPoint(fluid, null));

        Assert.That(result.Succeeded, Is.True);
        using var ctx = db.NewContext();
        Assert.That(ctx.Entries.Count(), Is.Zero);
        var setup = await new GetSetupItems(ctx, TestServices.EvaluateCar(TestClock.On(Today))).Execute(TestDatabase.UserA, carId);
        Assert.That(setup!.Items.Select(i => i.ItemId), Does.Contain(fluid));
    }

    [Test]
    public async Task Future_date_is_rejected()
    {
        using var db = new TestDatabase();
        var carId = await AddCar(db);
        var fluid = ItemId(db, carId, "Brake fluid");

        var result = await Set(db, TestDatabase.UserA, carId, new StartingPoint(fluid, new DateOnly(2027, 6, 2)));

        Assert.That(result.Errors["Items[0].LastDone"], Is.EqualTo("That date is in the future."));
        using var ctx = db.NewContext();
        Assert.That(ctx.Entries.Count(), Is.Zero);
    }

    [Test]
    public async Task Another_users_car_is_not_found()
    {
        using var db = new TestDatabase();
        var carId = await AddCar(db);
        var fluid = ItemId(db, carId, "Brake fluid");

        var result = await Set(db, TestDatabase.UserB, carId, new StartingPoint(fluid, new DateOnly(2027, 3, 1)));

        Assert.That(result.Found, Is.False);
        using var ctx = db.NewContext();
        Assert.That(ctx.Entries.Count(), Is.Zero);
    }

    [Test]
    public async Task Item_from_a_different_car_is_not_found()
    {
        using var db = new TestDatabase();
        var carId = await AddCar(db);
        var otherCarId = await AddCar(db);
        var otherFluid = ItemId(db, otherCarId, "Brake fluid");
        var fluid = ItemId(db, carId, "Brake fluid");

        var result = await Set(db, TestDatabase.UserA, carId,
            new StartingPoint(fluid, new DateOnly(2027, 3, 1)), new StartingPoint(otherFluid, new DateOnly(2027, 3, 1)));

        Assert.That(result.Found, Is.False);
        using var ctx = db.NewContext();
        Assert.That(ctx.Entries.Count(), Is.Zero);
    }

    private static async Task<int> TemplateCarWithCheckedHarness(TestDatabase db)
    {
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        await using var ctx = db.NewContext();
        var harness = await ctx.Items.Include(i => i.Entries).SingleAsync(i => i.CarId == carId && i.Name == "Harness and seat check");
        harness.Entries.Add(new LogEntryRecord
        {
            Date = new DateOnly(2027, 5, 1), Outcome = LogOutcome.Checked,
            RecordedAtUtc = new DateTime(2027, 5, 1, 9, 0, 0, DateTimeKind.Utc),
        });
        await ctx.SaveChangesAsync();
        return carId;
    }

    private static async Task<ChecklistLine> HarnessLine(TestDatabase db, int carId)
    {
        await using var ctx = db.NewContext();
        var clock = TestClock.On(Today);
        var view = await new GetChecklist(ctx, TestServices.EvaluateCar(clock), new DescribeChecklistItem(new DescribeLimit()))
            .Execute(TestDatabase.UserA, carId);
        return view!.Lines.Single(l => l.Name == "Harness and seat check");
    }

    [Test]
    public async Task An_item_with_only_a_checked_entry_still_needs_and_accepts_a_starting_point()
    {
        using var db = new TestDatabase();
        var carId = await TemplateCarWithCheckedHarness(db);
        Assert.That((await HarnessLine(db, carId)).Status, Is.EqualTo(DueStatus.NeedsStartingPoint));
        var harness = ItemId(db, carId, "Harness and seat check");

        using (var ctx = db.NewContext())
        {
            var setup = await new GetSetupItems(ctx, TestServices.EvaluateCar(TestClock.On(Today))).Execute(TestDatabase.UserA, carId);
            Assert.That(setup!.Items.Select(i => i.ItemId), Does.Contain(harness));
        }

        var result = await Set(db, TestDatabase.UserA, carId, new StartingPoint(harness, new DateOnly(2025, 1, 1)));

        Assert.That(result.Succeeded, Is.True);
        Assert.That((await HarnessLine(db, carId)).Status, Is.Not.EqualTo(DueStatus.NeedsStartingPoint));
        using var check = db.NewContext();
        Assert.That(check.Entries.Count(e => e.ServiceItemId == harness), Is.EqualTo(2));
    }

    [Test]
    public async Task An_item_that_already_has_a_baseline_is_not_listed_or_changed()
    {
        using var db = new TestDatabase();
        var carId = await AddCar(db);
        var fluid = ItemId(db, carId, "Brake fluid");
        await Set(db, TestDatabase.UserA, carId, new StartingPoint(fluid, new DateOnly(2027, 3, 1)));

        using var ctx = db.NewContext();
        var setup = await new GetSetupItems(ctx, TestServices.EvaluateCar(TestClock.On(Today))).Execute(TestDatabase.UserA, carId);
        Assert.That(setup!.Items.Select(i => i.ItemId), Does.Not.Contain(fluid));

        var again = await Set(db, TestDatabase.UserA, carId, new StartingPoint(fluid, new DateOnly(2027, 4, 1)));
        Assert.That(again.Succeeded, Is.True);
        Assert.That(ctx.Entries.Count(e => e.ServiceItemId == fluid), Is.EqualTo(1));
    }
}

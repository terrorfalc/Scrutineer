using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Due;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Checklist;
using Scrutineer.Web.Features.History;
using Scrutineer.Web.Features.Items;
using Scrutineer.Web.Features.Usage;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.History;

public class EntryEditTests
{
    private static readonly DateOnly June1 = new(2027, 6, 1);

    private static async Task<int> SeedEntry(TestDatabase db, int carId, DateOnly date, bool withUses = false)
    {
        await using var ctx = db.NewContext();
        var car = await ctx.Cars.Include(c => c.Items).SingleAsync(c => c.Id == carId);
        var entry = new LogEntryRecord
        {
            Date = date, Outcome = LogOutcome.Done, Odometer = 12000, Notes = "Motul RBF600", PartUsed = "Fluid",
            RecordedAtUtc = new DateTime(2027, 5, 1, 9, 0, 0, DateTimeKind.Utc),
        };
        car.Items.Single(i => i.Name == "Brake fluid").Entries.Add(entry);
        if (withUses)
            foreach (var day in new[] { new DateOnly(2027, 4, 10), new DateOnly(2027, 4, 20) })
                car.Uses.Add(new UseRecord
                {
                    UseTypeId = UseTypeIds.TrackDay, Date = day, Intensity = Intensity.Typical,
                    RecordedAtUtc = day.ToDateTime(new TimeOnly(18, 0), DateTimeKind.Utc),
                });
        await ctx.SaveChangesAsync();
        return entry.Id;
    }

    private static async Task<ItemDetailView> BrakeFluid(TestDatabase db, int carId)
    {
        await using var ctx = db.NewContext();
        var itemId = await ctx.Items.Where(i => i.CarId == carId && i.Name == "Brake fluid").Select(i => i.Id).SingleAsync();
        return (await new GetItemDetail(ctx, TestServices.EvaluateCar(TestClock.On(June1)), new DescribeLimit())
            .Execute(TestDatabase.UserA, itemId))!;
    }

    private static UpdateEntryCommand Command(int id, DateOnly date, LogOutcome outcome = LogOutcome.Done)
        => new(id, date, outcome, 12000, "Motul RBF600", "Fluid");

    [Test]
    public async Task Changing_outcome_to_checked_on_a_service_item_is_refused()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var entryId = await SeedEntry(db, carId, new DateOnly(2027, 5, 1));

        await using var ctx = db.NewContext();
        var result = await new UpdateLogEntry(ctx, TestClock.On(June1), new CheckOdometerReading(ctx))
            .Execute(TestDatabase.UserA, Command(entryId, new DateOnly(2027, 5, 1), LogOutcome.Checked));

        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Errors, Contains.Key("Outcome"));
        await using var check = db.NewContext();
        Assert.That((await check.Entries.SingleAsync()).Outcome, Is.EqualTo(LogOutcome.Done));
    }

    [Test]
    public async Task Moving_a_done_date_earlier_counts_more_uses()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var entryId = await SeedEntry(db, carId, new DateOnly(2027, 5, 1), withUses: true);
        Assert.That((await BrakeFluid(db, carId)).Limits.Single(l => l.Kind == "Wear").PercentUsed, Is.EqualTo(0));

        await using (var ctx = db.NewContext())
        {
            var result = await new UpdateLogEntry(ctx, TestClock.On(June1), new CheckOdometerReading(ctx))
                .Execute(TestDatabase.UserA, Command(entryId, new DateOnly(2027, 4, 1)));
            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.Value, Is.EqualTo(carId));
        }

        Assert.That((await BrakeFluid(db, carId)).Limits.Single(l => l.Kind == "Wear").PercentUsed, Is.EqualTo(67));
        await using var check = db.NewContext();
        Assert.That((await check.Entries.SingleAsync()).RecordedAtUtc, Is.EqualTo(new DateTime(2027, 5, 1, 9, 0, 0, DateTimeKind.Utc)));
    }

    [Test]
    public async Task Delete_entry_leaves_the_item_needing_a_starting_point()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var entryId = await SeedEntry(db, carId, new DateOnly(2027, 5, 1));

        await using (var ctx = db.NewContext())
        {
            var result = await new DeleteLogEntry(ctx).Execute(TestDatabase.UserA, entryId);
            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.Value, Is.EqualTo(carId));
        }

        Assert.That((await BrakeFluid(db, carId)).Status, Is.EqualTo(DueStatus.NeedsStartingPoint));
    }

    [Test]
    public async Task Get_returns_the_entry()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var entryId = await SeedEntry(db, carId, new DateOnly(2027, 5, 1));

        await using var ctx = db.NewContext();
        var view = await new GetEntryForEdit(ctx).Execute(TestDatabase.UserA, entryId);

        Assert.That(view, Is.EqualTo(new EntryEditView(
            entryId, carId, "Brake fluid", ItemKind.Service, new DateOnly(2027, 5, 1), LogOutcome.Done, 12000, "Motul RBF600", "Fluid")));
    }

    [Test]
    public async Task Another_users_entry_is_not_found()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var entryId = await SeedEntry(db, carId, new DateOnly(2027, 5, 1));

        await using var ctx = db.NewContext();
        Assert.That(await new GetEntryForEdit(ctx).Execute(TestDatabase.UserB, entryId), Is.Null);
        var update = await new UpdateLogEntry(ctx, TestClock.On(June1), new CheckOdometerReading(ctx))
            .Execute(TestDatabase.UserB, Command(entryId, new DateOnly(2027, 4, 1)));
        Assert.That(update.Found, Is.False);
        Assert.That((await new DeleteLogEntry(ctx).Execute(TestDatabase.UserB, entryId)).Found, Is.False);

        await using var check = db.NewContext();
        var entry = await check.Entries.SingleAsync();
        Assert.That(entry.Date, Is.EqualTo(new DateOnly(2027, 5, 1)));
    }

    [Test]
    public async Task Missing_entry_is_not_found()
    {
        using var db = new TestDatabase();
        await db.AddTemplateCarAsync(TestDatabase.UserA);

        await using var ctx = db.NewContext();
        Assert.That(await new GetEntryForEdit(ctx).Execute(TestDatabase.UserA, 999), Is.Null);
        Assert.That((await new UpdateLogEntry(ctx, TestClock.On(June1), new CheckOdometerReading(ctx)).Execute(TestDatabase.UserA, Command(999, June1))).Found, Is.False);
        Assert.That((await new DeleteLogEntry(ctx).Execute(TestDatabase.UserA, 999)).Found, Is.False);
    }

    [Test]
    public async Task Odometer_lower_than_the_cars_readings_is_refused()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var entryId = await SeedEntry(db, carId, new DateOnly(2027, 5, 1));
        await using (var seed = db.NewContext())
        {
            var car = await seed.Cars.Include(c => c.Readings).SingleAsync(c => c.Id == carId);
            car.Readings.Add(new OdometerRecord { Date = new DateOnly(2027, 4, 1), Miles = 12000 });
            await seed.SaveChangesAsync();
        }

        await using var ctx = db.NewContext();
        var result = await new UpdateLogEntry(ctx, TestClock.On(June1), new CheckOdometerReading(ctx))
            .Execute(TestDatabase.UserA, new UpdateEntryCommand(entryId, new DateOnly(2027, 5, 1), LogOutcome.Done, 1000, "changed", null));

        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Errors["Odometer"], Does.StartWith("That's lower than the 12,000 miles"));
        await using var check = db.NewContext();
        var entry = await check.Entries.SingleAsync();
        Assert.That(entry.Odometer, Is.EqualTo(12000));
        Assert.That(entry.Notes, Is.EqualTo("Motul RBF600"));
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Scrutineer.Domain.Due;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Checklist;
using Scrutineer.Web.Features.Shared;
using Scrutineer.Web.Features.Usage;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.Checklist;

public class TickServiceItemTests
{
    private static readonly DateOnly June1 = new(2027, 6, 1);
    private static readonly DateTimeOffset Evening = new(2027, 6, 1, 18, 0, 0, TimeSpan.Zero);

    private static Clock ClockOver(FakeTimeProvider time) => new(time, Options.Create(new ClockOptions()), NullLogger<Clock>.Instance);

    private static async Task<int> ItemId(TestDatabase db, int carId, string name)
    {
        await using var ctx = db.NewContext();
        return await ctx.Items.Where(i => i.CarId == carId && i.Name == name).Select(i => i.Id).SingleAsync();
    }

    private static async Task Seed(TestDatabase db, int carId, string item, DateOnly date, LogOutcome outcome)
    {
        await using var ctx = db.NewContext();
        var record = await ctx.Items.Include(i => i.Entries).SingleAsync(i => i.CarId == carId && i.Name == item);
        record.Entries.Add(new LogEntryRecord
        {
            Date = date, Outcome = outcome, RecordedAtUtc = new DateTime(2027, 3, 1, 9, 0, 0, DateTimeKind.Utc),
        });
        await ctx.SaveChangesAsync();
    }

    private static async Task<CommandResult<int>> Tick(TestDatabase db, string userId, Clock clock, TickCommand command)
    {
        await using var ctx = db.NewContext();
        return await new TickServiceItem(ctx, clock, new CheckOdometerReading(ctx)).Execute(userId, command);
    }

    private static TickCommand Command(int itemId, LogOutcome outcome, DateOnly? date = null)
        => new(itemId, outcome, date ?? June1, null, null, null);

    private static async Task<ChecklistLine> Line(TestDatabase db, int carId, string item, Clock clock)
    {
        await using var ctx = db.NewContext();
        var handler = new GetChecklist(ctx, TestServices.EvaluateCar(clock), new DescribeChecklistItem(new DescribeLimit()));
        var view = await handler.Execute(TestDatabase.UserA, carId);
        return view!.Lines.Single(l => l.Name == item);
    }

    [Test]
    public async Task Checked_fine_the_same_evening_clears_the_inspection()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        await Seed(db, carId, "Brake pads (front)", new DateOnly(2027, 3, 1), LogOutcome.Replaced);
        var time = new FakeTimeProvider(Evening);
        var clock = ClockOver(time);

        await using (var ctx = db.NewContext())
        {
            var logged = await new LogUse(ctx, clock, new CheckOdometerReading(ctx)).Execute(
                TestDatabase.UserA, new LogUseCommand(carId, UseTypeIds.TrackDay, June1, "Snetterton", Intensity.Typical, null, null));
            Assert.That(logged.Succeeded, Is.True);
        }
        Assert.That((await Line(db, carId, "Brake pads (front)", clock)).Status, Is.EqualTo(DueStatus.Due));

        time.SetUtcNow(new DateTimeOffset(2027, 6, 1, 21, 0, 0, TimeSpan.Zero));
        var itemId = await ItemId(db, carId, "Brake pads (front)");
        var result = await Tick(db, TestDatabase.UserA, clock, Command(itemId, LogOutcome.Checked));

        Assert.That(result.Succeeded, Is.True);
        Assert.That(result.Value, Is.EqualTo(carId));
        Assert.That((await Line(db, carId, "Brake pads (front)", clock)).Status, Is.EqualTo(DueStatus.Ok));
    }

    [Test]
    public async Task Replaced_resets_the_guide_wear_too()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        await Seed(db, carId, "Brake pads (front)", new DateOnly(2027, 3, 1), LogOutcome.Replaced);
        var clock = TestClock.At(Evening);

        var itemId = await ItemId(db, carId, "Brake pads (front)");
        await Tick(db, TestDatabase.UserA, clock, Command(itemId, LogOutcome.Replaced));

        var line = await Line(db, carId, "Brake pads (front)", clock);
        Assert.That(line.Note, Does.Contain("roughly 4 track days left"));
    }

    [Test]
    public async Task Done_on_a_service_item_resets_it()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        await Seed(db, carId, "Brake fluid", new DateOnly(2025, 1, 1), LogOutcome.Done);
        var clock = TestClock.At(Evening);
        Assert.That((await Line(db, carId, "Brake fluid", clock)).Status, Is.EqualTo(DueStatus.Overdue));

        var itemId = await ItemId(db, carId, "Brake fluid");
        var result = await Tick(db, TestDatabase.UserA, clock, Command(itemId, LogOutcome.Done));

        Assert.That(result.Succeeded, Is.True);
        Assert.That((await Line(db, carId, "Brake fluid", clock)).Status, Is.EqualTo(DueStatus.Ok));
    }

    [Test]
    public async Task Checked_is_refused_for_a_service_item()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(db, carId, "Brake fluid");

        var result = await Tick(db, TestDatabase.UserA, TestClock.At(Evening), Command(itemId, LogOutcome.Checked));

        Assert.That(result.Errors["Outcome"], Is.EqualTo("Choose what you did."));
        await using var ctx = db.NewContext();
        Assert.That(ctx.Entries.Count(), Is.Zero);
    }

    [Test]
    public async Task Done_is_refused_for_an_inspect_item()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(db, carId, "Brake pads (front)");

        var result = await Tick(db, TestDatabase.UserA, TestClock.At(Evening), Command(itemId, LogOutcome.Done));

        Assert.That(result.Errors["Outcome"], Is.EqualTo("Choose what you did."));
    }

    [Test]
    public async Task Future_date_is_rejected()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(db, carId, "Brake fluid");

        var result = await Tick(db, TestDatabase.UserA, TestClock.At(Evening), Command(itemId, LogOutcome.Done, June1.AddDays(1)));

        Assert.That(result.Errors.ContainsKey("Date"), Is.True);
        await using var ctx = db.NewContext();
        Assert.That(ctx.Entries.Count(), Is.Zero);
    }

    [Test]
    public async Task Another_users_item_is_not_found()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(db, carId, "Brake fluid");

        var result = await Tick(db, TestDatabase.UserB, TestClock.At(Evening), Command(itemId, LogOutcome.Done));

        Assert.That(result.Found, Is.False);
        await using var ctx = db.NewContext();
        Assert.That(ctx.Entries.Count(), Is.Zero);
    }

    [Test]
    public async Task Odometer_lower_than_the_cars_readings_is_refused()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        await using (var ctx = db.NewContext())
        {
            var car = await ctx.Cars.Include(c => c.Readings).SingleAsync(c => c.Id == carId);
            car.Readings.Add(new OdometerRecord { Date = new DateOnly(2027, 5, 1), Miles = 12000 });
            await ctx.SaveChangesAsync();
        }
        var itemId = await ItemId(db, carId, "Brake fluid");

        var result = await Tick(db, TestDatabase.UserA, TestClock.At(Evening),
            new TickCommand(itemId, LogOutcome.Done, June1, 1000, null, null));

        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Errors["Odometer"], Does.StartWith("That's lower than the 12,000 miles"));
        await using var check = db.NewContext();
        Assert.That(check.Entries.Count(), Is.Zero);
    }
}

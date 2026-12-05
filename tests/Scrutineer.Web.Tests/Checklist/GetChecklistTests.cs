using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Due;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Checklist;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.Checklist;

public class GetChecklistTests
{
    private static readonly DateOnly June1 = new(2027, 6, 1);

    private static async Task<ChecklistView?> Get(TestDatabase db, string userId, int carId)
    {
        await using var ctx = db.NewContext();
        var handler = new GetChecklist(ctx, TestServices.EvaluateCar(TestClock.On(June1)), new DescribeChecklistItem(new DescribeLimit()));
        return await handler.Execute(userId, carId);
    }

    private static async Task Seed(TestDatabase db, int carId, Action<CarRecord> seed)
    {
        await using var ctx = db.NewContext();
        var car = await ctx.Cars.Include(c => c.Items).Include(c => c.Uses).SingleAsync(c => c.Id == carId);
        seed(car);
        await ctx.SaveChangesAsync();
    }

    private static void Entry(CarRecord car, string item, DateOnly date, LogOutcome outcome)
        => car.Items.Single(i => i.Name == item).Entries.Add(new LogEntryRecord
        {
            Date = date, Outcome = outcome, RecordedAtUtc = date.ToDateTime(new TimeOnly(9, 0), DateTimeKind.Utc),
        });

    private static void Use(CarRecord car, DateOnly date, string? venue = null)
        => car.Uses.Add(new UseRecord
        {
            UseTypeId = UseTypeIds.TrackDay, Date = date, Venue = venue, Intensity = Intensity.Typical,
            RecordedAtUtc = date.ToDateTime(new TimeOnly(18, 0), DateTimeKind.Utc),
        });

    [Test]
    public async Task New_car_needs_starting_points_everywhere()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);

        var view = await Get(db, TestDatabase.UserA, carId);

        Assert.That(view!.Lines, Has.Count.EqualTo(11));
        Assert.That(view.Lines.All(l => l.Status == DueStatus.NeedsStartingPoint), Is.True);
        Assert.That(view.ToDoCount, Is.Zero);
    }

    [Test]
    public async Task Overdue_comes_first_then_due_then_starting_points_then_ok()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        await Seed(db, carId, car =>
        {
            Entry(car, "Brake fluid", new DateOnly(2027, 1, 1), LogOutcome.Done);
            Use(car, new DateOnly(2027, 2, 10));
            Use(car, new DateOnly(2027, 3, 10));
            Use(car, new DateOnly(2027, 4, 10));
            Use(car, new DateOnly(2027, 5, 20));
            Entry(car, "Wheel nut torque check", new DateOnly(2027, 5, 1), LogOutcome.Done);
            Entry(car, "Battery and kill switch", new DateOnly(2027, 5, 1), LogOutcome.Done);
        });

        var view = await Get(db, TestDatabase.UserA, carId);

        Assert.That(view!.Lines[0].Name, Is.EqualTo("Brake fluid"));
        Assert.That(view.Lines[0].Status, Is.EqualTo(DueStatus.Overdue));
        Assert.That(view.Lines[1].Name, Is.EqualTo("Wheel nut torque check"));
        Assert.That(view.Lines[1].Status, Is.EqualTo(DueStatus.Due));
        Assert.That(view.Lines[^1].Name, Is.EqualTo("Battery and kill switch"));
        Assert.That(view.Lines[^1].Status, Is.EqualTo(DueStatus.Ok));
        Assert.That(view.ToDoCount, Is.EqualTo(2));
    }

    [Test]
    public async Task Pads_due_after_an_outing_say_check_after_the_venue()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        await Seed(db, carId, car =>
        {
            Entry(car, "Brake pads (front)", new DateOnly(2027, 3, 1), LogOutcome.Replaced);
            Use(car, new DateOnly(2027, 5, 1), "Snetterton");
        });

        var view = await Get(db, TestDatabase.UserA, carId);

        var pads = view!.Lines.Single(l => l.Name == "Brake pads (front)");
        Assert.That(pads.Status, Is.EqualTo(DueStatus.Due));
        Assert.That(pads.Headline, Is.EqualTo("check after Snetterton"));
    }

    [Test]
    public async Task Lists_my_other_cars_for_the_switcher()
    {
        using var db = new TestDatabase();
        var elise = await db.AddTemplateCarAsync(TestDatabase.UserA, "Elise");
        var caterham = await db.AddTemplateCarAsync(TestDatabase.UserA, "Caterham");
        await db.AddTemplateCarAsync(TestDatabase.UserB, "Other");

        var view = await Get(db, TestDatabase.UserA, elise);

        Assert.That(view!.CarName, Is.EqualTo("Elise"));
        Assert.That(view.OtherCars.Select(c => (c.Id, c.Name)), Is.EqualTo(new[] { (caterham, "Caterham") }));
    }

    [Test]
    public async Task Another_users_car_is_null()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);

        Assert.That(await Get(db, TestDatabase.UserB, carId), Is.Null);
    }
}

using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Checklist;
using Scrutineer.Web.Features.Items;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.Items;

public class GetItemDetailTests
{
    private static readonly DateOnly June1 = new(2027, 6, 1);

    private static async Task<ItemDetailView?> Get(TestDatabase db, string userId, int itemId)
    {
        await using var ctx = db.NewContext();
        return await new GetItemDetail(ctx, TestServices.EvaluateCar(TestClock.On(June1)), new DescribeLimit()).Execute(userId, itemId);
    }

    private static async Task<int> Seed(TestDatabase db, int carId, params (DateOnly Date, LogOutcome Outcome)[] entries)
    {
        await using var ctx = db.NewContext();
        var car = await ctx.Cars.Include(c => c.Items).Include(c => c.Uses).SingleAsync(c => c.Id == carId);
        var item = car.Items.Single(i => i.Name == "Brake fluid");
        foreach (var (date, outcome) in entries)
            item.Entries.Add(new LogEntryRecord
            {
                Date = date, Outcome = outcome, RecordedAtUtc = date.ToDateTime(new TimeOnly(9, 0), DateTimeKind.Utc),
            });
        car.Uses.Add(new UseRecord
        {
            UseTypeId = UseTypeIds.TrackDay, Date = new DateOnly(2027, 4, 10), Intensity = Intensity.Typical,
            RecordedAtUtc = new DateTime(2027, 4, 10, 18, 0, 0, DateTimeKind.Utc),
        });
        await ctx.SaveChangesAsync();
        return item.Id;
    }

    [Test]
    public async Task Shows_percentage_used_for_wear()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await Seed(db, carId, (new DateOnly(2027, 3, 1), LogOutcome.Done));

        var view = await Get(db, TestDatabase.UserA, itemId);

        Assert.That(view!.Name, Is.EqualTo("Brake fluid"));
        var wear = view.Limits.Single(l => l.Kind == "Wear");
        Assert.That(wear.PercentUsed, Is.EqualTo(33));
    }

    [Test]
    public async Task Shows_life_used_for_every_limit_and_marks_the_deciding_one()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await Seed(db, carId, (new DateOnly(2027, 3, 1), LogOutcome.Done));

        var view = await Get(db, TestDatabase.UserA, itemId);

        var time = view!.Limits.Single(l => l.Kind == "Time");
        Assert.That(time.PercentUsed, Is.EqualTo(25));
        Assert.That(time.Deciding, Is.False);
        Assert.That(view.Limits.Single(l => l.Kind == "Wear").Deciding, Is.True);
    }

    [Test]
    public async Task Explains_how_each_limit_is_worked_out()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await Seed(db, carId, (new DateOnly(2027, 3, 1), LogOutcome.Done));

        var view = await Get(db, TestDatabase.UserA, itemId);

        Assert.That(view!.Limits.Single(l => l.Kind == "Wear").Working, Is.EqualTo(new[]
        {
            "Counted from 1 Mar 2027 (done)",
            "Lasts 3 track days or 10 sprints",
            "33% used so far",
            "One typical track day uses about 33%",
        }));
        Assert.That(view.Limits.Single(l => l.Kind == "Time").Working, Is.EqualTo(new[]
        {
            "Counted from 1 Mar 2027 (done)",
            "Every 12 months, so due 1 Mar 2028",
            "25% used so far",
        }));
        Assert.That(view.HowHard, Is.EqualTo("Light outings count 0.5×, typical 1×, heavy 1.5×"));
    }

    [Test]
    public async Task Entries_latest_first()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await Seed(db, carId,
            (new DateOnly(2026, 3, 1), LogOutcome.Done),
            (new DateOnly(2027, 3, 1), LogOutcome.Replaced),
            (new DateOnly(2026, 9, 1), LogOutcome.Checked));

        var view = await Get(db, TestDatabase.UserA, itemId);

        Assert.That(view!.Entries.Select(e => e.Date), Is.EqualTo(new[]
        {
            new DateOnly(2027, 3, 1), new DateOnly(2026, 9, 1), new DateOnly(2026, 3, 1),
        }));
    }

    [Test]
    public async Task Another_users_item_is_null()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await Seed(db, carId, (new DateOnly(2027, 3, 1), LogOutcome.Done));

        Assert.That(await Get(db, TestDatabase.UserB, itemId), Is.Null);
    }
}

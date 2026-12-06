using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Limits;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Cars;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.Cars;

public class AddCarTests
{
    private static readonly DateOnly Today = new(2027, 6, 1);

    private static AddCarCommand Command(string name = "Civic", string? registration = null, int? year = null)
        => new(name, registration, null, null, year);

    private static async Task<int> Add(TestDatabase db, string userId = TestDatabase.UserA, AddCarCommand? command = null)
    {
        using var ctx = db.NewContext();
        var result = await new AddCar(ctx, TestClock.On(Today)).Execute(userId, command ?? Command());
        Assert.That(result.Succeeded, Is.True);
        return result.Value;
    }

    private static List<ServiceItemRecord> LoadItems(TestDatabase db, int carId)
    {
        using var ctx = db.NewContext();
        return ctx.Cars.Where(c => c.Id == carId)
            .Include(c => c.Items).ThenInclude(i => i.Limits).ThenInclude(l => ((WearLimitRecord)l).Lives)
            .AsSplitQuery()
            .Single().Items.OrderBy(i => i.SortOrder).ToList();
    }

    [Test]
    public async Task Adds_the_six_template_items_in_order()
    {
        using var db = new TestDatabase();
        var items = LoadItems(db, await Add(db));

        Assert.That(items.Select(i => i.Name), Is.EqualTo(new[]
        {
            "Brake fluid", "Brake pads (front)", "Brake pads (rear)", "Tyres", "Engine oil and filter",
            "Gearbox oil",
        }));
        Assert.That(items.Select(i => i.SortOrder), Is.EqualTo(Enumerable.Range(0, 6)));
    }

    [Test]
    public async Task Tyres_and_pads_are_inspect_and_replace()
    {
        using var db = new TestDatabase();
        var items = LoadItems(db, await Add(db));

        var inspect = items.Where(i => i.Kind == ItemKind.InspectAndReplace).Select(i => i.Name);
        Assert.That(inspect, Is.EquivalentTo(new[] { "Brake pads (front)", "Brake pads (rear)", "Tyres" }));
        Assert.That(items.Count(i => i.Kind == ItemKind.Service), Is.EqualTo(3));
    }

    [Test]
    public async Task Brake_fluid_lasts_three_track_days_ten_sprints_or_twelve_months()
    {
        using var db = new TestDatabase();
        var fluid = LoadItems(db, await Add(db)).Single(i => i.Name == "Brake fluid");

        var wear = fluid.Limits.OfType<WearLimitRecord>().Single();
        Assert.That(wear.Lives.Select(l => (l.UseTypeId, l.Life)), Is.EquivalentTo(new[] { (1, 3m), (2, 10m) }));
        Assert.That(wear.RoadMilesLife, Is.Null);
        Assert.That(wear.GuideOnly, Is.False);
        var time = fluid.Limits.OfType<TimeLimitRecord>().Single();
        Assert.That((time.Unit, time.Amount), Is.EqualTo((TimeUnit.Months, 12)));
    }

    [Test]
    public async Task Pad_wear_is_a_guide_only()
    {
        using var db = new TestDatabase();
        var pads = LoadItems(db, await Add(db)).Single(i => i.Name == "Brake pads (front)");

        Assert.That(pads.Limits.OfType<WearLimitRecord>().Single().GuideOnly, Is.True);
        Assert.That(pads.Limits.OfType<OutingsLimitRecord>().Single().Count, Is.EqualTo(1));
    }

    [Test]
    public async Task Two_cars_get_separate_limit_rows()
    {
        using var db = new TestDatabase();
        var first = LoadItems(db, await Add(db));
        var second = LoadItems(db, await Add(db));

        var firstIds = first.SelectMany(i => i.Limits).Select(l => l.Id).ToList();
        var secondIds = second.SelectMany(i => i.Limits).Select(l => l.Id).ToList();
        Assert.That(firstIds, Is.Not.Empty);
        Assert.That(firstIds.Intersect(secondIds), Is.Empty);
    }

    [Test]
    public async Task Registration_is_normalised()
    {
        using var db = new TestDatabase();
        var id = await Add(db, command: Command(registration: " ab12 cde "));

        using var ctx = db.NewContext();
        Assert.That(ctx.Cars.Single(c => c.Id == id).Registration, Is.EqualTo("AB12CDE"));
    }

    [Test]
    public async Task Blank_name_is_rejected()
    {
        using var db = new TestDatabase();
        using var ctx = db.NewContext();

        var result = await new AddCar(ctx, TestClock.On(Today)).Execute(TestDatabase.UserA, Command("   "));

        Assert.That(result.Errors["Name"], Is.EqualTo("Give the car a name."));
        using var check = db.NewContext();
        Assert.That(check.Cars.Count(), Is.Zero);
    }

    [Test]
    public async Task Year_next_year_plus_one_is_rejected()
    {
        using var db = new TestDatabase();
        using var ctx = db.NewContext();

        var result = await new AddCar(ctx, TestClock.On(Today)).Execute(TestDatabase.UserA, Command(year: 2029));

        Assert.That(result.Errors.Keys, Does.Contain("Year"));
        using var check = db.NewContext();
        Assert.That(check.Cars.Count(), Is.Zero);
    }

    [Test]
    public async Task Template_items_are_stamped_with_the_day_they_were_added()
    {
        using var db = new TestDatabase();
        var items = LoadItems(db, await Add(db));
        Assert.That(items.Select(i => i.AddedOn).Distinct(), Is.EqualTo(new DateOnly?[] { Today }));
        Assert.That(items.All(i => i.AddedAtUtc is not null), Is.True);
    }
}

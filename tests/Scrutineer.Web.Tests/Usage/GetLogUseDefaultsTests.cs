using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Usage;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.Usage;

public class GetLogUseDefaultsTests
{
    private static readonly DateOnly Today = new(2027, 6, 1);

    private static UseRecord Use(int useTypeId, DateOnly date, string? venue, int minutes = 0) => new()
    {
        UseTypeId = useTypeId,
        Date = date,
        Venue = venue,
        Intensity = Intensity.Typical,
        RecordedAtUtc = new DateTime(2027, 6, 1, 12, minutes, 0, DateTimeKind.Utc),
    };

    private static int AddCar(TestDatabase db, string owner, params UseRecord[] uses)
    {
        using var ctx = db.NewContext();
        var car = new CarRecord { OwnerId = owner, Name = "Civic", Uses = uses.ToList() };
        ctx.Cars.Add(car);
        ctx.SaveChanges();
        return car.Id;
    }

    private static async Task<LogUseDefaults?> Get(TestDatabase db, string userId, int carId)
    {
        using var ctx = db.NewContext();
        return await new GetLogUseDefaults(ctx, TestClock.On(Today)).Execute(userId, carId);
    }

    [Test]
    public async Task Preselects_the_last_used_type()
    {
        using var db = new TestDatabase();
        db.AddSprintUseType();
        var carId = AddCar(db, TestDatabase.UserA,
            Use(UseTypeIds.TrackDay, new DateOnly(2027, 4, 1), null),
            Use(TestUseTypes.Sprint, new DateOnly(2027, 5, 1), null));

        var defaults = await Get(db, TestDatabase.UserA, carId);

        Assert.That(defaults!.SelectedUseTypeId, Is.EqualTo(TestUseTypes.Sprint));
        Assert.That(defaults.CarName, Is.EqualTo("Civic"));
        Assert.That(defaults.Today, Is.EqualTo(Today));
        Assert.That(defaults.UseTypes.Select(t => t.Id), Is.EqualTo(new[] { UseTypeIds.TrackDay, TestUseTypes.Sprint }));
    }

    [Test]
    public async Task Defaults_to_track_day_with_no_uses()
    {
        using var db = new TestDatabase();
        var carId = AddCar(db, TestDatabase.UserA);

        var defaults = await Get(db, TestDatabase.UserA, carId);

        Assert.That(defaults!.SelectedUseTypeId, Is.EqualTo(UseTypeIds.TrackDay));
        Assert.That(defaults.RecentVenues, Is.Empty);
    }

    [Test]
    public async Task Recent_venues_are_distinct_latest_first_across_my_cars()
    {
        using var db = new TestDatabase();
        var carId = AddCar(db, TestDatabase.UserA,
            Use(UseTypeIds.TrackDay, new DateOnly(2027, 6, 1), "Snetterton"),
            Use(UseTypeIds.TrackDay, new DateOnly(2027, 4, 1), "Snetterton"));
        AddCar(db, TestDatabase.UserA, Use(UseTypeIds.TrackDay, new DateOnly(2027, 5, 1), "Curborough"));
        AddCar(db, TestDatabase.UserB, Use(UseTypeIds.TrackDay, new DateOnly(2027, 5, 15), "Brands"));

        var defaults = await Get(db, TestDatabase.UserA, carId);

        Assert.That(defaults!.RecentVenues, Is.EqualTo(new[] { "Snetterton", "Curborough" }));
    }

    [Test]
    public async Task Another_users_car_is_null()
    {
        using var db = new TestDatabase();
        var carId = AddCar(db, TestDatabase.UserB);

        Assert.That(await Get(db, TestDatabase.UserA, carId), Is.Null);
    }

    [Test]
    public async Task Recent_venues_ignore_case_and_keep_the_latest_spelling()
    {
        using var db = new TestDatabase();
        var carId = AddCar(db, TestDatabase.UserA,
            Use(UseTypeIds.TrackDay, new DateOnly(2027, 6, 1), "Curborough"),
            Use(UseTypeIds.TrackDay, new DateOnly(2027, 4, 1), "curborough"));

        var defaults = await Get(db, TestDatabase.UserA, carId);

        Assert.That(defaults!.RecentVenues, Is.EqualTo(new[] { "Curborough" }));
    }
}

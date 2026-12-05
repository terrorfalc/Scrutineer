using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Shared;
using Scrutineer.Web.Features.Usage;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.Usage;

public class LogUseTests
{
    private static readonly DateTimeOffset Now = new(2027, 6, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Day = new(2027, 6, 1);

    private static int AddCar(TestDatabase db, string owner = TestDatabase.UserA, params OdometerRecord[] readings)
    {
        using var ctx = db.NewContext();
        var car = new CarRecord { OwnerId = owner, Name = "Civic", Readings = readings.ToList() };
        ctx.Cars.Add(car);
        ctx.SaveChanges();
        return car.Id;
    }

    private static async Task<CommandResult> Log(TestDatabase db, string userId, LogUseCommand command, DateTimeOffset? now = null)
    {
        using var ctx = db.NewContext();
        var clock = new Clock(new FakeTimeProvider(now ?? Now), Options.Create(new ClockOptions()), NullLogger<Clock>.Instance);
        return await new LogUse(ctx, clock, new CheckOdometerReading(ctx)).Execute(userId, command);
    }

    private static LogUseCommand Command(int carId, int useTypeId = UseTypeIds.TrackDay, DateOnly? date = null,
        string? venue = "Snetterton", int? odometer = null, string? notes = null)
        => new(carId, useTypeId, date ?? Day, venue, Intensity.Typical, odometer, notes);

    [Test]
    public async Task Logs_a_track_day()
    {
        using var db = new TestDatabase();
        var carId = AddCar(db);

        var result = await Log(db, TestDatabase.UserA, Command(carId));

        Assert.That(result.Succeeded, Is.True);
        using var ctx = db.NewContext();
        var use = ctx.Uses.Single();
        Assert.That((use.CarId, use.UseTypeId, use.Date, use.Venue, use.Intensity),
            Is.EqualTo((carId, UseTypeIds.TrackDay, Day, "Snetterton", Intensity.Typical)));
        Assert.That(use.RecordedAtUtc, Is.EqualTo(Now.UtcDateTime));
        Assert.That(ctx.Readings.Count(), Is.Zero);
    }

    [Test]
    public async Task Odometer_creates_a_reading_too()
    {
        using var db = new TestDatabase();
        var carId = AddCar(db);

        var result = await Log(db, TestDatabase.UserA, Command(carId, odometer: 12_400));

        Assert.That(result.Succeeded, Is.True);
        using var ctx = db.NewContext();
        var reading = ctx.Readings.Single();
        Assert.That((reading.CarId, reading.Date, reading.Miles), Is.EqualTo((carId, Day, 12_400)));
        Assert.That(ctx.Uses.Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task Odometer_lower_than_an_earlier_reading_is_rejected()
    {
        using var db = new TestDatabase();
        var carId = AddCar(db, readings: new OdometerRecord { Date = new DateOnly(2027, 5, 1), Miles = 13_000 });

        var result = await Log(db, TestDatabase.UserA, Command(carId, odometer: 12_400));

        Assert.That(result.Errors["Odometer"], Does.StartWith("That's lower than"));
        using var ctx = db.NewContext();
        Assert.That(ctx.Uses.Count(), Is.Zero);
        Assert.That(ctx.Readings.Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task Unknown_use_type_is_rejected()
    {
        using var db = new TestDatabase();
        var carId = AddCar(db);

        var result = await Log(db, TestDatabase.UserA, Command(carId, useTypeId: 99));

        Assert.That(result.Errors["UseTypeId"], Is.EqualTo("Choose what kind of outing it was."));
        using var ctx = db.NewContext();
        Assert.That(ctx.Uses.Count(), Is.Zero);
    }

    [Test]
    public async Task Blank_venue_is_stored_as_null()
    {
        using var db = new TestDatabase();
        var carId = AddCar(db);

        var result = await Log(db, TestDatabase.UserA, Command(carId, venue: "  ", notes: " "));

        Assert.That(result.Succeeded, Is.True);
        using var ctx = db.NewContext();
        var use = ctx.Uses.Single();
        Assert.That(use.Venue, Is.Null);
        Assert.That(use.Notes, Is.Null);
    }

    [Test]
    public async Task Just_after_midnight_in_summer_today_is_not_the_future()
    {
        using var db = new TestDatabase();
        var carId = AddCar(db);

        var result = await Log(db, TestDatabase.UserA,
            Command(carId, date: new DateOnly(2027, 6, 2)),
            new DateTimeOffset(2027, 6, 1, 23, 30, 0, TimeSpan.Zero));

        Assert.That(result.Succeeded, Is.True);
    }

    [Test]
    public async Task Future_date_is_rejected()
    {
        using var db = new TestDatabase();
        var carId = AddCar(db);

        var result = await Log(db, TestDatabase.UserA, Command(carId, date: new DateOnly(2027, 6, 2)));

        Assert.That(result.Errors["Date"], Is.EqualTo("That date is in the future."));
        using var ctx = db.NewContext();
        Assert.That(ctx.Uses.Count(), Is.Zero);
    }

    [Test]
    public async Task Too_long_venue_and_notes_are_rejected_together()
    {
        using var db = new TestDatabase();
        var carId = AddCar(db);

        var result = await Log(db, TestDatabase.UserA,
            Command(carId, venue: new string('v', 101), notes: new string('n', 1001)));

        Assert.That(result.Errors.Keys, Is.EquivalentTo(new[] { "Venue", "Notes" }));
        using var ctx = db.NewContext();
        Assert.That(ctx.Uses.Count(), Is.Zero);
    }

    [Test]
    public async Task Another_users_car_is_not_found()
    {
        using var db = new TestDatabase();
        var carId = AddCar(db, TestDatabase.UserB);

        var result = await Log(db, TestDatabase.UserA, Command(carId, odometer: 12_000));

        Assert.That(result.Found, Is.False);
        using var ctx = db.NewContext();
        Assert.That(ctx.Uses.Count(), Is.Zero);
        Assert.That(ctx.Readings.Count(), Is.Zero);
    }

    [Test]
    public async Task Undefined_intensity_is_refused_and_nothing_is_saved()
    {
        using var db = new TestDatabase();
        var carId = AddCar(db);

        var result = await Log(db, TestDatabase.UserA, Command(carId) with { Intensity = (Intensity)7 });

        Assert.That(result.Errors["Intensity"], Is.EqualTo("Choose how hard you drove."));
        using var ctx = db.NewContext();
        Assert.That(ctx.Uses.Count(), Is.Zero);
    }
}

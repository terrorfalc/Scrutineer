using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Usage;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.Usage;

public class RecordOdometerTests
{
    private static readonly DateOnly Today = new(2027, 6, 1);

    private static int AddCar(TestDatabase db, string owner = TestDatabase.UserA, params OdometerRecord[] readings)
    {
        using var ctx = db.NewContext();
        var car = new CarRecord { OwnerId = owner, Name = "Civic", Readings = readings.ToList() };
        ctx.Cars.Add(car);
        ctx.SaveChanges();
        return car.Id;
    }

    private static async Task<Features.Shared.CommandResult> Record(
        TestDatabase db, string userId, RecordOdometerCommand command)
    {
        using var ctx = db.NewContext();
        return await new RecordOdometer(ctx, TestClock.On(Today), new CheckOdometerReading(ctx)).Execute(userId, command);
    }

    [Test]
    public async Task Saves_a_reading()
    {
        using var db = new TestDatabase();
        var carId = AddCar(db);

        var result = await Record(db, TestDatabase.UserA, new(carId, new DateOnly(2027, 6, 1), 12_345));

        Assert.That(result.Found, Is.True);
        Assert.That(result.Succeeded, Is.True);
        using var ctx = db.NewContext();
        var reading = ctx.Readings.Single();
        Assert.That((reading.CarId, reading.Date, reading.Miles), Is.EqualTo((carId, new DateOnly(2027, 6, 1), 12_345)));
    }

    [Test]
    public async Task Lower_reading_is_rejected_under_Miles()
    {
        using var db = new TestDatabase();
        var carId = AddCar(db, readings: new OdometerRecord { Date = new DateOnly(2027, 5, 1), Miles = 12_000 });

        var result = await Record(db, TestDatabase.UserA, new(carId, new DateOnly(2027, 5, 20), 11_000));

        Assert.That(result.Errors["Miles"], Does.StartWith("That's lower than"));
        using var ctx = db.NewContext();
        Assert.That(ctx.Readings.Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task Future_date_is_rejected()
    {
        using var db = new TestDatabase();
        var carId = AddCar(db);

        var result = await Record(db, TestDatabase.UserA, new(carId, new DateOnly(2027, 6, 2), 12_000));

        Assert.That(result.Errors["Date"], Is.EqualTo("That date is in the future."));
        using var ctx = db.NewContext();
        Assert.That(ctx.Readings.Count(), Is.Zero);
    }

    [Test]
    public async Task Another_users_car_is_not_found()
    {
        using var db = new TestDatabase();
        var carId = AddCar(db, TestDatabase.UserB);

        var result = await Record(db, TestDatabase.UserA, new(carId, new DateOnly(2027, 6, 1), 12_000));

        Assert.That(result.Found, Is.False);
        using var ctx = db.NewContext();
        Assert.That(ctx.Readings.Count(), Is.Zero);
    }

    [Test]
    public async Task Car_header_is_null_for_another_users_car()
    {
        using var db = new TestDatabase();
        var carId = AddCar(db, TestDatabase.UserB);
        using var ctx = db.NewContext();
        var query = new GetCarHeader(ctx, TestClock.On(Today));

        Assert.That(await query.Execute(TestDatabase.UserA, carId), Is.Null);
        Assert.That(await query.Execute(TestDatabase.UserB, carId), Is.EqualTo(new CarHeader(carId, "Civic", Today)));
    }
}

using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Usage;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.Usage;

public class CheckOdometerReadingTests
{
    // Existing readings: 1 Mar 10,000 and 1 May 12,000.
    private static (TestDatabase Db, int CarId, int MayReadingId) Seed()
    {
        var db = new TestDatabase();
        using var ctx = db.NewContext();
        var car = new CarRecord { OwnerId = TestDatabase.UserA, Name = "Civic" };
        car.Readings.Add(new OdometerRecord { Date = new DateOnly(2027, 3, 1), Miles = 10_000 });
        var may = new OdometerRecord { Date = new DateOnly(2027, 5, 1), Miles = 12_000 };
        car.Readings.Add(may);
        ctx.Cars.Add(car);
        ctx.SaveChanges();
        return (db, car.Id, may.Id);
    }

    [TestCase("2027-04-01", 11000, null)]
    [TestCase("2027-06-01", 11999, "That's lower than the 12,000 miles recorded on 1 May 2027.")]
    [TestCase("2027-04-01", 12500, "That's higher than the 12,000 miles recorded on 1 May 2027.")]
    [TestCase("2027-05-01", 12000, null)]
    [TestCase("2027-04-01", -1, "Enter the mileage shown on the odometer.")]
    [TestCase("2027-04-01", 2000001, "Enter the mileage shown on the odometer.")]
    public async Task Checks_a_reading_against_its_neighbours(string date, int miles, string? expected)
    {
        var (db, carId, _) = Seed();
        using var _ = db;
        using var ctx = db.NewContext();

        var message = await new CheckOdometerReading(ctx).Execute(carId, DateOnly.Parse(date), miles);

        Assert.That(message, Is.EqualTo(expected));
    }

    [Test]
    public async Task Editing_a_reading_ignores_its_own_value()
    {
        var (db, carId, mayId) = Seed();
        using var _ = db;
        using var ctx = db.NewContext();

        var message = await new CheckOdometerReading(ctx).Execute(carId, new DateOnly(2027, 5, 1), 11_500, mayId);

        Assert.That(message, Is.Null);
    }

    [Test]
    public async Task A_reading_is_checked_against_mileages_logged_with_work()
    {
        var (db, carId, _) = Seed();
        using var _ = db;
        int entryId;
        using (var seed = db.NewContext())
        {
            var item = new ServiceItemRecord { CarId = carId, Name = "Oil" };
            var entry = new LogEntryRecord { Date = new DateOnly(2027, 5, 10), Outcome = Scrutineer.Domain.Items.LogOutcome.Done, Odometer = 12_900 };
            item.Entries.Add(entry);
            seed.Items.Add(item);
            seed.SaveChanges();
            entryId = entry.Id;
        }
        using var ctx = db.NewContext();
        var sut = new CheckOdometerReading(ctx);

        Assert.That(await sut.Execute(carId, new DateOnly(2027, 6, 1), 12_600), Is.EqualTo("That's lower than the 12,900 miles recorded on 10 May 2027."));
        Assert.That(await sut.Execute(carId, new DateOnly(2027, 5, 5), 13_000), Is.EqualTo("That's higher than the 12,900 miles recorded on 10 May 2027."));
        Assert.That(await sut.Execute(carId, new DateOnly(2027, 5, 10), 12_500, ignoreEntryId: entryId), Is.Null, "correcting the entry ignores its old mileage");
    }

    [Test]
    public async Task Another_cars_logged_mileage_does_not_count()
    {
        var (db, carId, _) = Seed();
        using var _ = db;
        using (var seed = db.NewContext())
        {
            var other = new CarRecord { OwnerId = TestDatabase.UserA, Name = "Caterham" };
            other.Items.Add(new ServiceItemRecord { Name = "Oil", Entries = [new LogEntryRecord { Date = new DateOnly(2027, 5, 10), Odometer = 90_000 }] });
            seed.Cars.Add(other);
            seed.SaveChanges();
        }
        using var ctx = db.NewContext();

        Assert.That(await new CheckOdometerReading(ctx).Execute(carId, new DateOnly(2027, 6, 1), 12_600), Is.Null);
    }
}

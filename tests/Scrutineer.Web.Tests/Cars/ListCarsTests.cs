using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Cars;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.Cars;

public class ListCarsTests
{
    private static CarRecord CarWithUse(string owner, string name, DateOnly? usedOn)
    {
        var car = new CarRecord { OwnerId = owner, Name = name };
        if (usedOn is { } date)
            car.Uses.Add(new UseRecord
            {
                UseTypeId = UseTypeIds.TrackDay, Date = date, Intensity = Intensity.Typical,
                RecordedAtUtc = date.ToDateTime(new TimeOnly(18, 0), DateTimeKind.Utc),
            });
        return car;
    }

    [Test]
    public async Task Lists_only_my_cars_most_recently_used_first()
    {
        using var db = new TestDatabase();
        using (var seed = db.NewContext())
        {
            seed.Cars.AddRange(
                CarWithUse(TestDatabase.UserA, "X", new DateOnly(2027, 5, 10)),
                CarWithUse(TestDatabase.UserA, "Y", new DateOnly(2027, 6, 10)),
                CarWithUse(TestDatabase.UserB, "Z", new DateOnly(2027, 7, 10)));
            seed.SaveChanges();
        }

        using var ctx = db.NewContext();
        var cars = await new ListCars(ctx).Execute(TestDatabase.UserA);

        Assert.That(cars.Select(c => c.Name), Is.EqualTo(new[] { "Y", "X" }));
    }
}

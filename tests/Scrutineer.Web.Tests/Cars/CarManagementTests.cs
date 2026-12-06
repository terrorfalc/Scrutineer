using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Cars;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.Cars;

public class CarManagementTests
{
    private static readonly DateOnly Today = new(2027, 6, 1);

    [Test]
    public async Task Renames_and_corrects_a_car()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        await using var ctx = db.NewContext();

        var result = await new UpdateCar(ctx, TestClock.On(Today)).Execute(TestDatabase.UserA, carId, new AddCarCommand(" Elise S1 ", "p 123 abc", "Lotus", "Elise", 1999));

        Assert.That(result.Succeeded, Is.True);
        await using var check = db.NewContext();
        var car = await check.Cars.SingleAsync(c => c.Id == carId);
        Assert.That((car.Name, car.Registration, car.Make, car.Model, car.Year), Is.EqualTo(("Elise S1", "P123ABC", "Lotus", "Elise", (int?)1999)));
    }

    [Test]
    public async Task Updating_checks_the_fields_and_ownership()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        await using var ctx = db.NewContext();
        var sut = new UpdateCar(ctx, TestClock.On(Today));

        Assert.That((await sut.Execute(TestDatabase.UserA, carId, new AddCarCommand("  ", null, null, null, null))).Errors["Name"], Is.EqualTo("Give the car a name."));
        Assert.That((await sut.Execute(TestDatabase.UserB, carId, new AddCarCommand("Mine now", null, null, null, null))).Found, Is.False);
        Assert.That((await db.NewContext().Cars.SingleAsync(c => c.Id == carId)).Name, Is.EqualTo("Elise"));
    }

    [Test]
    public async Task Removing_a_car_takes_its_history_with_it_and_leaves_other_cars()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var keepId = await db.AddTemplateCarAsync(TestDatabase.UserA, "Caterham");
        await using (var seed = db.NewContext())
        {
            var car = await seed.Cars.Include(c => c.Items).SingleAsync(c => c.Id == carId);
            car.Uses.Add(new UseRecord { UseTypeId = UseTypeIds.TrackDay, Date = Today, Intensity = Intensity.Typical });
            car.Readings.Add(new OdometerRecord { Date = Today, Miles = 1000 });
            car.Items[0].Entries.Add(new LogEntryRecord { Date = Today, Outcome = LogOutcome.Done });
            await seed.SaveChangesAsync();
        }
        await using var ctx = db.NewContext();

        Assert.That((await new RemoveCar(ctx).Execute(TestDatabase.UserB, carId)).Found, Is.False);
        var result = await new RemoveCar(ctx).Execute(TestDatabase.UserA, carId);

        Assert.That(result.Succeeded, Is.True);
        await using var check = db.NewContext();
        Assert.That(await check.Cars.Select(c => c.Id).ToListAsync(), Is.EqualTo(new[] { keepId }));
        Assert.That(await check.Uses.CountAsync() + await check.Readings.CountAsync() + await check.Entries.CountAsync(), Is.Zero);
        Assert.That(await check.Items.AllAsync(i => i.CarId == keepId), Is.True);
    }

    [Test]
    public void Home_opens_the_car_last_looked_at_while_it_is_still_yours()
    {
        var cars = new[] { new CarSummary(7, "Elise", null), new CarSummary(9, "Caterham", null) };
        Assert.That(ChooseHomeCar.Execute(cars, 9), Is.EqualTo(9));
        Assert.That(ChooseHomeCar.Execute(cars, 3), Is.EqualTo(7));
        Assert.That(ChooseHomeCar.Execute(cars, null), Is.EqualTo(7));
        Assert.That(ChooseHomeCar.Execute([], 9), Is.Null);
    }

    [Test]
    public async Task Details_count_only_this_cars_history()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var otherId = await db.AddTemplateCarAsync(TestDatabase.UserA, "Caterham");
        await using (var seed = db.NewContext())
        {
            foreach (var id in new[] { carId, otherId, otherId })
            {
                var car = await seed.Cars.Include(c => c.Items).SingleAsync(c => c.Id == id);
                car.Uses.Add(new UseRecord { UseTypeId = UseTypeIds.TrackDay, Date = Today, Intensity = Intensity.Typical });
                car.Items[0].Entries.Add(new LogEntryRecord { Date = Today, Outcome = LogOutcome.Done });
                car.Items[1].Entries.Add(new LogEntryRecord { Date = Today, Outcome = LogOutcome.Replaced });
                await seed.SaveChangesAsync();
            }
        }
        await using var ctx = db.NewContext();

        var details = await new GetCarDetails(ctx).Execute(TestDatabase.UserA, carId);

        Assert.That((details!.Uses, details.Entries, details.Readings), Is.EqualTo((1, 2, 0)));
        Assert.That(await new GetCarDetails(ctx).Execute(TestDatabase.UserB, carId), Is.Null);
    }
}

using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.History;
using Scrutineer.Web.Features.Usage;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.History;

public class ReadingEditTests
{
    private static readonly DateOnly June1 = new(2027, 6, 1);

    private static async Task<(int March, int May)> Seed(TestDatabase db, int carId)
    {
        await using var ctx = db.NewContext();
        var car = await ctx.Cars.SingleAsync(c => c.Id == carId);
        var march = new OdometerRecord { Date = new DateOnly(2027, 3, 1), Miles = 10000 };
        var may = new OdometerRecord { Date = new DateOnly(2027, 5, 1), Miles = 12000 };
        car.Readings.Add(march);
        car.Readings.Add(may);
        await ctx.SaveChangesAsync();
        return (march.Id, may.Id);
    }

    private static UpdateOdometerReading Update(Scrutineer.Web.Data.ScrutineerDbContext ctx)
        => new(ctx, TestClock.On(June1), new CheckOdometerReading(ctx));

    [Test]
    public async Task Editing_checks_against_neighbours_not_itself()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var (_, may) = await Seed(db, carId);

        await using var ctx = db.NewContext();
        var ok = await Update(ctx).Execute(TestDatabase.UserA, new UpdateReadingCommand(may, new DateOnly(2027, 5, 1), 11000));
        Assert.That(ok.Succeeded, Is.True);
        Assert.That(ok.Value, Is.EqualTo(carId));

        var bad = await Update(ctx).Execute(TestDatabase.UserA, new UpdateReadingCommand(may, new DateOnly(2027, 5, 1), 9000));
        Assert.That(bad.Succeeded, Is.False);
        Assert.That(bad.Errors["Miles"], Does.Contain("10,000"));

        await using var check = db.NewContext();
        Assert.That((await check.Readings.SingleAsync(r => r.Id == may)).Miles, Is.EqualTo(11000));
    }

    [Test]
    public async Task Future_date_is_refused()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var (_, may) = await Seed(db, carId);

        await using var ctx = db.NewContext();
        var result = await Update(ctx).Execute(TestDatabase.UserA, new UpdateReadingCommand(may, June1.AddDays(1), 12500));

        Assert.That(result.Errors["Date"], Is.EqualTo("That date is in the future."));
    }

    [Test]
    public async Task Delete_removes_the_reading()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var (_, may) = await Seed(db, carId);

        await using (var ctx = db.NewContext())
        {
            var result = await new DeleteOdometerReading(ctx).Execute(TestDatabase.UserA, may);
            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.Value, Is.EqualTo(carId));
        }

        await using var check = db.NewContext();
        Assert.That(await check.Readings.CountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task Get_returns_the_reading()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var (_, may) = await Seed(db, carId);

        await using var ctx = db.NewContext();
        var view = await new GetReadingForEdit(ctx).Execute(TestDatabase.UserA, may);

        Assert.That(view, Is.EqualTo(new ReadingEditView(may, carId, new DateOnly(2027, 5, 1), 12000)));
    }

    [Test]
    public async Task Another_users_reading_is_not_found()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var (_, may) = await Seed(db, carId);

        await using var ctx = db.NewContext();
        Assert.That(await new GetReadingForEdit(ctx).Execute(TestDatabase.UserB, may), Is.Null);
        var update = await Update(ctx).Execute(TestDatabase.UserB, new UpdateReadingCommand(may, new DateOnly(2027, 5, 1), 11000));
        Assert.That(update.Found, Is.False);
        Assert.That((await new DeleteOdometerReading(ctx).Execute(TestDatabase.UserB, may)).Found, Is.False);

        await using var check = db.NewContext();
        Assert.That(await check.Readings.CountAsync(), Is.EqualTo(2));
        Assert.That((await check.Readings.SingleAsync(r => r.Id == may)).Miles, Is.EqualTo(12000));
    }

    [Test]
    public async Task Missing_reading_is_not_found()
    {
        using var db = new TestDatabase();
        await db.AddTemplateCarAsync(TestDatabase.UserA);

        await using var ctx = db.NewContext();
        Assert.That(await new GetReadingForEdit(ctx).Execute(TestDatabase.UserA, 999), Is.Null);
        Assert.That((await Update(ctx).Execute(TestDatabase.UserA, new UpdateReadingCommand(999, June1, 1))).Found, Is.False);
        Assert.That((await new DeleteOdometerReading(ctx).Execute(TestDatabase.UserA, 999)).Found, Is.False);
    }
}

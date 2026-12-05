using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.History;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.History;

public class GetCarHistoryTests
{
    private static async Task<CarHistoryView?> Get(TestDatabase db, string userId, int carId)
    {
        await using var ctx = db.NewContext();
        return await new GetCarHistory(ctx).Execute(userId, carId);
    }

    [Test]
    public async Task Mixes_uses_readings_and_entries_newest_first()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        await using (var ctx = db.NewContext())
        {
            var car = await ctx.Cars.Include(c => c.Items).SingleAsync(c => c.Id == carId);
            car.Uses.Add(new UseRecord
            {
                UseTypeId = UseTypeIds.TrackDay, Date = new DateOnly(2027, 6, 1), Venue = "Snetterton",
                Intensity = Intensity.Typical, RecordedAtUtc = new DateTime(2027, 6, 1, 18, 0, 0, DateTimeKind.Utc),
            });
            car.Readings.Add(new OdometerRecord { Date = new DateOnly(2027, 6, 1), Miles = 12400 });
            car.Items.Single(i => i.Name == "Brake fluid").Entries.Add(new LogEntryRecord
            {
                Date = new DateOnly(2027, 6, 2), Outcome = LogOutcome.Done,
                RecordedAtUtc = new DateTime(2027, 6, 2, 9, 0, 0, DateTimeKind.Utc),
            });
            await ctx.SaveChangesAsync();
        }

        var view = await Get(db, TestDatabase.UserA, carId);

        Assert.That(view!.CarName, Is.EqualTo("Elise"));
        Assert.That(view.Rows.Select(r => (r.Kind, r.Summary)), Is.EqualTo(new[]
        {
            (HistoryKind.Maintenance, "Brake fluid: done"),
            (HistoryKind.Use, "Track day at Snetterton, typical"),
            (HistoryKind.Odometer, "Odometer 12,400"),
        }));
    }

    [Test]
    public async Task Another_users_car_is_null()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);

        Assert.That(await Get(db, TestDatabase.UserB, carId), Is.Null);
    }
}

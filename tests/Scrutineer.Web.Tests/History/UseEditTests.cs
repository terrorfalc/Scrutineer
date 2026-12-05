using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Checklist;
using Scrutineer.Web.Features.History;
using Scrutineer.Web.Features.Items;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.History;

public class UseEditTests
{
    private static readonly DateOnly June1 = new(2027, 6, 1);

    private static async Task<int> Seed(TestDatabase db, int carId)
    {
        await using var ctx = db.NewContext();
        var car = await ctx.Cars.Include(c => c.Items).SingleAsync(c => c.Id == carId);
        car.Items.Single(i => i.Name == "Brake fluid").Entries.Add(new LogEntryRecord
        {
            Date = new DateOnly(2027, 3, 1), Outcome = LogOutcome.Done,
            RecordedAtUtc = new DateTime(2027, 3, 1, 9, 0, 0, DateTimeKind.Utc),
        });
        var use = new UseRecord
        {
            UseTypeId = UseTypeIds.TrackDay, Date = new DateOnly(2027, 4, 10), Intensity = Intensity.Typical,
            RecordedAtUtc = new DateTime(2027, 4, 10, 18, 0, 0, DateTimeKind.Utc),
        };
        car.Uses.Add(use);
        await ctx.SaveChangesAsync();
        return use.Id;
    }

    private static async Task<int?> BrakeFluidPercent(TestDatabase db, string userId, int carId)
    {
        await using var ctx = db.NewContext();
        var itemId = await ctx.Items.Where(i => i.CarId == carId && i.Name == "Brake fluid").Select(i => i.Id).SingleAsync();
        var view = await new GetItemDetail(ctx, TestServices.EvaluateCar(TestClock.On(June1)), new DescribeLimit()).Execute(userId, itemId);
        return view!.Limits.Single(l => l.Kind == "Wear").PercentUsed;
    }

    [Test]
    public async Task Changing_intensity_changes_wear()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var useId = await Seed(db, carId);
        Assert.That(await BrakeFluidPercent(db, TestDatabase.UserA, carId), Is.EqualTo(33));

        await using (var ctx = db.NewContext())
        {
            var result = await new UpdateUse(ctx, TestClock.On(June1)).Execute(
                TestDatabase.UserA,
                new UpdateUseCommand(useId, UseTypeIds.TrackDay, new DateOnly(2027, 4, 10), null, Intensity.Heavy, null));
            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.Value, Is.EqualTo(carId));
        }

        Assert.That(await BrakeFluidPercent(db, TestDatabase.UserA, carId), Is.EqualTo(50));
        await using var check = db.NewContext();
        Assert.That((await check.Uses.SingleAsync()).RecordedAtUtc, Is.EqualTo(new DateTime(2027, 4, 10, 18, 0, 0, DateTimeKind.Utc)));
    }

    [Test]
    public async Task Delete_removes_the_use()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var useId = await Seed(db, carId);

        await using (var ctx = db.NewContext())
        {
            var result = await new DeleteUse(ctx).Execute(TestDatabase.UserA, useId);
            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.Value, Is.EqualTo(carId));
        }

        await using var check = db.NewContext();
        Assert.That(await check.Uses.CountAsync(), Is.EqualTo(0));
    }

    [Test]
    public async Task Another_users_use_is_not_found_for_get_update_and_delete()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var useId = await Seed(db, carId);

        await using var ctx = db.NewContext();
        Assert.That(await new GetUseForEdit(ctx).Execute(TestDatabase.UserB, useId), Is.Null);

        var update = await new UpdateUse(ctx, TestClock.On(June1)).Execute(
            TestDatabase.UserB,
            new UpdateUseCommand(useId, UseTypeIds.TrackDay, new DateOnly(2027, 4, 10), null, Intensity.Heavy, null));
        Assert.That(update.Found, Is.False);

        var delete = await new DeleteUse(ctx).Execute(TestDatabase.UserB, useId);
        Assert.That(delete.Found, Is.False);

        await using var check = db.NewContext();
        var use = await check.Uses.SingleAsync();
        Assert.That(use.Intensity, Is.EqualTo(Intensity.Typical));
    }

    [Test]
    public async Task Get_returns_the_use_with_choices()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var useId = await Seed(db, carId);

        await using var ctx = db.NewContext();
        var view = await new GetUseForEdit(ctx).Execute(TestDatabase.UserA, useId);

        Assert.That(view!.CarId, Is.EqualTo(carId));
        Assert.That(view.UseTypeId, Is.EqualTo(UseTypeIds.TrackDay));
        Assert.That(view.Intensity, Is.EqualTo(Intensity.Typical));
        Assert.That(view.UseTypes.Select(t => t.Id), Does.Contain(UseTypeIds.TrackDay));
    }

    [Test]
    public async Task Missing_use_is_not_found()
    {
        using var db = new TestDatabase();
        await db.AddTemplateCarAsync(TestDatabase.UserA);

        await using var ctx = db.NewContext();
        Assert.That(await new GetUseForEdit(ctx).Execute(TestDatabase.UserA, 999), Is.Null);
        var update = await new UpdateUse(ctx, TestClock.On(June1)).Execute(
            TestDatabase.UserA,
            new UpdateUseCommand(999, UseTypeIds.TrackDay, new DateOnly(2027, 4, 10), null, Intensity.Heavy, null));
        Assert.That(update.Found, Is.False);
        Assert.That((await new DeleteUse(ctx).Execute(TestDatabase.UserA, 999)).Found, Is.False);
    }

    [Test]
    public async Task Future_date_is_refused()
    {
        using var db = new TestDatabase();
        var carId = await db.AddTemplateCarAsync(TestDatabase.UserA);
        var useId = await Seed(db, carId);

        await using var ctx = db.NewContext();
        var result = await new UpdateUse(ctx, TestClock.On(June1)).Execute(
            TestDatabase.UserA,
            new UpdateUseCommand(useId, UseTypeIds.TrackDay, June1.AddDays(1), null, Intensity.Typical, null));

        Assert.That(result.Errors["Date"], Is.EqualTo("That date is in the future."));
    }
}

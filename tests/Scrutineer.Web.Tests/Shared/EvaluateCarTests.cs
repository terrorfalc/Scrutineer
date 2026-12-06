using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Due;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Shared;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.Shared;

public class EvaluateCarTests
{
    private static readonly DateOnly Today = new(2027, 5, 1);

    private static UseRecord UseOn(int useTypeId, DateOnly date)
        => new() { UseTypeId = useTypeId, Date = date, Intensity = Intensity.Typical, RecordedAtUtc = date.ToDateTime(new TimeOnly(18, 0), DateTimeKind.Utc) };

    private static (CarEvaluation Evaluation, int CarId) EvaluateSaved(CarRecord car, DueOptions? options = null)
    {
        using var db = new TestDatabase();
        db.AddSprintUseType();
        car.OwnerId = TestDatabase.UserA;
        using (var ctx = db.NewContext())
        {
            ctx.Cars.Add(car);
            ctx.SaveChanges();
        }

        using var read = db.NewContext();
        var loaded = read.Cars.OwnedBy(TestDatabase.UserA).WithMaintenanceData().Single();
        var useTypes = read.UseTypes.VisibleTo(TestDatabase.UserA).ToList();
        return (TestServices.EvaluateCar(TestClock.On(Today), options).Execute(loaded, useTypes), loaded.Id);
    }

    [Test]
    public void Typical_use_type_comes_from_the_cars_own_uses()
    {
        var car = new CarRecord
        {
            Name = "Car",
            Uses =
            [
                UseOn(TestUseTypes.Sprint, new DateOnly(2027, 2, 1)),
                UseOn(TestUseTypes.Sprint, new DateOnly(2027, 3, 1)),
                UseOn(TestUseTypes.Sprint, new DateOnly(2027, 4, 1)),
                UseOn(UseTypeIds.TrackDay, new DateOnly(2027, 4, 10)),
            ],
        };

        var (evaluation, _) = EvaluateSaved(car);

        Assert.That(evaluation.Context.TypicalUseTypeId, Is.EqualTo(TestUseTypes.Sprint));
    }

    [Test]
    public void Brake_fluid_is_due_after_three_track_days()
    {
        var item = new ServiceItemRecord
        {
            Name = "Brake fluid",
            Kind = ItemKind.Service,
            Limits = [new WearLimitRecord { Lives = [new WearLifeRecord { UseTypeId = UseTypeIds.TrackDay, Life = 3m }] }],
            Entries =
            [
                new LogEntryRecord { Date = new DateOnly(2027, 3, 1), Outcome = LogOutcome.Done, RecordedAtUtc = new DateTime(2027, 3, 1, 18, 0, 0, DateTimeKind.Utc) },
            ],
        };
        var car = new CarRecord
        {
            Name = "Car",
            Items = [item],
            Uses =
            [
                UseOn(UseTypeIds.TrackDay, new DateOnly(2027, 4, 5)),
                UseOn(UseTypeIds.TrackDay, new DateOnly(2027, 4, 12)),
                UseOn(UseTypeIds.TrackDay, new DateOnly(2027, 4, 19)),
            ],
        };

        var (evaluation, _) = EvaluateSaved(car);

        Assert.That(evaluation.Items.Single().Result.Status, Is.EqualTo(DueStatus.Due));
    }

    [Test]
    public void Context_uses_configured_intensity_and_due_soon_days()
    {
        var (evaluation, _) = EvaluateSaved(new CarRecord { Name = "Car" }, new DueOptions { DueSoonDays = 21 });

        Assert.That(evaluation.Context.DueSoonDays, Is.EqualTo(21));
        Assert.That(evaluation.Context.Intensity.Light, Is.EqualTo(0.5m));
    }
}

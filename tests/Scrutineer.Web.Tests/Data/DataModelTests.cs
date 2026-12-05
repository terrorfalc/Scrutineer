using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Limits;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.Data;

public class DataModelTests
{
    [Test]
    public void Use_types_are_seeded_with_track_day_equivalents()
    {
        using var db = new TestDatabase();
        using var ctx = db.NewContext();
        var types = ctx.UseTypes.OrderBy(t => t.Id).ToList();
        Assert.That(types.Select(t => (t.Id, t.Name, t.TrackDayEquivalent)), Is.EqualTo(new[]
            { (1, "Track day", 1.0m), (2, "Sprint", 0.3m), (3, "Hillclimb", 0.3m), (4, "Test day", 1.0m) }));
    }

    [Test]
    public void A_car_with_every_kind_of_limit_round_trips()
    {
        using var db = new TestDatabase();
        using (var ctx = db.NewContext())
        {
            ctx.Cars.Add(new CarRecord
            {
                OwnerId = TestDatabase.UserA,
                Name = "Civic",
                Items =
                [
                    new ServiceItemRecord
                    {
                        Name = "Brake pads",
                        Kind = ItemKind.InspectAndReplace,
                        Limits =
                        [
                            new WearLimitRecord
                            {
                                RoadMilesLife = 6000,
                                GuideOnly = true,
                                Lives = [new WearLifeRecord { UseTypeId = 1, Life = 3m }],
                            },
                            new OutingsLimitRecord { Count = 1, UseTypeIds = [2] },
                            new TimeLimitRecord { Unit = TimeUnit.Months, Amount = 12 },
                        ],
                        Entries =
                        [
                            new LogEntryRecord
                            {
                                Date = new DateOnly(2026, 5, 1),
                                Outcome = LogOutcome.Replaced,
                                RecordedAtUtc = new DateTime(2026, 5, 1, 10, 0, 0, DateTimeKind.Utc),
                            },
                        ],
                    },
                ],
            });
            ctx.SaveChanges();
        }

        using var read = db.NewContext();
        var item = read.Cars
            .Include(c => c.Items).ThenInclude(i => i.Limits)
            .Include(c => c.Items).ThenInclude(i => i.Entries)
            .Single().Items.Single();

        var wear = item.Limits.OfType<WearLimitRecord>().Single();
        read.Entry(wear).Collection(w => w.Lives).Load();
        Assert.That(wear.RoadMilesLife, Is.EqualTo(6000));
        Assert.That(wear.GuideOnly, Is.True);
        Assert.That(wear.Lives.Select(l => (l.UseTypeId, l.Life)), Is.EqualTo(new[] { (1, 3m) }));

        var outings = item.Limits.OfType<OutingsLimitRecord>().Single();
        Assert.That(outings.Count, Is.EqualTo(1));
        Assert.That(outings.UseTypeIds, Is.EqualTo(new[] { 2 }));

        var time = item.Limits.OfType<TimeLimitRecord>().Single();
        Assert.That(time.Unit, Is.EqualTo(TimeUnit.Months));
        Assert.That(time.Amount, Is.EqualTo(12));

        Assert.That(item.Entries.Single().Outcome, Is.EqualTo(LogOutcome.Replaced));
    }

    [Test]
    public void An_outings_limit_of_zero_is_rejected_by_the_database()
    {
        using var db = new TestDatabase();
        using var ctx = db.NewContext();
        ctx.Cars.Add(new CarRecord
        {
            OwnerId = TestDatabase.UserA,
            Name = "Civic",
            Items = [new ServiceItemRecord { Name = "Tyres", Limits = [new OutingsLimitRecord { Count = 0 }] }],
        });
        Assert.That(() => ctx.SaveChanges(), Throws.InstanceOf<DbUpdateException>());
    }
}

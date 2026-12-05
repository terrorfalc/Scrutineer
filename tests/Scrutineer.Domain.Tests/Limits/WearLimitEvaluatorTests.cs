using Scrutineer.Domain.Baselines;
using Scrutineer.Domain.Due;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Limits;
using Scrutineer.Domain.Usage;
using Scrutineer.Domain.Wear;

namespace Scrutineer.Domain.Tests.Limits;

public class WearLimitEvaluatorTests
{
    private readonly WearLimitEvaluator _sut = new(new WearShareCalculator(new UseTypeLifeResolver()), new RoadMilesCalculator());
    private static readonly DueContext Ctx = TestData.Context(TestData.D(2027, 6, 1));
    private static readonly LogEntry Baseline = new(TestData.D(2027, 1, 1), LogOutcome.Done, 10_000);
    private static readonly WearLimit ThreeTrackDays = new(new Dictionary<int, decimal> { [UseTypeIds.TrackDay] = 3 });
    private static CarUsage Days(int n, int type = UseTypeIds.TrackDay, params OdometerReading[] readings)
        => new(Enumerable.Range(1, n).Select(i => new Use(TestData.D(2027, 2, i), type, Intensity.Typical)).ToList(), readings);

    [TestCase(2, DueStatus.Ok)]
    [TestCase(3, DueStatus.Due)]
    [TestCase(4, DueStatus.Overdue)]
    public void Three_track_day_life_hits_its_limit_exactly(int trackDays, DueStatus expected)
        => Assert.That(_sut.Evaluate(ThreeTrackDays, Baseline, Days(trackDays), Ctx).Status, Is.EqualTo(expected));

    [Test]
    public void Reports_used_share_and_typical_outings_left()
    {
        var result = _sut.Evaluate(ThreeTrackDays, Baseline, Days(1), Ctx);
        Assert.That(Math.Round(result.WearUsed!.Value, 6), Is.EqualTo(0.333333m));
        Assert.That(Math.Round(result.TypicalOutingsLeft!.Value, 6), Is.EqualTo(2m));
    }

    [Test]
    public void Same_day_use_counts_and_earlier_use_does_not()
    {
        var usage = new CarUsage(new[]
        {
            new Use(TestData.D(2026, 12, 31), UseTypeIds.TrackDay, Intensity.Typical),
            new Use(TestData.D(2027, 1, 1), UseTypeIds.TrackDay, Intensity.Typical),
            new Use(TestData.D(2027, 2, 1), UseTypeIds.TrackDay, Intensity.Typical),
        }, Array.Empty<OdometerReading>());
        Assert.That(Math.Round(_sut.Evaluate(ThreeTrackDays, Baseline, usage, Ctx).WearUsed!.Value, 6), Is.EqualTo(0.666667m));
    }

    [TestCase(16_000, DueStatus.Due)]
    [TestCase(16_500, DueStatus.Overdue)]
    public void Road_miles_count_towards_wear(int current, DueStatus expected)
    {
        var limit = new WearLimit(new Dictionary<int, decimal> { [UseTypeIds.TrackDay] = 3 }, 6_000);
        Assert.That(_sut.Evaluate(limit, Baseline, Days(0, UseTypeIds.TrackDay, new OdometerReading(TestData.D(2027, 5, 1), current)), Ctx).Status, Is.EqualTo(expected));
    }

    [TestCase(9, DueStatus.Ok)]
    [TestCase(10, DueStatus.Due)]
    public void When_the_typical_type_does_not_wear_the_item_it_is_due_at_zero_remaining(int sprints, DueStatus expected)
    {
        var limit = new WearLimit(new Dictionary<int, decimal> { [UseTypeIds.Sprint] = 10 });
        Assert.That(_sut.Evaluate(limit, Baseline, Days(sprints, UseTypeIds.Sprint), Ctx).Status, Is.EqualTo(expected));
    }
}

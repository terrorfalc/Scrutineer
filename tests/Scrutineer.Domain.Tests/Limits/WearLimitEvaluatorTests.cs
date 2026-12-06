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
        Assert.That(Math.Floor(result.TypicalOutingsLeft!.Value), Is.EqualTo(2m));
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
        var limit = new WearLimit(new Dictionary<int, decimal> { [TestUseTypes.Sprint] = 10 });
        Assert.That(_sut.Evaluate(limit, Baseline, Days(sprints, TestUseTypes.Sprint), Ctx).Status, Is.EqualTo(expected));
    }

    private static CarUsage LightTrackDays(int n)
        => new(Enumerable.Range(1, n).Select(i => new Use(TestData.D(2027, 2, i), UseTypeIds.TrackDay, Intensity.Light)).ToList(), Array.Empty<OdometerReading>());

    [Test]
    public void Fresh_seven_track_day_item_has_exactly_seven_typical_outings_left()
    {
        var limit = new WearLimit(new Dictionary<int, decimal> { [UseTypeIds.TrackDay] = 7 });
        var result = _sut.Evaluate(limit, Baseline, Days(0), Ctx);
        Assert.That(Math.Floor(result.TypicalOutingsLeft!.Value), Is.EqualTo(7m));
    }

    [TestCase(4, 1, DueStatus.Ok)]
    [TestCase(6, 0, DueStatus.Due)]
    public void Light_use_typical_outings_left_floors_cleanly(int lightDays, int expectedLeft, DueStatus expectedStatus)
    {
        var result = _sut.Evaluate(ThreeTrackDays, Baseline, LightTrackDays(lightDays), Ctx);
        Assert.That(Math.Floor(result.TypicalOutingsLeft!.Value), Is.EqualTo((decimal)expectedLeft));
        Assert.That(result.Status, Is.EqualTo(expectedStatus));
    }

    [TestCase(TestUseTypes.Sprint, DueStatus.Ok)]
    [TestCase(UseTypeIds.TrackDay, DueStatus.Due)]
    public void Typical_use_type_sets_the_due_threshold(int typical, DueStatus expected)
    {
        var limit = new WearLimit(new Dictionary<int, decimal> { [UseTypeIds.TrackDay] = 3, [TestUseTypes.Sprint] = 10 });
        var usage = new CarUsage(new[]
        {
            new Use(TestData.D(2027, 2, 1), UseTypeIds.TrackDay, Intensity.Typical),
            new Use(TestData.D(2027, 2, 2), UseTypeIds.TrackDay, Intensity.Typical),
            new Use(TestData.D(2027, 2, 3), TestUseTypes.Sprint, Intensity.Typical),
        }, Array.Empty<OdometerReading>());
        var result = _sut.Evaluate(limit, Baseline, usage, TestData.Context(TestData.D(2027, 6, 1), typical));
        Assert.That(result.Status, Is.EqualTo(expected));
    }

    [Test]
    public void Six_track_day_item_after_one_use_has_five_typical_outings_left()
    {
        var limit = new WearLimit(new Dictionary<int, decimal> { [UseTypeIds.TrackDay] = 6 });
        var result = _sut.Evaluate(limit, Baseline, Days(1), Ctx);
        Assert.That(Math.Floor(result.TypicalOutingsLeft!.Value), Is.EqualTo(5m));
    }

    [Test]
    public void Same_day_change_logged_after_the_outing_starts_fresh()
    {
        var baseline = new LogEntry(TestData.D(2027, 4, 1), LogOutcome.Done, Sequence: 2);
        var usage = new CarUsage(new[] { new Use(TestData.D(2027, 4, 1), UseTypeIds.TrackDay, Intensity.Typical, 1) }, Array.Empty<OdometerReading>());
        Assert.That(_sut.Evaluate(ThreeTrackDays, baseline, usage, Ctx).WearUsed, Is.EqualTo(0m));
    }

    [Test]
    public void Life_used_is_the_wear_used()
    {
        var result = _sut.Evaluate(ThreeTrackDays, Baseline, Days(1), Ctx);
        Assert.That(result.LifeUsed, Is.EqualTo(result.WearUsed));
    }
}

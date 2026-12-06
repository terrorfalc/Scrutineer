using Scrutineer.Domain.Due;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Limits;
using Scrutineer.Domain.Usage;

namespace Scrutineer.Domain.Tests.Limits;

public class OutingsLimitEvaluatorTests
{
    private readonly OutingsLimitEvaluator _sut = new();
    private static readonly DueContext Ctx = TestData.Context(TestData.D(2027, 6, 1));
    private static readonly LogEntry Baseline = new(TestData.D(2027, 3, 1), LogOutcome.Checked);
    private static CarUsage Uses(params (int m, int d, int type)[] uses)
        => new(uses.Select(u => new Use(TestData.D(2027, u.m, u.d), u.type, Intensity.Typical)).ToList(), Array.Empty<OdometerReading>());

    [TestCase(0, DueStatus.Ok, 1)]
    [TestCase(1, DueStatus.Due, 0)]
    [TestCase(2, DueStatus.Overdue, 0)]
    public void Every_outing_check(int outings, DueStatus expected, int left)
    {
        var usage = Uses(Enumerable.Range(1, outings).Select(i => (4, i, UseTypeIds.TrackDay)).ToArray());
        var result = _sut.Evaluate(new OutingsLimit(1), Baseline, usage, Ctx);
        Assert.That(result.Status, Is.EqualTo(expected));
        Assert.That(result.OutingsLeft, Is.EqualTo(left));
    }

    [Test]
    public void Type_filter_ignores_other_types()
        => Assert.That(_sut.Evaluate(new OutingsLimit(1, new HashSet<int> { TestUseTypes.Sprint }), Baseline,
            Uses((4, 1, UseTypeIds.TrackDay), (4, 2, UseTypeIds.TrackDay)), Ctx).Status, Is.EqualTo(DueStatus.Ok));

    [Test]
    public void Type_filter_counts_matching_types()
        => Assert.That(_sut.Evaluate(new OutingsLimit(1, new HashSet<int> { TestUseTypes.Sprint }), Baseline,
            Uses((4, 1, TestUseTypes.Sprint)), Ctx).Status, Is.EqualTo(DueStatus.Due));

    [Test]
    public void Same_day_outing_counts_earlier_does_not()
        => Assert.That(_sut.Evaluate(new OutingsLimit(1), Baseline,
            Uses((2, 28, UseTypeIds.TrackDay), (3, 1, UseTypeIds.TrackDay)), Ctx).Status, Is.EqualTo(DueStatus.Due));

    [Test]
    public void Same_day_check_logged_after_the_outing_clears_it()
    {
        var baseline = new LogEntry(TestData.D(2027, 4, 1), LogOutcome.Checked, Sequence: 2);
        var usage = new CarUsage(new[] { new Use(TestData.D(2027, 4, 1), UseTypeIds.TrackDay, Intensity.Typical, 1) }, Array.Empty<OdometerReading>());
        var result = _sut.Evaluate(new OutingsLimit(1), baseline, usage, Ctx);
        Assert.That(result.Status, Is.EqualTo(DueStatus.Ok));
        Assert.That(result.OutingsLeft, Is.EqualTo(1));
    }

    [Test]
    public void Life_used_is_outings_counted_over_the_limit()
    {
        var result = _sut.Evaluate(new OutingsLimit(4), Baseline, Uses((4, 1, UseTypeIds.TrackDay)), Ctx);
        Assert.That(result.LifeUsed, Is.EqualTo(0.25m));
    }
}

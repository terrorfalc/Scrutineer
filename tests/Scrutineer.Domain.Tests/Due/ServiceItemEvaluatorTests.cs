using Scrutineer.Domain.Baselines;
using Scrutineer.Domain.Due;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Limits;
using Scrutineer.Domain.Usage;

namespace Scrutineer.Domain.Tests.Due;

public class ServiceItemEvaluatorTests
{
    private readonly ServiceItemEvaluator _sut = TestData.Evaluator();
    private static readonly DueContext Ctx = TestData.Context(TestData.D(2027, 6, 1));
    private static readonly WearLimit FourTrackDaysGuide = new(new Dictionary<int, decimal> { [UseTypeIds.TrackDay] = 4 }, GuideOnly: true);
    private static CarUsage TrackDays(params (int m, int d)[] dates)
        => new(dates.Select(x => new Use(TestData.D(2027, x.m, x.d), UseTypeIds.TrackDay, Intensity.Typical)).ToList(), Array.Empty<OdometerReading>());

    [Test]
    public void Worst_limit_wins()
    {
        var item = new ServiceItem(ItemKind.Service,
            new Limit[] { new WearLimit(new Dictionary<int, decimal> { [UseTypeIds.TrackDay] = 3 }), new TimeLimit(TimeUnit.Months, 12) },
            new[] { new LogEntry(TestData.D(2027, 1, 1), LogOutcome.Done) });
        var result = _sut.Evaluate(item, TrackDays((2, 1), (3, 1), (4, 1)), Ctx);
        Assert.That(result.Status, Is.EqualTo(DueStatus.Due));
        Assert.That(result.Limits[1].Status, Is.EqualTo(DueStatus.Ok));
    }

    [Test]
    public void No_entries_means_needs_a_starting_point()
    {
        var item = new ServiceItem(ItemKind.Service, new Limit[] { new TimeLimit(TimeUnit.Months, 12) }, Array.Empty<LogEntry>());
        var result = _sut.Evaluate(item, TrackDays(), Ctx);
        Assert.That(result.Status, Is.EqualTo(DueStatus.NeedsStartingPoint));
        Assert.That(result.Limits[0].Status, Is.EqualTo(DueStatus.NeedsStartingPoint));
    }

    [Test]
    public void Overdue_guide_only_wear_does_not_make_checked_pads_due()
    {
        var pads = new ServiceItem(ItemKind.InspectAndReplace, new Limit[] { new OutingsLimit(1), FourTrackDaysGuide },
            new[] { new LogEntry(TestData.D(2027, 1, 1), LogOutcome.Replaced), new LogEntry(TestData.D(2027, 3, 1), LogOutcome.Checked) });
        var result = _sut.Evaluate(pads, TrackDays((2, 1), (2, 10), (2, 15), (2, 20), (2, 25)), Ctx);
        Assert.That(result.Status, Is.EqualTo(DueStatus.Ok));
        Assert.That(result.Limits[1].Status, Is.EqualTo(DueStatus.Overdue));
    }

    [Test]
    public void Item_with_only_guide_only_limits_is_ok()
        => Assert.That(_sut.Evaluate(new ServiceItem(ItemKind.InspectAndReplace, new Limit[] { FourTrackDaysGuide }, Array.Empty<LogEntry>()), TrackDays(), Ctx).Status, Is.EqualTo(DueStatus.Ok));

    [Test]
    public void Overdue_outranks_needs_a_starting_point()
    {
        var tyres = new ServiceItem(ItemKind.InspectAndReplace, new Limit[] { new OutingsLimit(1), new TimeLimit(TimeUnit.Years, 5) },
            new[] { new LogEntry(TestData.D(2027, 3, 1), LogOutcome.Checked) });
        var result = _sut.Evaluate(tyres, TrackDays((4, 1), (5, 1)), Ctx);
        Assert.That(result.Status, Is.EqualTo(DueStatus.Overdue));
        Assert.That(result.Limits[1].Status, Is.EqualTo(DueStatus.NeedsStartingPoint));
    }

    [Test]
    public void Throws_when_no_evaluator_handles_a_limit()
    {
        var sut = new ServiceItemEvaluator(Array.Empty<ILimitEvaluator>(), new BaselineSelector());
        var item = new ServiceItem(ItemKind.Service, new Limit[] { new TimeLimit(TimeUnit.Months, 1) }, new[] { new LogEntry(TestData.D(2027, 1, 1), LogOutcome.Done) });
        Assert.Throws<InvalidOperationException>(() => sut.Evaluate(item, TrackDays(), Ctx));
    }

    [Test]
    public void Each_limit_reports_the_starting_point_it_counts_from()
    {
        var item = new ServiceItem(ItemKind.Service,
            new Limit[] { new TimeLimit(TimeUnit.Months, 12) },
            new[] { new LogEntry(TestData.D(2027, 1, 1), LogOutcome.Done) });
        var result = _sut.Evaluate(item, TrackDays(), Ctx);
        Assert.That(result.Limits[0].Since, Is.EqualTo(new LogEntry(TestData.D(2027, 1, 1), LogOutcome.Done)));
    }

    [Test]
    public void Outings_check_with_no_entries_counts_from_when_the_item_was_added()
    {
        var added = new LogEntry(TestData.D(2027, 3, 1), LogOutcome.Checked, Sequence: 100);
        var pads = new ServiceItem(ItemKind.InspectAndReplace, new Limit[] { new OutingsLimit(1), FourTrackDaysGuide }, Array.Empty<LogEntry>(), added);
        var result = _sut.Evaluate(pads, TrackDays((2, 1), (4, 1)), Ctx);
        Assert.That(result.Status, Is.EqualTo(DueStatus.Due));
        Assert.That(result.Limits[0].Since, Is.EqualTo(added));
        Assert.That(result.Limits[0].SinceAdded, Is.True);
        Assert.That(result.Limits[1].Status, Is.EqualTo(DueStatus.NeedsStartingPoint));
    }

    [Test]
    public void Outings_check_added_with_no_outings_since_is_ok()
    {
        var pads = new ServiceItem(ItemKind.InspectAndReplace, new Limit[] { new OutingsLimit(1) }, Array.Empty<LogEntry>(),
            new LogEntry(TestData.D(2027, 3, 1), LogOutcome.Checked));
        Assert.That(_sut.Evaluate(pads, TrackDays((2, 1)), Ctx).Status, Is.EqualTo(DueStatus.Ok));
    }

    [Test]
    public void Time_and_wear_limits_still_need_a_starting_point_after_the_item_is_added()
    {
        var oil = new ServiceItem(ItemKind.Service, new Limit[] { new TimeLimit(TimeUnit.Months, 12) }, Array.Empty<LogEntry>(),
            new LogEntry(TestData.D(2027, 3, 1), LogOutcome.Checked));
        Assert.That(_sut.Evaluate(oil, TrackDays(), Ctx).Status, Is.EqualTo(DueStatus.NeedsStartingPoint));
    }

    [Test]
    public void A_real_entry_wins_over_when_the_item_was_added()
    {
        var check = new LogEntry(TestData.D(2027, 4, 2), LogOutcome.Checked);
        var pads = new ServiceItem(ItemKind.InspectAndReplace, new Limit[] { new OutingsLimit(1) }, new[] { check },
            new LogEntry(TestData.D(2027, 3, 1), LogOutcome.Checked));
        var result = _sut.Evaluate(pads, TrackDays((4, 1)), Ctx);
        Assert.That(result.Status, Is.EqualTo(DueStatus.Ok));
        Assert.That(result.Limits[0].Since, Is.EqualTo(check));
        Assert.That(result.Limits[0].SinceAdded, Is.False);
    }

    [Test]
    public void A_guide_with_nothing_to_count_from_is_a_missing_starting_point_without_changing_the_status()
    {
        var pads = new ServiceItem(ItemKind.InspectAndReplace, new Limit[] { new OutingsLimit(1), FourTrackDaysGuide }, Array.Empty<LogEntry>(),
            new LogEntry(TestData.D(2027, 3, 1), LogOutcome.Checked));
        var result = _sut.Evaluate(pads, TrackDays(), Ctx);
        Assert.That(result.Status, Is.EqualTo(DueStatus.Ok));
        Assert.That(result.MissingStartingPoint, Is.True);
    }
}

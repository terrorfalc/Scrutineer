using Scrutineer.Domain.Due;
using Scrutineer.Domain.Limits;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Features.Checklist;

namespace Scrutineer.Web.Tests.Checklist;

public class DescribeLimitTests
{
    private static readonly DateOnly Today = new(2027, 6, 1);
    private static readonly DescribeLimit Describe = new();

    private static WordingContext ContextFor(int typical = UseTypeIds.TrackDay, DateOnly? today = null) => new(
        today ?? Today,
        typical,
        new Dictionary<int, UseTypeNames>
        {
            [UseTypeIds.TrackDay] = new("track day", "track days"),
            [TestUseTypes.Sprint] = new("sprint", "sprints"),
        });

    private static WearLimit Wear(bool guide = false, int? roadMiles = null)
        => new(new Dictionary<int, decimal> { [UseTypeIds.TrackDay] = 3m }, roadMiles, guide);

    private static string WearText(DueStatus status, decimal? typicalLeft, bool guide = false, decimal? used = 0.5m, int? roadMiles = null, int typical = UseTypeIds.TrackDay)
        => Describe.Execute(new LimitResult(Wear(guide, roadMiles), status, used, typicalLeft), ContextFor(typical));

    private static string TimeText(DueStatus status, DateOnly due, DateOnly? today = null)
        => Describe.Execute(new LimitResult(new TimeLimit(TimeUnit.Months, 6), status, DueDate: due), ContextFor(today: today));

    [TestCase(2.9999995, "about 2 track days left")]
    [TestCase(1, "about 1 track day left")]
    [TestCase(2.5, "about 2 track days left")]
    [TestCase(0.4, "less than 1 track day left")]
    [TestCase(0, "less than 1 track day left")]
    public void Wear_with_a_typical_share_counts_whole_outings(double left, string expected)
        => Assert.That(WearText(DueStatus.Ok, (decimal)left), Is.EqualTo(expected));

    [Test]
    public void Wear_guide_only_says_roughly()
        => Assert.That(WearText(DueStatus.Ok, 2m, guide: true), Is.EqualTo("roughly 2 track days left"));

    [Test]
    public void Wear_guide_only_below_one_is_nearly_at_its_life()
        => Assert.That(WearText(DueStatus.Due, 0.4m, guide: true), Is.EqualTo("nearly at its usual life"));

    [Test]
    public void Wear_guide_only_past_its_life_says_check_closely()
        => Assert.That(WearText(DueStatus.Overdue, -0.5m, guide: true, used: 1.12m), Is.EqualTo("past its usual life, check closely"));

    [Test]
    public void Wear_overdue_says_how_far_over()
        => Assert.That(WearText(DueStatus.Overdue, -2.5m, used: 1.8m), Is.EqualTo("about 2 track days over"));

    [Test]
    public void Wear_just_overdue_says_under_one_over()
        => Assert.That(WearText(DueStatus.Overdue, -0.5m, used: 1.1m), Is.EqualTo("just past its life (under 1 track day over)"));

    [Test]
    public void Wear_overdue_by_road_miles()
        => Assert.That(WearText(DueStatus.Overdue, null, used: 1.25m, roadMiles: 6000), Is.EqualTo("about 1,500 road miles over"));

    [Test]
    public void Wear_uses_the_typical_use_types_names()
        => Assert.That(WearText(DueStatus.Ok, 3m, typical: TestUseTypes.Sprint), Is.EqualTo("about 3 sprints left"));

    [Test]
    public void Wear_without_a_typical_share_but_with_a_road_life_counts_road_miles()
        => Assert.That(WearText(DueStatus.Ok, null, used: 0.6m, roadMiles: 6000), Is.EqualTo("about 2,400 road miles left"));

    [Test]
    public void Wear_road_miles_guide_only_says_roughly()
        => Assert.That(WearText(DueStatus.Ok, null, guide: true, used: 0.6m, roadMiles: 6000), Is.EqualTo("roughly 2,400 road miles left"));

    [Test]
    public void Wear_road_miles_guide_past_its_life_says_check_closely()
        => Assert.That(WearText(DueStatus.Overdue, null, guide: true, used: 1.2m, roadMiles: 6000), Is.EqualTo("past its usual life, check closely"));

    [Test]
    public void Wear_without_a_typical_share_or_road_life_counts_outings_of_a_type_it_lists()
        => Assert.That(WearText(DueStatus.Ok, null, used: 0.456m), Is.EqualTo("about 1 track day left"));

    [Test]
    public void Wear_never_reads_as_a_percentage()
    {
        var sprintOnly = new WearLimit(new Dictionary<int, decimal> { [TestUseTypes.Sprint] = 10m });

        var text = Describe.Execute(new LimitResult(sprintOnly, DueStatus.Ok, 0.3m), ContextFor());

        Assert.That(text, Is.EqualTo("about 7 sprints left"));
        Assert.That(text, Does.Not.Contain("%"));
    }

    [Test]
    public void Any_limit_needing_a_starting_point_reads_not_done_yet()
    {
        foreach (Limit limit in new Limit[] { Wear(), new OutingsLimit(3), new TimeLimit(TimeUnit.Days, 30) })
            Assert.That(Describe.Execute(new LimitResult(limit, DueStatus.NeedsStartingPoint), ContextFor()), Is.EqualTo("not done yet"));
    }

    private static string OutingsText(OutingsLimit limit, DueStatus status, int? left = null)
        => Describe.Execute(new LimitResult(limit, status, OutingsLeft: left), ContextFor());

    [Test]
    public void Outings_overdue_without_a_count_reads_overdue()
        => Assert.That(OutingsText(new OutingsLimit(1), DueStatus.Overdue, 0), Is.EqualTo("overdue"));

    [Test]
    public void Outings_overdue_says_how_many_over()
        => Assert.That(Describe.Execute(new LimitResult(new OutingsLimit(3, new HashSet<int> { TestUseTypes.Sprint }), DueStatus.Overdue, OutingsLeft: 0, LifeUsed: 5m / 3m), ContextFor()),
            Is.EqualTo("2 sprints over"));

    [Test]
    public void Outings_due_reads_do_before_next_use()
        => Assert.That(OutingsText(new OutingsLimit(1), DueStatus.Due, 0), Is.EqualTo("do before next use"));

    [Test]
    public void Outings_every_one_reads_after_every_outing()
        => Assert.That(OutingsText(new OutingsLimit(1), DueStatus.Ok, 1), Is.EqualTo("after every outing"));

    [Test]
    public void Outings_every_one_of_a_single_type_names_the_type()
        => Assert.That(OutingsText(new OutingsLimit(1, new HashSet<int> { UseTypeIds.TrackDay }), DueStatus.Ok, 1), Is.EqualTo("after every track day"));

    [Test]
    public void Outings_every_one_with_several_types_stays_generic()
        => Assert.That(OutingsText(new OutingsLimit(1, new HashSet<int> { UseTypeIds.TrackDay, TestUseTypes.Sprint }), DueStatus.Ok, 1), Is.EqualTo("after every outing"));

    [Test]
    public void Outings_left_with_no_filter_says_outings()
        => Assert.That(OutingsText(new OutingsLimit(3), DueStatus.Ok, 2), Is.EqualTo("2 more outings"));

    [Test]
    public void Outings_left_of_one_is_singular()
        => Assert.That(OutingsText(new OutingsLimit(3), DueStatus.Ok, 1), Is.EqualTo("1 more outing"));

    [Test]
    public void Outings_left_with_a_single_type_filter_names_the_type()
        => Assert.That(OutingsText(new OutingsLimit(3, new HashSet<int> { TestUseTypes.Sprint }), DueStatus.Ok, 2), Is.EqualTo("2 more sprints"));

    [Test]
    public void Outings_left_of_one_with_a_single_type_filter_is_singular()
        => Assert.That(OutingsText(new OutingsLimit(3, new HashSet<int> { TestUseTypes.Sprint }), DueStatus.Ok, 1), Is.EqualTo("1 more sprint"));

    [Test]
    public void Time_overdue_gives_the_date()
        => Assert.That(TimeText(DueStatus.Overdue, new DateOnly(2027, 5, 3)), Is.EqualTo("was due 3 May 2027"));

    [Test]
    public void Time_due_today()
        => Assert.That(TimeText(DueStatus.Due, Today), Is.EqualTo("due today"));

    [Test]
    public void Time_due_tomorrow()
        => Assert.That(TimeText(DueStatus.Due, Today.AddDays(1)), Is.EqualTo("due tomorrow"));

    [TestCase(2, "due in 2 days")]
    [TestCase(31, "due in 31 days")]
    public void Time_within_a_month_counts_days(int days, string expected)
        => Assert.That(TimeText(DueStatus.Ok, Today.AddDays(days)), Is.EqualTo(expected));

    [Test]
    public void Time_beyond_31_days_counts_whole_months()
        => Assert.That(TimeText(DueStatus.Ok, new DateOnly(2027, 9, 30)), Is.EqualTo("due in 3 months"));

    [Test]
    public void Time_32_days_away_is_one_month()
        => Assert.That(TimeText(DueStatus.Ok, Today.AddDays(32)), Is.EqualTo("due in 1 month"));

    [Test]
    public void Time_23_months_stays_in_months()
        => Assert.That(TimeText(DueStatus.Ok, new DateOnly(2029, 5, 20)), Is.EqualTo("due in 23 months"));

    [Test]
    public void Time_from_24_months_counts_years()
        => Assert.That(TimeText(DueStatus.Ok, new DateOnly(2029, 6, 1)), Is.EqualTo("due in 2 years"));

    [Test]
    public void Time_three_years_away()
        => Assert.That(TimeText(DueStatus.Ok, new DateOnly(2030, 6, 1)), Is.EqualTo("due in 3 years"));

    [Test]
    public void Time_years_round_down()
        => Assert.That(TimeText(DueStatus.Ok, new DateOnly(2030, 5, 31)), Is.EqualTo("due in 2 years"));
}

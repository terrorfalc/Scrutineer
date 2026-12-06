using Scrutineer.Domain.Due;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Limits;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Features.Checklist;
using Scrutineer.Web.Features.Items;

namespace Scrutineer.Web.Tests.Items;

public class DescribeLimitWorkingTests
{
    private static readonly WordingContext Context = new(new DateOnly(2027, 6, 1), UseTypeIds.TrackDay, new Dictionary<int, UseTypeNames>
    {
        [UseTypeIds.TrackDay] = new("track day", "track days"),
        [TestUseTypes.Sprint] = new("sprint", "sprints"),
    });

    private static readonly LogEntry Checked = new(new DateOnly(2027, 5, 1), LogOutcome.Checked);

    [Test]
    public void No_starting_point_says_so()
        => Assert.That(DescribeLimitWorking.Execute(new LimitResult(new TimeLimit(TimeUnit.Years, 5), DueStatus.NeedsStartingPoint), Context),
            Is.EqualTo(new[] { "No starting point yet, so nothing is counted" }));

    [Test]
    public void Every_outing_check()
        => Assert.That(DescribeLimitWorking.Execute(new LimitResult(new OutingsLimit(1), DueStatus.Due, OutingsLeft: 0, LifeUsed: 1m, Since: Checked), Context),
            Is.EqualTo(new[] { "Counted from 1 May 2027 (checked)", "Check after every outing", "1 outing since" }));

    [Test]
    public void Outings_of_one_type()
        => Assert.That(DescribeLimitWorking.Execute(
                new LimitResult(new OutingsLimit(4, new HashSet<int> { TestUseTypes.Sprint }), DueStatus.Ok, OutingsLeft: 3, LifeUsed: 0.25m, Since: Checked), Context),
            Is.EqualTo(new[] { "Counted from 1 May 2027 (checked)", "Every 4 sprints", "1 sprint since" }));

    [Test]
    public void Guide_only_wear_with_road_miles()
    {
        var wear = new WearLimit(new Dictionary<int, decimal> { [UseTypeIds.TrackDay] = 4 }, RoadMilesLife: 20_000, GuideOnly: true);
        var result = new LimitResult(wear, DueStatus.Ok, WearUsed: 0.5m, LifeUsed: 0.5m, TypicalOutingShare: 0.25m, Since: Checked with { Outcome = LogOutcome.Replaced });

        Assert.That(DescribeLimitWorking.Execute(result, Context), Is.EqualTo(new[]
        {
            "Counted from 1 May 2027 (replaced)",
            "Lasts 4 track days or 20,000 road miles",
            "50% used so far",
            "One typical track day uses about 25%",
            "A rough guide only: it never makes the item due",
        }));
    }

    [Test]
    public void Check_counted_from_when_the_item_was_added()
        => Assert.That(DescribeLimitWorking.Execute(new LimitResult(new OutingsLimit(1), DueStatus.Ok, OutingsLeft: 1, LifeUsed: 0m, Since: Checked, SinceAdded: true), Context)[0],
            Is.EqualTo("Counted from 1 May 2027 (when it was added)"));
}

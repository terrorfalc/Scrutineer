using Scrutineer.Domain.Due;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Limits;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Features.Checklist;

namespace Scrutineer.Web.Tests.Checklist;

public class DescribeChecklistItemTests
{
    private static readonly DateOnly Today = new(2027, 6, 1);
    private static readonly DescribeChecklistItem Describe = new(new DescribeLimit());

    private static readonly WordingContext Context = new(
        Today,
        UseTypeIds.TrackDay,
        new Dictionary<int, UseTypeNames>
        {
            [UseTypeIds.TrackDay] = new("track day", "track days"),
            [TestUseTypes.Sprint] = new("sprint", "sprints"),
        });

    private static LimitResult GuideWear(DueStatus status = DueStatus.Ok, decimal typicalLeft = 2m)
        => new(new WearLimit(new Dictionary<int, decimal> { [UseTypeIds.TrackDay] = 3m }, GuideOnly: true), status, 0.5m, typicalLeft);

    private static LimitResult Outings(DueStatus status, int left = 0, int count = 1)
        => new(new OutingsLimit(count), status, OutingsLeft: left);

    private static LimitResult Time(DueStatus status, DateOnly due)
        => new(new TimeLimit(TimeUnit.Months, 6), status, DueDate: due);

    private static ServiceItemResult Item(DueStatus status, params LimitResult[] limits) => new(status, limits);

    [Test]
    public void Inspection_due_names_the_latest_venue()
    {
        var result = Item(DueStatus.Due, Outings(DueStatus.Due), GuideWear());

        var wording = Describe.Execute(ItemKind.InspectAndReplace, result, new LatestOuting(new DateOnly(2027, 5, 20), "track day", "Snetterton"), Context);

        Assert.That(wording.Headline, Is.EqualTo("check after Snetterton"));
        Assert.That(wording.Note, Is.EqualTo("roughly 2 track days left"));
    }

    [Test]
    public void Inspection_due_without_a_venue_names_the_use_type()
    {
        var result = Item(DueStatus.Overdue, Outings(DueStatus.Overdue), GuideWear());

        var wording = Describe.Execute(ItemKind.InspectAndReplace, result, new LatestOuting(new DateOnly(2027, 5, 20), "sprint", null), Context);

        Assert.That(wording.Headline, Is.EqualTo("check after sprint"));
    }

    [Test]
    public void Inspection_due_with_no_outing_logged_says_check_before_next_use()
    {
        var wording = Describe.Execute(ItemKind.InspectAndReplace, Item(DueStatus.Due, Outings(DueStatus.Due)), null, Context);

        Assert.That(wording.Headline, Is.EqualTo("check before next use"));
    }

    [Test]
    public void A_service_item_with_outings_due_says_do_before_next_use()
    {
        var wording = Describe.Execute(ItemKind.Service, Item(DueStatus.Due, Outings(DueStatus.Due)), null, Context);

        Assert.That(wording.Headline, Is.EqualTo("do before next use"));
    }

    [Test]
    public void Inspection_not_yet_due_describes_the_limit()
    {
        var wording = Describe.Execute(ItemKind.InspectAndReplace, Item(DueStatus.Ok, Outings(DueStatus.Ok, 2, 3)), null, Context);

        Assert.That(wording.Headline, Is.EqualTo("2 more outings"));
    }

    [Test]
    public void Overdue_beats_ok_when_choosing_the_headline()
    {
        var wear = new LimitResult(new WearLimit(new Dictionary<int, decimal> { [UseTypeIds.TrackDay] = 3m }), DueStatus.Ok, 0.2m, 4m);
        var time = Time(DueStatus.Overdue, new DateOnly(2027, 5, 3));

        var wording = Describe.Execute(ItemKind.Service, Item(DueStatus.Overdue, wear, time), null, Context);

        Assert.That(wording.Headline, Is.EqualTo("was due 3 May 2027"));
    }

    [Test]
    public void Ties_go_to_the_earliest_limit()
    {
        var first = Time(DueStatus.Due, Today.AddDays(5));
        var second = Time(DueStatus.Due, Today.AddDays(9));

        var wording = Describe.Execute(ItemKind.Service, Item(DueStatus.Due, first, second), null, Context);

        Assert.That(wording.Headline, Is.EqualTo("due in 5 days"));
    }

    [Test]
    public void Needs_a_starting_point_asks_when_it_was_last_done()
    {
        var result = Item(DueStatus.NeedsStartingPoint, new LimitResult(new OutingsLimit(1), DueStatus.NeedsStartingPoint));

        var wording = Describe.Execute(ItemKind.Service, result, null, Context);

        Assert.That(wording.Headline, Is.EqualTo("when was this last done?"));
        Assert.That(wording.Note, Is.Null);
    }

    [Test]
    public void Guide_only_overdue_wear_never_becomes_the_headline()
    {
        var wear = GuideWear(DueStatus.Overdue, -0.5m);
        var outings = Outings(DueStatus.Ok, 1);

        var wording = Describe.Execute(ItemKind.Service, Item(DueStatus.Ok, wear, outings), null, Context);

        Assert.That(wording.Headline, Is.EqualTo("after every outing"));
        Assert.That(wording.Note, Is.EqualTo("past its usual life, check closely"));
    }

    [Test]
    public void With_only_guide_limits_the_first_limit_decides()
    {
        var wording = Describe.Execute(ItemKind.Service, Item(DueStatus.Ok, GuideWear(typicalLeft: 3m)), null, Context);

        Assert.That(wording.Headline, Is.EqualTo("roughly 3 track days left"));
    }

    [Test]
    public void No_note_without_a_guide_only_wear_limit()
    {
        var wear = new LimitResult(new WearLimit(new Dictionary<int, decimal> { [UseTypeIds.TrackDay] = 3m }), DueStatus.Ok, 0.2m, 4m);

        var wording = Describe.Execute(ItemKind.Service, Item(DueStatus.Ok, wear), null, Context);

        Assert.That(wording.Note, Is.Null);
    }
}

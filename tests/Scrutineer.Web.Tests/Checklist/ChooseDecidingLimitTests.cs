using Scrutineer.Domain.Due;
using Scrutineer.Domain.Limits;
using Scrutineer.Web.Features.Checklist;

namespace Scrutineer.Web.Tests.Checklist;

public class ChooseDecidingLimitTests
{
    private static readonly TimeLimit Months = new(TimeUnit.Months, 12);
    private static readonly OutingsLimit Outings = new(1);
    private static readonly OutingsLimit Guide = new(2, GuideOnly: true);

    private static ServiceItemResult Result(params LimitResult[] limits)
        => new(limits.Max(l => l.Status), limits);

    [Test]
    public void Worst_status_wins_and_earliest_wins_a_tie()
    {
        var first = new LimitResult(Months, DueStatus.Due);
        var worse = new LimitResult(Outings, DueStatus.Overdue);
        var tied = new LimitResult(new TimeLimit(TimeUnit.Days, 3), DueStatus.Overdue);

        Assert.That(ChooseDecidingLimit.Execute(Result(first, worse, tied)), Is.SameAs(worse));
    }

    [Test]
    public void Guide_only_limits_are_ignored_unless_they_are_all_there_is()
    {
        var guide = new LimitResult(Guide, DueStatus.Overdue);
        var plain = new LimitResult(Months, DueStatus.Ok);

        Assert.That(ChooseDecidingLimit.Execute(Result(guide, plain)), Is.SameAs(plain));
        Assert.That(ChooseDecidingLimit.Execute(Result(guide)), Is.SameAs(guide));
    }

    [Test]
    public void Among_equal_statuses_the_limit_closest_to_running_out_wins()
    {
        var time = new LimitResult(Months, DueStatus.Ok, LifeUsed: 0.4m);
        var wear = new LimitResult(new WearLimit(new Dictionary<int, decimal> { [1] = 4 }), DueStatus.Ok, WearUsed: 0.75m, LifeUsed: 0.75m);

        Assert.That(ChooseDecidingLimit.Execute(Result(time, wear)), Is.SameAs(wear));
    }
}

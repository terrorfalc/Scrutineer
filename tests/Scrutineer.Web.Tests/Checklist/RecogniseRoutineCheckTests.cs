using Scrutineer.Domain.Due;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Limits;
using Scrutineer.Web.Features.Checklist;

namespace Scrutineer.Web.Tests.Checklist;

public class RecogniseRoutineCheckTests
{
    private static readonly WearLimit Guide = new(new Dictionary<int, decimal> { [1] = 4 }, GuideOnly: true);

    private static ServiceItemResult Result(params LimitResult[] limits)
        => new(limits.Where(l => !l.Limit.GuideOnly).Select(l => l.Status).DefaultIfEmpty(DueStatus.Ok).Max(), limits);

    [Test]
    public void Pads_due_after_an_outing_are_a_routine_check()
        => Assert.That(RecogniseRoutineCheck.Execute(ItemKind.InspectAndReplace,
            Result(new LimitResult(new OutingsLimit(1), DueStatus.Due), new LimitResult(Guide, DueStatus.Overdue))), Is.True);

    [Test]
    public void An_item_that_is_fine_is_not()
        => Assert.That(RecogniseRoutineCheck.Execute(ItemKind.InspectAndReplace,
            Result(new LimitResult(new OutingsLimit(1), DueStatus.Ok))), Is.False);

    [Test]
    public void Tyres_also_due_by_age_are_not()
        => Assert.That(RecogniseRoutineCheck.Execute(ItemKind.InspectAndReplace,
            Result(new LimitResult(new OutingsLimit(1), DueStatus.Due), new LimitResult(new TimeLimit(TimeUnit.Years, 5), DueStatus.Overdue))), Is.False);

    [Test]
    public void A_service_item_made_only_of_an_outings_count_is()
        => Assert.That(RecogniseRoutineCheck.Execute(ItemKind.Service,
            Result(new LimitResult(new OutingsLimit(1), DueStatus.Due))), Is.True);

    [Test]
    public void A_service_item_with_a_time_limit_as_well_is_not()
        => Assert.That(RecogniseRoutineCheck.Execute(ItemKind.Service,
            Result(new LimitResult(new OutingsLimit(3), DueStatus.Due), new LimitResult(new TimeLimit(TimeUnit.Months, 12), DueStatus.Ok))), Is.False);
}

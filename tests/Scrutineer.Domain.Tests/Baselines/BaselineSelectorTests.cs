using Scrutineer.Domain.Baselines;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Limits;
using Scrutineer.Domain.Usage;

namespace Scrutineer.Domain.Tests.Baselines;

public class BaselineSelectorTests
{
    private readonly BaselineSelector _sut = new();
    private static readonly LogEntry ReplacedMar = new(TestData.D(2027, 3, 1), LogOutcome.Replaced);
    private static readonly LogEntry CheckedMay = new(TestData.D(2027, 5, 1), LogOutcome.Checked);
    private static readonly WearLimit Wear = new(new Dictionary<int, decimal> { [UseTypeIds.TrackDay] = 4 });

    [Test]
    public void Service_item_uses_the_latest_entry_for_any_limit()
    {
        var entries = new[] { new LogEntry(TestData.D(2027, 3, 1), LogOutcome.Done), new LogEntry(TestData.D(2027, 5, 1), LogOutcome.Done) };
        Assert.That(_sut.Select(ItemKind.Service, new TimeLimit(TimeUnit.Months, 12), entries)!.Date, Is.EqualTo(TestData.D(2027, 5, 1)));
    }

    [Test]
    public void Checked_resets_the_inspection_limit()
        => Assert.That(_sut.Select(ItemKind.InspectAndReplace, new OutingsLimit(1), new[] { ReplacedMar, CheckedMay }), Is.EqualTo(CheckedMay));

    [Test]
    public void Only_replaced_resets_wear_and_time_on_inspect_items()
    {
        var entries = new[] { ReplacedMar, CheckedMay };
        Assert.That(_sut.Select(ItemKind.InspectAndReplace, Wear, entries), Is.EqualTo(ReplacedMar));
        Assert.That(_sut.Select(ItemKind.InspectAndReplace, new TimeLimit(TimeUnit.Years, 5), entries), Is.EqualTo(ReplacedMar));
    }

    [Test]
    public void Returns_null_when_no_entry_resets_the_limit()
    {
        Assert.That(_sut.Select(ItemKind.Service, Wear, Array.Empty<LogEntry>()), Is.Null);
        Assert.That(_sut.Select(ItemKind.InspectAndReplace, Wear, new[] { CheckedMay }), Is.Null);
    }

    [Test]
    public void Same_date_entries_pick_the_later_recorded()
    {
        var first = new LogEntry(TestData.D(2027, 5, 1), LogOutcome.Done, Sequence: 1);
        var second = first with { Sequence = 2 };
        Assert.That(_sut.Select(ItemKind.Service, new TimeLimit(TimeUnit.Months, 12), new[] { second, first }), Is.EqualTo(second));
        Assert.That(_sut.Select(ItemKind.Service, new TimeLimit(TimeUnit.Months, 12), new[] { first, second }), Is.EqualTo(second));
    }

    [Test]
    public void Done_from_before_a_service_item_became_inspect_and_replace_still_resets_everything()
    {
        var done = new LogEntry(TestData.D(2027, 4, 1), LogOutcome.Done);
        var entries = new[] { ReplacedMar, done, CheckedMay };
        Assert.That(_sut.Select(ItemKind.InspectAndReplace, Wear, entries), Is.EqualTo(done));
        Assert.That(_sut.Select(ItemKind.InspectAndReplace, new TimeLimit(TimeUnit.Years, 5), entries), Is.EqualTo(done));
        Assert.That(_sut.Select(ItemKind.InspectAndReplace, new OutingsLimit(1), entries), Is.EqualTo(CheckedMay));
    }
}

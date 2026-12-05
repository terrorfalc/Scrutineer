using Scrutineer.Domain.Items;
using Scrutineer.Domain.Usage;

namespace Scrutineer.Domain.Tests.Items;

public class LogEntryTests
{
    private static readonly LogEntry Entry = new(TestData.D(2027, 5, 10), LogOutcome.Checked, Sequence: 100);

    [TestCase(5, 9, 500L, false)]   // earlier date never counts, whatever the order
    [TestCase(5, 10, 50L, false)]   // same day, logged before the entry
    [TestCase(5, 10, 100L, true)]   // same day, equal order: counts as after the entry
    [TestCase(5, 10, 150L, true)]   // same day, logged after the entry
    [TestCase(5, 11, 50L, true)]    // later date always counts
    public void Precedes_uses_date_then_recording_order(int m, int d, long seq, bool expected)
        => Assert.That(Entry.Precedes(new Use(TestData.D(2027, m, d), UseTypeIds.TrackDay, Intensity.Typical, seq)), Is.EqualTo(expected));

    [Test]
    public void Precedes_same_day_use_when_order_is_unknown()
    {
        Assert.That(Entry.Precedes(new Use(TestData.D(2027, 5, 10), UseTypeIds.TrackDay, Intensity.Typical)), Is.True);
        Assert.That((Entry with { Sequence = null }).Precedes(new Use(TestData.D(2027, 5, 10), UseTypeIds.TrackDay, Intensity.Typical, 50)), Is.True);
    }
}

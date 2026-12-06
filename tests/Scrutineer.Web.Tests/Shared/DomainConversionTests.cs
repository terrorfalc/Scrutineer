using Scrutineer.Domain.Limits;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data;
using Scrutineer.Web.Data.Records;

namespace Scrutineer.Web.Tests.Shared;

public class DomainConversionTests
{
    [Test]
    public void Wear_limit_becomes_life_by_use_type()
    {
        var record = new WearLimitRecord
        {
            RoadMilesLife = 6000,
            GuideOnly = true,
            Lives = [new WearLifeRecord { UseTypeId = 1, Life = 3m }, new WearLifeRecord { UseTypeId = 2, Life = 10m }],
        };

        var limit = (WearLimit)record.ToDomain();

        Assert.That(limit.LifeByUseType, Is.EqualTo(new Dictionary<int, decimal> { [1] = 3m, [2] = 10m }));
        Assert.That(limit.RoadMilesLife, Is.EqualTo(6000));
        Assert.That(limit.GuideOnly, Is.True);
    }

    [Test]
    public void Outings_limit_with_no_types_means_all_types()
    {
        var limit = (OutingsLimit)new OutingsLimitRecord { Count = 5, UseTypeIds = [] }.ToDomain();

        Assert.That(limit.UseTypeIds, Is.Null);
    }

    [Test]
    public void Outings_limit_keeps_its_type_filter()
    {
        var limit = (OutingsLimit)new OutingsLimitRecord { Count = 5, UseTypeIds = [TestUseTypes.Sprint] }.ToDomain();

        Assert.That(limit.UseTypeIds, Is.EquivalentTo(new[] { TestUseTypes.Sprint }));
    }

    [Test]
    public void Log_entry_sequence_is_recording_ticks()
    {
        var recorded = new DateTime(2027, 5, 10, 18, 0, 0, DateTimeKind.Utc);

        var entry = new LogEntryRecord { Date = new DateOnly(2027, 5, 10), RecordedAtUtc = recorded }.ToDomain();

        Assert.That(entry.Sequence, Is.EqualTo(recorded.Ticks));
    }

    [Test]
    public void Item_added_date_becomes_its_added_marker()
    {
        var added = new DateTime(2027, 6, 1, 9, 0, 0, DateTimeKind.Utc);
        var item = new ServiceItemRecord { AddedOn = new DateOnly(2027, 6, 1), AddedAtUtc = added }.ToDomain();
        Assert.That(item.Added, Is.EqualTo(new Scrutineer.Domain.Items.LogEntry(new DateOnly(2027, 6, 1), Scrutineer.Domain.Items.LogOutcome.Checked, Sequence: added.Ticks)));
        Assert.That(new ServiceItemRecord().ToDomain().Added, Is.Null);
    }
}

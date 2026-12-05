using Scrutineer.Domain.Limits;

namespace Scrutineer.Web.Data.Records;

public abstract class LimitRecord
{
    public int Id { get; set; }
    public int ServiceItemId { get; set; }
    public bool GuideOnly { get; set; }
}

public sealed class WearLimitRecord : LimitRecord
{
    public int? RoadMilesLife { get; set; }
    public List<WearLifeRecord> Lives { get; set; } = [];
}

public sealed class WearLifeRecord
{
    public int Id { get; set; }
    public int WearLimitRecordId { get; set; }
    public int UseTypeId { get; set; }
    public decimal Life { get; set; }
}

public sealed class OutingsLimitRecord : LimitRecord
{
    public int Count { get; set; }
    public List<int> UseTypeIds { get; set; } = [];
}

public sealed class TimeLimitRecord : LimitRecord
{
    public TimeUnit Unit { get; set; }
    public int Amount { get; set; }
}

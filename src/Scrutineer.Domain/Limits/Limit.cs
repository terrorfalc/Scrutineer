namespace Scrutineer.Domain.Limits;

public abstract record Limit(bool GuideOnly);

public sealed record WearLimit(
    IReadOnlyDictionary<int, decimal> LifeByUseType,
    int? RoadMilesLife = null,
    bool GuideOnly = false) : Limit(GuideOnly);

public sealed record OutingsLimit(
    int Count,
    IReadOnlySet<int>? UseTypeIds = null,
    bool GuideOnly = false) : Limit(GuideOnly);

public enum TimeUnit { Days, Months, Years }

public sealed record TimeLimit(TimeUnit Unit, int Amount, bool GuideOnly = false) : Limit(GuideOnly);

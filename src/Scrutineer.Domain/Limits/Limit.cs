namespace Scrutineer.Domain.Limits;

public abstract record Limit(bool GuideOnly);

public sealed record WearLimit(
    IReadOnlyDictionary<int, decimal> LifeByUseType,
    int? RoadMilesLife = null,
    bool GuideOnly = false) : Limit(GuideOnly)
{
    public IReadOnlyDictionary<int, decimal> LifeByUseType { get; init; } = Guard.AllPositive(LifeByUseType);
    public int? RoadMilesLife { get; init; } = Guard.PositiveWhenSet(RoadMilesLife);
}

public sealed record OutingsLimit(
    int Count,
    IReadOnlySet<int>? UseTypeIds = null,
    bool GuideOnly = false) : Limit(GuideOnly)
{
    public int Count { get; init; } = Guard.Positive(Count);
}

public enum TimeUnit { Days, Months, Years }

public sealed record TimeLimit(TimeUnit Unit, int Amount, bool GuideOnly = false) : Limit(GuideOnly)
{
    public int Amount { get; init; } = Guard.Positive(Amount);
}

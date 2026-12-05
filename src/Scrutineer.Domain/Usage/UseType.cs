namespace Scrutineer.Domain.Usage;

public sealed record UseType(int Id, string Name, decimal TrackDayEquivalent)
{
    public decimal TrackDayEquivalent { get; init; } = Guard.Positive(TrackDayEquivalent);
}

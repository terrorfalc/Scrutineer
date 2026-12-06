namespace Scrutineer.Domain.Due;

public sealed record ServiceItemResult(DueStatus Status, IReadOnlyList<LimitResult> Limits)
{
    /// <summary>True when any limit, a rough guide included, has nothing to count from yet.</summary>
    public bool MissingStartingPoint => Limits.Any(l => l.Status == DueStatus.NeedsStartingPoint);
}

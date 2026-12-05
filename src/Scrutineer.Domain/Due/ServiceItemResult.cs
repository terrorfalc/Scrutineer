namespace Scrutineer.Domain.Due;

public sealed record ServiceItemResult(DueStatus Status, IReadOnlyList<LimitResult> Limits);

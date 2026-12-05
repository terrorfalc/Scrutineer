using Scrutineer.Domain.Limits;

namespace Scrutineer.Domain.Due;

public sealed record LimitResult(
    Limit Limit,
    DueStatus Status,
    decimal? WearUsed = null,
    decimal? TypicalOutingsLeft = null,
    int? OutingsLeft = null,
    DateOnly? DueDate = null);

using Scrutineer.Domain.Items;
using Scrutineer.Domain.Limits;

namespace Scrutineer.Domain.Due;

/// <summary>
/// One limit's state. <see cref="LifeUsed"/> is the share of the limit's life gone (1 = at the limit), for any kind of limit;
/// <see cref="Since"/> is the log entry it counts from (or when the item was added, if <see cref="SinceAdded"/>); <see cref="TypicalOutingShare"/> is the life one typical outing uses (wear only).
/// </summary>
public sealed record LimitResult(
    Limit Limit,
    DueStatus Status,
    decimal? WearUsed = null,
    decimal? TypicalOutingsLeft = null,
    int? OutingsLeft = null,
    DateOnly? DueDate = null,
    decimal? LifeUsed = null,
    LogEntry? Since = null,
    decimal? TypicalOutingShare = null,
    bool SinceAdded = false);

using Scrutineer.Domain.Items;
using Scrutineer.Domain.Limits;

namespace Scrutineer.Domain.Baselines;

public sealed class BaselineSelector
{
    public LogEntry? Select(ItemKind kind, Limit limit, IReadOnlyList<LogEntry> entries)
        => entries
            .Where(entry => ResetsLimit(kind, limit, entry))
            .OrderByDescending(entry => entry.Date)
            .ThenByDescending(entry => entry.Sequence ?? long.MinValue)
            .FirstOrDefault();

    private static bool ResetsLimit(ItemKind kind, Limit limit, LogEntry entry)
        => kind == ItemKind.Service
           || entry.Outcome == LogOutcome.Replaced
           || (entry.Outcome == LogOutcome.Checked && limit is OutingsLimit);
}

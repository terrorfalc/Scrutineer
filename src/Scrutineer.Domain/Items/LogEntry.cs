using Scrutineer.Domain.Usage;

namespace Scrutineer.Domain.Items;

public sealed record LogEntry(DateOnly Date, LogOutcome Outcome, int? Odometer = null, long? Sequence = null)
{
    /// <summary>
    /// True when the use counts as after this entry: a later date, or the same date and recorded at or after it.
    /// When the recording order is unknown, a same-day use counts as after.
    /// </summary>
    public bool Precedes(Use use)
        => use.Date > Date
           || (use.Date == Date && (use.Sequence is null || Sequence is null || use.Sequence >= Sequence));
}

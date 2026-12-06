using Scrutineer.Domain.Items;
using Scrutineer.Domain.Limits;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data.Records;

namespace Scrutineer.Web.Data;

public static class DomainConversion
{
    public static Use ToDomain(this UseRecord use)
        => new(use.Date, use.UseTypeId, use.Intensity, use.RecordedAtUtc.Ticks);

    public static OdometerReading ToDomain(this OdometerRecord reading)
        => new(reading.Date, reading.Miles);

    public static UseType ToDomain(this UseTypeRecord useType)
        => new(useType.Id, useType.Name, useType.TrackDayEquivalent);

    public static LogEntry ToDomain(this LogEntryRecord entry)
        => new(entry.Date, entry.Outcome, entry.Odometer, entry.RecordedAtUtc.Ticks);

    public static Limit ToDomain(this LimitRecord limit) => limit switch
    {
        WearLimitRecord w => new WearLimit(
            w.Lives.ToDictionary(l => l.UseTypeId, l => l.Life), w.RoadMilesLife, w.GuideOnly),
        OutingsLimitRecord o => new OutingsLimit(
            o.Count, o.UseTypeIds.Count == 0 ? null : o.UseTypeIds.ToHashSet(), o.GuideOnly),
        TimeLimitRecord t => new TimeLimit(t.Unit, t.Amount, t.GuideOnly),
        _ => throw new InvalidOperationException($"Unknown limit record type {limit.GetType().Name}."),
    };

    public static ServiceItem ToDomain(this ServiceItemRecord item)
        => new(item.Kind, item.Limits.Select(l => l.ToDomain()).ToList(), item.Entries.Select(e => e.ToDomain()).ToList(),
            item.AddedOn is { } addedOn ? new LogEntry(addedOn, LogOutcome.Checked, Sequence: item.AddedAtUtc?.Ticks) : null);
}

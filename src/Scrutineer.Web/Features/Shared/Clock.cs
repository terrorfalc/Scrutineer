using Microsoft.Extensions.Options;

namespace Scrutineer.Web.Features.Shared;

public sealed class Clock(TimeProvider time, IOptions<ClockOptions> options, ILogger<Clock> logger)
{
    private readonly TimeZoneInfo _timeZone = Resolve(options.Value.TimeZoneId, logger);

    public DateOnly Today()
        => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time.GetUtcNow(), _timeZone).DateTime);

    public DateTime UtcNow() => time.GetUtcNow().UtcDateTime;

    /// <summary>The owner's local time now, e.g. for "showing what you saw at 14:32".</summary>
    public DateTime LocalNow() => TimeZoneInfo.ConvertTime(time.GetUtcNow(), _timeZone).DateTime;

    private static TimeZoneInfo Resolve(string timeZoneId, ILogger logger)
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId); }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            logger.LogWarning(ex, "Time zone '{TimeZoneId}' was not found; falling back to UTC, so \"today\" may be wrong around midnight.", timeZoneId);
            return TimeZoneInfo.Utc;
        }
    }
}

using Microsoft.Extensions.Options;

namespace Scrutineer.Web.Features.Shared;

public sealed class Clock(TimeProvider time, IOptions<ClockOptions> options)
{
    private readonly TimeZoneInfo _timeZone = Resolve(options.Value.TimeZoneId);

    public DateOnly Today()
        => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time.GetUtcNow(), _timeZone).DateTime);

    public DateTime UtcNow() => time.GetUtcNow().UtcDateTime;

    private static TimeZoneInfo Resolve(string timeZoneId)
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId); }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        { return TimeZoneInfo.Utc; }
    }
}

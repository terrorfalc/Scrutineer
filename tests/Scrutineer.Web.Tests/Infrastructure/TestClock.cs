using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Tests.Infrastructure;

internal static class TestClock
{
    public static Clock At(DateTimeOffset utcNow)
        => new(new FakeTimeProvider(utcNow), Options.Create(new ClockOptions()), NullLogger<Clock>.Instance);

    public static Clock On(DateOnly londonDate)
        => At(new DateTimeOffset(londonDate.Year, londonDate.Month, londonDate.Day, 12, 0, 0, TimeSpan.Zero));
}

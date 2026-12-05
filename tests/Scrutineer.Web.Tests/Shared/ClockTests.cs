using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Scrutineer.Web.Features.Shared;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.Shared;

public class ClockTests
{
    [Test]
    public void Just_after_midnight_in_summer_is_already_the_next_day_in_London()
        => Assert.That(TestClock.At(new DateTimeOffset(2027, 6, 1, 23, 30, 0, TimeSpan.Zero)).Today(), Is.EqualTo(new DateOnly(2027, 6, 2)));

    [Test]
    public void Midnight_utc_in_winter_is_the_same_day_in_London()
        => Assert.That(TestClock.At(new DateTimeOffset(2027, 1, 1, 0, 30, 0, TimeSpan.Zero)).Today(), Is.EqualTo(new DateOnly(2027, 1, 1)));

    [Test]
    public void An_unknown_time_zone_falls_back_to_utc_and_logs_a_warning()
    {
        var logs = new CapturingLogger<Clock>();
        var clock = new Clock(
            new FakeTimeProvider(new DateTimeOffset(2027, 6, 1, 23, 30, 0, TimeSpan.Zero)),
            Options.Create(new ClockOptions { TimeZoneId = "Nowhere/Land" }), logs);

        Assert.That(clock.Today(), Is.EqualTo(new DateOnly(2027, 6, 1)));
        Assert.That(logs.Warnings, Has.Count.EqualTo(1));
        Assert.That(logs.Warnings.Single(), Does.Contain("Nowhere/Land"));
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<string> Warnings { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Warning)
                Warnings.Add(formatter(state, exception));
        }
    }
}

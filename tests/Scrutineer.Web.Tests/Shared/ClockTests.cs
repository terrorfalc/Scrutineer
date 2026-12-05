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
}

using Scrutineer.Domain.Baselines;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Usage;

namespace Scrutineer.Domain.Tests.Baselines;

public class RoadMilesCalculatorTests
{
    private readonly RoadMilesCalculator _sut = new();
    private static OdometerReading R(int m, int d, int miles) => new(TestData.D(2027, m, d), miles);

    [Test]
    public void Uses_the_entrys_own_odometer()
        => Assert.That(_sut.Calculate(new LogEntry(TestData.D(2027, 3, 1), LogOutcome.Done, 10_000), new[] { R(6, 1, 10_500) }), Is.EqualTo(500));

    [Test]
    public void Otherwise_uses_the_latest_reading_on_or_before_the_entry()
        => Assert.That(_sut.Calculate(new LogEntry(TestData.D(2027, 3, 1), LogOutcome.Done),
            new[] { R(2, 1, 9_000), R(3, 1, 9_200), R(6, 1, 10_000) }), Is.EqualTo(800));

    [Test]
    public void Otherwise_uses_the_first_reading_after_the_entry()
        => Assert.That(_sut.Calculate(new LogEntry(TestData.D(2027, 3, 1), LogOutcome.Done),
            new[] { R(4, 1, 9_500), R(6, 1, 10_000) }), Is.EqualTo(500));

    [Test]
    public void No_readings_means_no_road_miles()
        => Assert.That(_sut.Calculate(new LogEntry(TestData.D(2027, 3, 1), LogOutcome.Done), Array.Empty<OdometerReading>()), Is.EqualTo(0));

    [Test]
    public void Never_negative_when_the_baseline_reading_is_above_the_current_one()
        => Assert.That(_sut.Calculate(new LogEntry(TestData.D(2027, 3, 1), LogOutcome.Done, 12_000), new[] { R(6, 1, 11_000) }), Is.EqualTo(0));

    [Test]
    public void Current_reading_is_the_highest_on_the_latest_date()
        => Assert.That(_sut.Calculate(new LogEntry(TestData.D(2027, 3, 1), LogOutcome.Done, 9_000),
            new[] { R(6, 1, 10_000), R(6, 1, 10_100) }), Is.EqualTo(1_100));
}

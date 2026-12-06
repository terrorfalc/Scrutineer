using Scrutineer.Domain.Due;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Limits;
using Scrutineer.Domain.Usage;

namespace Scrutineer.Domain.Tests.Limits;

public class TimeLimitEvaluatorTests
{
    private readonly TimeLimitEvaluator _sut = new();
    private static readonly CarUsage NoUse = new(Array.Empty<Use>(), Array.Empty<OdometerReading>());
    private static LogEntry On(int y, int m, int d) => new(TestData.D(y, m, d), LogOutcome.Done);

    [TestCase(2027, 5, 1, DueStatus.Ok)]
    [TestCase(2027, 5, 20, DueStatus.Due)]
    [TestCase(2027, 6, 1, DueStatus.Due)]
    [TestCase(2027, 6, 2, DueStatus.Overdue)]
    public void Twelve_months_from_1_june(int y, int m, int d, DueStatus expected)
    {
        var result = _sut.Evaluate(new TimeLimit(TimeUnit.Months, 12), On(2026, 6, 1), NoUse, TestData.Context(TestData.D(y, m, d)));
        Assert.That(result.Status, Is.EqualTo(expected));
        Assert.That(result.DueDate, Is.EqualTo(TestData.D(2027, 6, 1)));
    }

    [Test]
    public void One_month_after_31_january_is_28_february()
        => Assert.That(_sut.Evaluate(new TimeLimit(TimeUnit.Months, 1), On(2027, 1, 31), NoUse, TestData.Context(TestData.D(2027, 1, 31))).DueDate, Is.EqualTo(TestData.D(2027, 2, 28)));

    [TestCase(TimeUnit.Days, 30, 2027, 1, 31)]
    [TestCase(TimeUnit.Years, 2, 2029, 1, 1)]
    public void Days_and_years(TimeUnit unit, int amount, int y, int m, int d)
        => Assert.That(_sut.Evaluate(new TimeLimit(unit, amount), On(2027, 1, 1), NoUse, TestData.Context(TestData.D(2027, 1, 1))).DueDate, Is.EqualTo(TestData.D(y, m, d)));

    [Test]
    public void Unknown_unit_throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() => _sut.Evaluate(new TimeLimit((TimeUnit)99, 1), On(2027, 1, 1), NoUse, TestData.Context(TestData.D(2027, 1, 1))));

    [Test]
    public void Wrong_limit_type_throws()
        => Assert.Throws<ArgumentException>(() => _sut.Evaluate(new OutingsLimit(1), On(2027, 1, 1), NoUse, TestData.Context(TestData.D(2027, 1, 1))));

    [Test]
    public void Handles_only_time_limits()
    {
        Assert.That(_sut.Handles(new TimeLimit(TimeUnit.Days, 1)), Is.True);
        Assert.That(_sut.Handles(new OutingsLimit(1)), Is.False);
    }

    [Test]
    public void Life_used_is_the_share_of_the_interval_gone()
    {
        var result = _sut.Evaluate(new TimeLimit(TimeUnit.Days, 100), On(2027, 1, 1), NoUse, TestData.Context(TestData.D(2027, 1, 26)));
        Assert.That(result.LifeUsed, Is.EqualTo(0.25m));
    }
}

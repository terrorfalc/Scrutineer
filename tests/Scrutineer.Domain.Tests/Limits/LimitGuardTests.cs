using Scrutineer.Domain.Limits;

namespace Scrutineer.Domain.Tests.Limits;

public class LimitGuardTests
{
    [TestCase(0)]
    [TestCase(-1)]
    public void Wear_limit_rejects_non_positive_life(int life)
        => Assert.That(() => new WearLimit(new Dictionary<int, decimal> { [1] = life }), Throws.TypeOf<ArgumentOutOfRangeException>());

    [TestCase(0)]
    [TestCase(-1)]
    public void Wear_limit_rejects_non_positive_road_miles_life(int miles)
        => Assert.That(() => new WearLimit(new Dictionary<int, decimal>(), miles), Throws.TypeOf<ArgumentOutOfRangeException>());

    [TestCase(0)]
    [TestCase(-1)]
    public void Outings_limit_rejects_count_below_one(int count)
        => Assert.That(() => new OutingsLimit(count), Throws.TypeOf<ArgumentOutOfRangeException>());

    [TestCase(0)]
    [TestCase(-1)]
    public void Time_limit_rejects_amount_below_one(int amount)
        => Assert.That(() => new TimeLimit(TimeUnit.Months, amount), Throws.TypeOf<ArgumentOutOfRangeException>());
}

using Scrutineer.Domain.Limits;
using Scrutineer.Domain.Usage;
using Scrutineer.Domain.Wear;

namespace Scrutineer.Domain.Tests.Wear;

public class UseTypeLifeResolverTests
{
    private readonly UseTypeLifeResolver _sut = new();

    [Test]
    public void Uses_the_items_own_life_for_the_type()
    {
        var limit = new WearLimit(new Dictionary<int, decimal> { [UseTypeIds.TrackDay] = 3, [TestUseTypes.Sprint] = 10 });
        Assert.That(_sut.LifeFor(limit, TestUseTypes.Sprint, TestData.UseTypes), Is.EqualTo(10m));
    }

    [Test]
    public void Falls_back_to_track_day_life_divided_by_the_types_equivalent()
    {
        var limit = new WearLimit(new Dictionary<int, decimal> { [UseTypeIds.TrackDay] = 3 });
        Assert.That(_sut.LifeFor(limit, TestUseTypes.Sprint, TestData.UseTypes), Is.EqualTo(10m));
    }

    [Test]
    public void Returns_null_when_neither_the_type_nor_track_day_has_a_life()
    {
        var limit = new WearLimit(new Dictionary<int, decimal> { [TestUseTypes.Sprint] = 10 });
        Assert.That(_sut.LifeFor(limit, TestUseTypes.Hillclimb, TestData.UseTypes), Is.Null);
        Assert.That(_sut.LifeFor(limit, UseTypeIds.TrackDay, TestData.UseTypes), Is.Null);
    }
}

using Scrutineer.Domain.Due;
using Scrutineer.Domain.Limits;
using Scrutineer.Domain.Usage;
using Scrutineer.Domain.Wear;

namespace Scrutineer.Domain.Tests.Wear;

public class WearShareCalculatorTests
{
    private readonly WearShareCalculator _sut = new(new UseTypeLifeResolver());
    private static readonly DueContext Ctx = TestData.Context(TestData.D(2027, 6, 1));
    private static Use U(int type, Intensity i = Intensity.Typical) => new(TestData.D(2027, 5, 1), type, i);
    private static WearLimit Life(params (int type, decimal life)[] lives) => new(lives.ToDictionary(x => x.type, x => x.life));

    [Test]
    public void Mixed_use_adds_up()
    {
        var uses = Enumerable.Repeat(U(UseTypeIds.TrackDay), 3).Concat(Enumerable.Repeat(U(TestUseTypes.Sprint), 10)).ToList();
        var used = _sut.Calculate(Life((UseTypeIds.TrackDay, 4), (TestUseTypes.Sprint, 12)), uses, 0, Ctx).Used;
        Assert.That(Math.Round(used, 6), Is.EqualTo(1.583333m));
    }

    [TestCase(Intensity.Light, 0.125)]
    [TestCase(Intensity.Heavy, 0.375)]
    public void Intensity_scales_the_share(Intensity intensity, double expected)
        => Assert.That(_sut.Calculate(Life((UseTypeIds.TrackDay, 4)), new[] { U(UseTypeIds.TrackDay, intensity) }, 0, Ctx).Used, Is.EqualTo((decimal)expected));

    [Test]
    public void Road_miles_use_up_their_share_only_when_a_road_life_is_set()
    {
        Assert.That(_sut.Calculate(new WearLimit(new Dictionary<int, decimal>(), 6_000), Array.Empty<Use>(), 3_000, Ctx).Used, Is.EqualTo(0.5m));
        Assert.That(_sut.Calculate(Life((UseTypeIds.TrackDay, 3)), Array.Empty<Use>(), 3_000, Ctx).Used, Is.EqualTo(0m));
    }

    [Test]
    public void Sprint_falls_back_to_track_day_life_via_its_equivalent()
        => Assert.That(Math.Round(_sut.Calculate(Life((UseTypeIds.TrackDay, 3)), new[] { U(TestUseTypes.Sprint) }, 0, Ctx).Used, 6), Is.EqualTo(0.1m));

    [Test]
    public void A_type_with_no_life_does_not_wear_the_item()
        => Assert.That(_sut.Calculate(Life((TestUseTypes.Sprint, 10)), new[] { U(UseTypeIds.TrackDay) }, 0, Ctx).Used, Is.EqualTo(0m));

    [Test]
    public void Typical_outing_share_is_one_typical_outing_of_the_typical_type_or_null()
    {
        Assert.That(Math.Round(_sut.Calculate(Life((UseTypeIds.TrackDay, 3)), Array.Empty<Use>(), 0, Ctx).TypicalOutingShare!.Value, 6), Is.EqualTo(0.333333m));
        Assert.That(_sut.Calculate(Life((TestUseTypes.Sprint, 10)), Array.Empty<Use>(), 0, Ctx).TypicalOutingShare, Is.Null);
    }
}

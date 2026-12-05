using Scrutineer.Domain.Usage;

namespace Scrutineer.Domain.Tests.Usage;

public class IntensityScaleTests
{
    [TestCase(Intensity.Light, 0.5)]
    [TestCase(Intensity.Typical, 1.0)]
    [TestCase(Intensity.Heavy, 1.5)]
    public void Default_scale_has_the_placeholder_multipliers(Intensity intensity, double expected)
        => Assert.That(IntensityScale.Default.MultiplierFor(intensity), Is.EqualTo((decimal)expected));
}

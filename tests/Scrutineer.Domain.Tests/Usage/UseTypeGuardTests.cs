using Scrutineer.Domain.Usage;

namespace Scrutineer.Domain.Tests.Usage;

public class UseTypeGuardTests
{
    [TestCase(0)]
    [TestCase(-0.5)]
    public void Use_type_rejects_non_positive_equivalent(double equivalent)
        => Assert.That(() => new UseType(1, "Bad", (decimal)equivalent), Throws.TypeOf<ArgumentOutOfRangeException>());

    [TestCase(0, 1, 1)]
    [TestCase(1, -1, 1)]
    [TestCase(1, 1, 0)]
    public void Intensity_scale_rejects_non_positive_multipliers(double light, double typical, double heavy)
        => Assert.That(() => new IntensityScale((decimal)light, (decimal)typical, (decimal)heavy), Throws.TypeOf<ArgumentOutOfRangeException>());
}

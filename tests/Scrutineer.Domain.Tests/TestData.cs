using Scrutineer.Domain.Baselines;
using Scrutineer.Domain.Due;
using Scrutineer.Domain.Limits;
using Scrutineer.Domain.Usage;
using Scrutineer.Domain.Wear;

namespace Scrutineer.Domain.Tests;

internal static class TestData
{
    public static IReadOnlyDictionary<int, UseType> UseTypes { get; } = new Dictionary<int, UseType>
    {
        [UseTypeIds.TrackDay] = new(UseTypeIds.TrackDay, "Track day", 1m),
        [TestUseTypes.Sprint] = new(TestUseTypes.Sprint, "Sprint", 0.3m),
        [TestUseTypes.Hillclimb] = new(TestUseTypes.Hillclimb, "Hillclimb", 0.3m),
        [TestUseTypes.TestDay] = new(TestUseTypes.TestDay, "Test day", 1m),
    };

    public static DateOnly D(int year, int month, int day) => new(year, month, day);

    public static DueContext Context(DateOnly today, int typical = UseTypeIds.TrackDay)
        => new(today, UseTypes, IntensityScale.Default, typical);

    public static ServiceItemEvaluator Evaluator()
        => new(
            new ILimitEvaluator[]
            {
                new WearLimitEvaluator(new WearShareCalculator(new UseTypeLifeResolver()), new RoadMilesCalculator()),
                new OutingsLimitEvaluator(),
                new TimeLimitEvaluator(),
            },
            new BaselineSelector());
}

using Scrutineer.Domain.Due;
using Scrutineer.Domain.Usage;

namespace Scrutineer.Domain.Tests;

internal static class TestData
{
    public static IReadOnlyDictionary<int, UseType> UseTypes { get; } = new Dictionary<int, UseType>
    {
        [UseTypeIds.TrackDay] = new(UseTypeIds.TrackDay, "Track day", 1m),
        [UseTypeIds.Sprint] = new(UseTypeIds.Sprint, "Sprint", 0.3m),
        [UseTypeIds.Hillclimb] = new(UseTypeIds.Hillclimb, "Hillclimb", 0.3m),
        [UseTypeIds.TestDay] = new(UseTypeIds.TestDay, "Test day", 1m),
    };

    public static DateOnly D(int year, int month, int day) => new(year, month, day);

    public static DueContext Context(DateOnly today, int typical = UseTypeIds.TrackDay)
        => new(today, UseTypes, IntensityScale.Default, typical);
}

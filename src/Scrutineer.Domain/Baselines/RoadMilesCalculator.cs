using Scrutineer.Domain.Items;
using Scrutineer.Domain.Usage;

namespace Scrutineer.Domain.Baselines;

public sealed class RoadMilesCalculator
{
    public int Calculate(LogEntry baseline, IReadOnlyList<OdometerReading> readings)
    {
        var ascending = readings.OrderBy(r => r.Date).ThenBy(r => r.Miles).ToList();

        var current = ascending.Count > 0 ? ascending[^1].Miles : (int?)null;
        var atBaseline = baseline.Odometer
            ?? ascending.LastOrDefault(r => r.Date <= baseline.Date)?.Miles
            ?? ascending.FirstOrDefault(r => r.Date > baseline.Date)?.Miles;

        return current is null || atBaseline is null
            ? 0
            : Math.Max(0, current.Value - atBaseline.Value);
    }
}

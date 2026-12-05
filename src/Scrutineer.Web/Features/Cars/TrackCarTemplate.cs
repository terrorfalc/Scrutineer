using Scrutineer.Domain.Items;
using Scrutineer.Domain.Limits;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data.Records;

namespace Scrutineer.Web.Features.Cars;

/// <summary>The draft starting set of service items for a new track car. The owner reviews these values before release.</summary>
public static class TrackCarTemplate
{
    public static List<ServiceItemRecord> CreateItems()
    {
        var items = new List<ServiceItemRecord>
        {
            Item("Brake fluid", ItemKind.Service,
                Wear(trackDays: 3, sprints: 10), Time(TimeUnit.Months, 12)),
            Item("Brake pads (front)", ItemKind.InspectAndReplace,
                Outings(1), Wear(trackDays: 4, roadMiles: 20_000, guideOnly: true)),
            Item("Brake pads (rear)", ItemKind.InspectAndReplace,
                Outings(1), Wear(trackDays: 8, roadMiles: 30_000, guideOnly: true)),
            Item("Tyres", ItemKind.InspectAndReplace,
                Outings(1), Wear(trackDays: 5, roadMiles: 10_000, guideOnly: true), Time(TimeUnit.Years, 5)),
            Item("Engine oil and filter", ItemKind.Service,
                Wear(trackDays: 4, roadMiles: 6_000), Time(TimeUnit.Months, 12)),
            Item("Gearbox oil", ItemKind.Service,
                Wear(trackDays: 10, roadMiles: 20_000), Time(TimeUnit.Years, 2)),
            Item("Wheel nut torque check", ItemKind.Service, Outings(1)),
            Item("Alignment check", ItemKind.Service,
                Wear(trackDays: 6), Time(TimeUnit.Months, 12)),
            Item("Harness and seat check", ItemKind.InspectAndReplace,
                Outings(1), Time(TimeUnit.Years, 5)),
            Item("Battery and kill switch", ItemKind.Service, Time(TimeUnit.Months, 6)),
            Item("Fire extinguisher service", ItemKind.Service, Time(TimeUnit.Years, 2)),
        };

        for (var i = 0; i < items.Count; i++)
            items[i].SortOrder = i;

        return items;
    }

    private static ServiceItemRecord Item(string name, ItemKind kind, params LimitRecord[] limits)
        => new() { Name = name, Kind = kind, Limits = [.. limits] };

    private static WearLimitRecord Wear(decimal trackDays, decimal? sprints = null, int? roadMiles = null, bool guideOnly = false)
    {
        var wear = new WearLimitRecord
        {
            RoadMilesLife = roadMiles,
            GuideOnly = guideOnly,
            Lives = [new WearLifeRecord { UseTypeId = UseTypeIds.TrackDay, Life = trackDays }],
        };
        if (sprints is { } s)
            wear.Lives.Add(new WearLifeRecord { UseTypeId = UseTypeIds.Sprint, Life = s });
        return wear;
    }

    private static OutingsLimitRecord Outings(int count) => new() { Count = count };

    private static TimeLimitRecord Time(TimeUnit unit, int amount) => new() { Unit = unit, Amount = amount };
}

using Scrutineer.Domain.Items;
using Scrutineer.Domain.Limits;
using Scrutineer.Web.Data.Records;

namespace Scrutineer.Web.Features.Items;

/// <summary>An item's name and how long it lasts, in the owner's terms. An item has at most one limit of each kind.</summary>
public sealed class ItemForm
{
    public string Name { get; set; } = "";
    public ItemKind Kind { get; set; }

    // The form mapper assigns null when nothing was posted for these, so the setters keep them empty instead.
    private Dictionary<int, decimal?> _wearLife = [];
    private List<int> _outingsUseTypeIds = [];

    public Dictionary<int, decimal?> WearLife { get => _wearLife; set => _wearLife = value ?? []; }
    public int? RoadMilesLife { get; set; }
    public bool WearGuideOnly { get; set; }
    public int? OutingsCount { get; set; }
    public List<int> OutingsUseTypeIds { get => _outingsUseTypeIds; set => _outingsUseTypeIds = value ?? []; }
    public int? TimeAmount { get; set; }
    public TimeUnit TimeUnit { get; set; } = TimeUnit.Months;

    /// <summary>The item must be loaded with its limits (and the wear lives).</summary>
    public static ItemForm FromRecord(ServiceItemRecord item)
    {
        var form = new ItemForm { Name = item.Name, Kind = item.Kind };

        if (item.Limits.OfType<WearLimitRecord>().FirstOrDefault() is { } wear)
        {
            foreach (var life in wear.Lives)
                form.WearLife[life.UseTypeId] = life.Life;
            form.RoadMilesLife = wear.RoadMilesLife;
            form.WearGuideOnly = wear.GuideOnly;
        }

        if (item.Limits.OfType<OutingsLimitRecord>().FirstOrDefault() is { } outings)
        {
            form.OutingsCount = outings.Count;
            form.OutingsUseTypeIds = [.. outings.UseTypeIds];
        }

        if (item.Limits.OfType<TimeLimitRecord>().FirstOrDefault() is { } time)
        {
            form.TimeAmount = time.Amount;
            form.TimeUnit = time.Unit;
        }

        return form;
    }
}

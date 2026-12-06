using Scrutineer.Web.Data.Records;

namespace Scrutineer.Web.Features.Items;

public sealed record ItemLimitsResult(IReadOnlyList<LimitRecord> Limits, IReadOnlyDictionary<string, string> Errors);

/// <summary>Validates an item form and builds new, unsaved limit records from it.</summary>
public sealed class BuildItemLimits
{
    private const int MaxNameLength = 80;
    private const decimal MaxLife = 1000;
    private const int MaxRoadMiles = 500_000;
    private const int MaxCount = 1000;

    public ItemLimitsResult Execute(ItemForm form, IReadOnlyCollection<int> knownUseTypeIds)
    {
        var errors = new Dictionary<string, string>();
        var limits = new List<LimitRecord>();

        var name = form.Name?.Trim() ?? "";
        if (name.Length is 0 or > MaxNameLength)
            errors["Name"] = "Give the item a name.";

        if (!Enum.IsDefined(form.Kind))
            errors["Kind"] = "Choose Service or Inspect and replace.";

        if (!Enum.IsDefined(form.TimeUnit))
            errors["TimeUnit"] = "Choose days, months or years.";

        var lives = new List<WearLifeRecord>();
        foreach (var (useTypeId, life) in form.WearLife.OrderBy(p => p.Key))
        {
            if (life is not { } value)
                continue;
            if (value <= 0 || value > MaxLife || !knownUseTypeIds.Contains(useTypeId))
                errors[$"WearLife[{useTypeId}]"] = "Enter a number of outings above 0, or leave it blank.";
            else
                lives.Add(new WearLifeRecord { UseTypeId = useTypeId, Life = value });
        }

        if (form.RoadMilesLife is { } miles && (miles < 1 || miles > MaxRoadMiles))
            errors["RoadMilesLife"] = "Enter road miles above 0, or leave it blank.";

        if (form.OutingsCount is { } count && (count < 1 || count > MaxCount))
            errors["OutingsCount"] = "Enter how many outings, 1 or more, or leave it blank.";

        var outingsUseTypeIds = form.OutingsUseTypeIds.Distinct().ToList();
        if (outingsUseTypeIds.Any(id => !knownUseTypeIds.Contains(id)))
            errors["OutingsUseTypeIds"] = "Choose outing types from the list.";

        if (form.TimeAmount is { } amount && (amount < 1 || amount > MaxCount))
            errors["TimeAmount"] = "Enter how many days, months or years, 1 or more, or leave it blank.";

        if (lives.Count > 0 || form.RoadMilesLife is not null)
            limits.Add(new WearLimitRecord
            {
                RoadMilesLife = form.RoadMilesLife,
                GuideOnly = form.WearGuideOnly,
                Lives = lives,
            });

        if (form.OutingsCount is { } outings)
            limits.Add(new OutingsLimitRecord { Count = outings, UseTypeIds = outingsUseTypeIds });

        if (form.TimeAmount is { } time)
            limits.Add(new TimeLimitRecord { Unit = form.TimeUnit, Amount = time });

        var limitFieldInvalid = errors.Keys.Any(k => k != "Name");
        if (!limitFieldInvalid && limits.Count == 0)
            errors[""] = "Say how long this item lasts: outings, road miles or time.";
        else if (!limitFieldInvalid && limits.All(l => l.GuideOnly))
            errors[""] = "A rough guide alone never makes the item due. Add a number of outings or a time as well, or untick \"a rough guide only\".";

        return new ItemLimitsResult(limits, errors);
    }
}

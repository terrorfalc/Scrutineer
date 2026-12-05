using Scrutineer.Domain.Due;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Limits;

namespace Scrutineer.Web.Features.Checklist;

public sealed record LatestOuting(DateOnly Date, string UseTypeName, string? Venue);

public sealed record ItemWording(string Headline, string? Note);

public sealed class DescribeChecklistItem(DescribeLimit describeLimit)
{
    public ItemWording Execute(ItemKind kind, ServiceItemResult result, LatestOuting? latest, WordingContext context)
        => new(Headline(kind, result, latest, context), Note(result, context));

    private string Headline(ItemKind kind, ServiceItemResult result, LatestOuting? latest, WordingContext context)
    {
        var deciding = DecidingLimit(result);

        if (kind == ItemKind.InspectAndReplace
            && deciding is { Limit: OutingsLimit, Status: DueStatus.Due or DueStatus.Overdue })
            return latest is null ? "check before next use" : $"check after {latest.Venue ?? latest.UseTypeName}";

        if (result.Status == DueStatus.NeedsStartingPoint)
            return "when was this last done?";

        return deciding is null ? "" : describeLimit.Execute(deciding, context);
    }

    private string? Note(ServiceItemResult result, WordingContext context)
    {
        var guide = result.Limits.FirstOrDefault(l => l.Limit is WearLimit { GuideOnly: true } && l.Status != DueStatus.NeedsStartingPoint);
        return guide is null ? null : describeLimit.Execute(guide, context);
    }

    /// <summary>Worst-status non-guide limit (earliest wins ties), else the first limit.</summary>
    private static LimitResult? DecidingLimit(ServiceItemResult result)
    {
        LimitResult? worst = null;
        foreach (var limit in result.Limits.Where(l => !l.Limit.GuideOnly))
            if (worst is null || limit.Status > worst.Status) worst = limit;

        return worst ?? result.Limits.FirstOrDefault();
    }
}

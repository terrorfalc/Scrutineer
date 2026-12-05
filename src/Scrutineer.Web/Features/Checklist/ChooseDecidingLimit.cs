using Scrutineer.Domain.Due;

namespace Scrutineer.Web.Features.Checklist;

public static class ChooseDecidingLimit
{
    /// <summary>Worst-status non-guide limit (earliest wins ties), else the first limit.</summary>
    public static LimitResult? Execute(ServiceItemResult result)
    {
        LimitResult? worst = null;
        foreach (var limit in result.Limits.Where(l => !l.Limit.GuideOnly))
            if (worst is null || limit.Status > worst.Status) worst = limit;

        return worst ?? result.Limits.FirstOrDefault();
    }
}

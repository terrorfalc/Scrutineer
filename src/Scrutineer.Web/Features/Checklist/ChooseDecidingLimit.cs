using Scrutineer.Domain.Due;

namespace Scrutineer.Web.Features.Checklist;

public static class ChooseDecidingLimit
{
    /// <summary>
    /// Worst-status non-guide limit; among equals the one closest to running out (most life used); then the earliest.
    /// With no non-guide limit, the first limit.
    /// </summary>
    public static LimitResult? Execute(ServiceItemResult result)
    {
        LimitResult? worst = null;
        foreach (var limit in result.Limits.Where(l => !l.Limit.GuideOnly))
            if (worst is null || IsWorse(limit, worst)) worst = limit;

        return worst ?? result.Limits.FirstOrDefault();
    }

    private static bool IsWorse(LimitResult candidate, LimitResult current)
        => candidate.Status != current.Status
            ? candidate.Status > current.Status
            : (candidate.LifeUsed ?? decimal.MinValue) > (current.LifeUsed ?? decimal.MinValue);
}

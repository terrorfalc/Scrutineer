using Scrutineer.Domain.Due;
using Scrutineer.Domain.Limits;

namespace Scrutineer.Web.Features.Items;

public static class DescribeLimitLine
{
    /// <summary>The item-detail line for a limit: its kind heading, the given wording, life used, and the working behind it.</summary>
    public static LimitLine Execute(LimitResult result, string description, bool deciding, IReadOnlyList<string> working)
        => new(KindText(result.Limit), result.Status, description, result.Limit.GuideOnly, PercentUsed(result), deciding, working);

    private static int? PercentUsed(LimitResult result)
        => result.LifeUsed is { } used
            ? (int)Math.Round(used * 100, MidpointRounding.AwayFromZero)
            : null;

    private static string KindText(Limit limit) => limit switch
    {
        WearLimit => "Wear",
        OutingsLimit => "Outings",
        _ => "Time",
    };
}

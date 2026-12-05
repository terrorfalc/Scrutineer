using Scrutineer.Domain.Due;
using Scrutineer.Domain.Limits;

namespace Scrutineer.Web.Features.Items;

public static class DescribeLimitLine
{
    /// <summary>The item-detail line for a limit: its kind heading, the given wording, and the wear percentage (wear limits only).</summary>
    public static LimitLine Execute(LimitResult result, string description)
        => new(KindText(result.Limit), description, result.Limit.GuideOnly, PercentUsed(result));

    private static int? PercentUsed(LimitResult result)
        => result.Limit is WearLimit && result.WearUsed is { } used
            ? (int)Math.Round(used * 100, MidpointRounding.AwayFromZero)
            : null;

    private static string KindText(Limit limit) => limit switch
    {
        WearLimit => "Wear",
        OutingsLimit => "Outings",
        _ => "Time",
    };
}

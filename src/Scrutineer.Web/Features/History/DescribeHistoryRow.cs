using Scrutineer.Domain.Items;
using Scrutineer.Domain.Usage;

namespace Scrutineer.Web.Features.History;

/// <summary>The owner-facing one-line summaries shown in the history list.</summary>
public static class DescribeHistoryRow
{
    public static string Execute(string useType, string? venue, Intensity intensity)
    {
        var how = intensity.ToString().ToLowerInvariant();
        return venue is null ? $"{useType}, {how}" : $"{useType} at {venue}, {how}";
    }

    public static string Execute(string itemName, LogOutcome outcome) => outcome switch
    {
        LogOutcome.Done => $"{itemName}: done",
        LogOutcome.Checked => $"{itemName}: checked, fine",
        _ => $"{itemName}: replaced",
    };
}

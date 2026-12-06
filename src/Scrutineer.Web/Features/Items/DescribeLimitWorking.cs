using System.Globalization;
using Scrutineer.Domain.Due;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Limits;
using Scrutineer.Web.Features.Checklist;

namespace Scrutineer.Web.Features.Items;

/// <summary>The "how this is worked out" lines for one limit: what it counts from, its life, and how much is used.</summary>
public static class DescribeLimitWorking
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-GB");

    public static IReadOnlyList<string> Execute(LimitResult result, WordingContext context)
    {
        if (result.Since is not { } since)
            return ["No starting point yet, so nothing is counted"];

        var from = result.SinceAdded ? "when it was added" : OutcomeText(since.Outcome);
        var lines = new List<string> { $"Counted from {since.Date.ToString("d MMM yyyy", Culture)} ({from})" };
        switch (result.Limit)
        {
            case WearLimit wear:
                lines.Add($"Lasts {JoinOr(WearLives(wear, context))}");
                lines.Add($"{Percent(result.LifeUsed)}% used so far");
                if (result.TypicalOutingShare is { } share && context.Names.TryGetValue(context.TypicalUseTypeId, out var typical))
                    lines.Add($"One typical {typical.Singular} uses about {Percent(share)}%");
                break;
            case OutingsLimit outings:
                var names = SingleTypeNames(outings, context);
                lines.Add(outings.Count == 1
                    ? $"Check after every {names?.Singular ?? "outing"}"
                    : $"Every {outings.Count} {names?.Plural ?? "outings"}");
                var counted = (int)Math.Round((result.LifeUsed ?? 0m) * outings.Count);
                lines.Add($"{counted} {(counted == 1 ? names?.Singular ?? "outing" : names?.Plural ?? "outings")} since");
                break;
            case TimeLimit time:
                lines.Add(result.DueDate is { } due
                    ? $"{Every(time)}, so due {due.ToString("d MMM yyyy", Culture)}"
                    : Every(time));
                lines.Add($"{Percent(result.LifeUsed)}% used so far");
                break;
        }

        if (result.Limit.GuideOnly)
            lines.Add("A rough guide only: it never makes the item due");

        return lines;
    }

    private static IEnumerable<string> WearLives(WearLimit wear, WordingContext context)
    {
        foreach (var (useTypeId, life) in wear.LifeByUseType.OrderBy(p => p.Key))
            if (context.Names.TryGetValue(useTypeId, out var names))
                yield return $"{life.ToString("0.###", Culture)} {(life == 1 ? names.Singular : names.Plural)}";

        if (wear.RoadMilesLife is { } miles)
            yield return $"{miles.ToString("N0", Culture)} road miles";
    }

    private static string JoinOr(IEnumerable<string> parts)
    {
        var list = parts.ToList();
        return list.Count <= 1 ? string.Concat(list) : $"{string.Join(", ", list[..^1])} or {list[^1]}";
    }

    private static string Every(TimeLimit time)
    {
        var unit = time.Unit.ToString().ToLowerInvariant();
        return time.Amount == 1 ? $"Every {unit.TrimEnd('s')}" : $"Every {time.Amount} {unit}";
    }

    private static UseTypeNames? SingleTypeNames(OutingsLimit limit, WordingContext context)
        => limit.UseTypeIds is { Count: 1 } ids && context.Names.TryGetValue(ids.Single(), out var names) ? names : null;

    private static int Percent(decimal? share) => (int)Math.Round((share ?? 0m) * 100, MidpointRounding.AwayFromZero);

    private static string OutcomeText(LogOutcome outcome) => outcome switch
    {
        LogOutcome.Done => "done",
        LogOutcome.Checked => "checked",
        _ => "replaced",
    };
}

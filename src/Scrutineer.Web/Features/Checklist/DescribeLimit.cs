using System.Globalization;
using Scrutineer.Domain.Due;
using Scrutineer.Domain.Limits;

namespace Scrutineer.Web.Features.Checklist;

public sealed class DescribeLimit
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-GB");
    private const int MaxDayPhrase = 31;
    private const int MonthsBeforeYears = 24;

    public string Execute(LimitResult result, WordingContext context)
    {
        if (result.Status == DueStatus.NeedsStartingPoint)
            return "not done yet";

        return result.Limit switch
        {
            WearLimit wear => DescribeWear(wear, result, context),
            OutingsLimit outings => DescribeOutings(outings, result, context),
            TimeLimit => DescribeTime(result, context),
            _ => throw new ArgumentException("Unknown limit type.", nameof(result)),
        };
    }

    private static string DescribeWear(WearLimit wear, LimitResult result, WordingContext context)
    {
        if (RecognisePastGuideLife.Execute(result))
            return "past its usual life, check closely";

        if (result.Status == DueStatus.Overdue)
            return DescribeWearOver(wear, result, context);

        var estimate = wear.GuideOnly ? "roughly" : "about";

        if (result.TypicalOutingsLeft is { } left)
            return wear.GuideOnly && left < 1 ? "nearly at its usual life" : OutingsLeft(estimate, left, context.Names[context.TypicalUseTypeId]);

        var used = result.WearUsed ?? 0m;
        if (wear.RoadMilesLife is { } roadLife)
        {
            var miles = Math.Floor(Math.Max(0m, 1m - used) * roadLife);
            return $"{estimate} {miles.ToString("N0", Culture)} road miles left";
        }

        // No typical share to count in: say how many outings of the first listed type are left, never a percentage.
        var listed = wear.LifeByUseType.OrderBy(p => p.Key).FirstOrDefault(p => context.Names.ContainsKey(p.Key));
        return listed.Value > 0
            ? OutingsLeft(estimate, (1m - used) * listed.Value, context.Names[listed.Key])
            : "";
    }

    // How far past its life a (counted) wear limit is, in the same terms as what's left.
    private static string DescribeWearOver(WearLimit wear, LimitResult result, WordingContext context)
    {
        var over = (result.WearUsed ?? 1m) - 1m;
        if (result.TypicalOutingsLeft is { } left)
            return OutingsOver(-left, context.Names[context.TypicalUseTypeId]);
        if (wear.RoadMilesLife is { } roadLife)
            return $"about {Math.Floor(over * roadLife).ToString("N0", Culture)} road miles over";

        var listed = wear.LifeByUseType.OrderBy(p => p.Key).FirstOrDefault(p => context.Names.ContainsKey(p.Key));
        return listed.Value > 0 ? OutingsOver(over * listed.Value, context.Names[listed.Key]) : "overdue";
    }

    private static string OutingsOver(decimal over, UseTypeNames names)
    {
        var whole = (int)Math.Floor(over);
        return whole < 1
            ? $"just past its life (under 1 {names.Singular} over)"
            : $"about {whole} {(whole == 1 ? names.Singular : names.Plural)} over";
    }

    private static string OutingsLeft(string estimate, decimal left, UseTypeNames names)
    {
        var whole = (int)Math.Max(0, Math.Floor(left));
        return whole < 1
            ? $"less than 1 {names.Singular} left"
            : $"{estimate} {whole} {(whole == 1 ? names.Singular : names.Plural)} left";
    }

    private static string DescribeOutings(OutingsLimit limit, LimitResult result, WordingContext context)
    {
        var names = SingleTypeNames(limit, context);
        if (result.Status == DueStatus.Overdue)
        {
            var over = (int)Math.Round((result.LifeUsed ?? 0m) * limit.Count) - limit.Count;
            return over < 1 ? "overdue" : $"{over} {(over == 1 ? names?.Singular ?? "outing" : names?.Plural ?? "outings")} over";
        }
        if (result.Status == DueStatus.Due) return "do before next use";

        if (limit.Count == 1)
            return $"after every {names?.Singular ?? "outing"}";

        var left = result.OutingsLeft ?? 0;
        var noun = left == 1 ? names?.Singular ?? "outing" : names?.Plural ?? "outings";
        return $"{left} more {noun}";
    }

    private static UseTypeNames? SingleTypeNames(OutingsLimit limit, WordingContext context)
        => limit.UseTypeIds is { Count: 1 } ids && context.Names.TryGetValue(ids.Single(), out var names) ? names : null;

    private static string DescribeTime(LimitResult result, WordingContext context)
    {
        if (result.DueDate is not { } due) return "";
        if (result.Status == DueStatus.Overdue)
            return $"was due {due.ToString("d MMM yyyy", Culture)}";

        var days = due.DayNumber - context.Today.DayNumber;
        if (days <= 0) return "due today";
        if (days == 1) return "due tomorrow";
        if (days <= MaxDayPhrase) return $"due in {days} days";

        var months = WholeMonths(context.Today, due);
        if (months >= MonthsBeforeYears) return $"due in {months / 12} years";
        return months == 1 ? "due in 1 month" : $"due in {months} months";
    }

    private static int WholeMonths(DateOnly from, DateOnly to)
    {
        var months = (to.Year - from.Year) * 12 + to.Month - from.Month;
        while (months > 0 && from.AddMonths(months) > to) months--;
        return months;
    }
}

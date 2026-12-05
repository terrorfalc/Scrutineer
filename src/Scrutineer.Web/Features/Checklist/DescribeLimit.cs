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
        if (result.Status == DueStatus.Overdue && !wear.GuideOnly)
            return "overdue";

        var estimate = wear.GuideOnly ? "roughly" : "about";

        if (result.TypicalOutingsLeft is { } left)
            return OutingsLeft(estimate, left, context.Names[context.TypicalUseTypeId]);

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

    private static string OutingsLeft(string estimate, decimal left, UseTypeNames names)
    {
        var whole = (int)Math.Max(0, Math.Floor(left));
        return whole < 1
            ? $"less than 1 {names.Singular} left"
            : $"{estimate} {whole} {(whole == 1 ? names.Singular : names.Plural)} left";
    }

    private static string DescribeOutings(OutingsLimit limit, LimitResult result, WordingContext context)
    {
        if (result.Status == DueStatus.Overdue) return "overdue";
        if (result.Status == DueStatus.Due) return "do before next use";

        var names = SingleTypeNames(limit, context);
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
            return $"overdue since {due.ToString("d MMM yyyy", Culture)}";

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

using Scrutineer.Domain.Due;
using Scrutineer.Domain.Items;

namespace Scrutineer.Domain.Limits;

public sealed class TimeLimitEvaluator : ILimitEvaluator
{
    public bool Handles(Limit limit) => limit is TimeLimit;

    public LimitResult Evaluate(Limit limit, LogEntry baseline, CarUsage usage, DueContext context)
    {
        if (limit is not TimeLimit time)
            throw new ArgumentException("Not a time limit.", nameof(limit));

        var dueDate = time.Unit switch
        {
            TimeUnit.Days => baseline.Date.AddDays(time.Amount),
            TimeUnit.Months => baseline.Date.AddMonths(time.Amount),
            TimeUnit.Years => baseline.Date.AddYears(time.Amount),
            _ => throw new ArgumentOutOfRangeException(nameof(limit), time.Unit, "Unknown time unit."),
        };

        var status = dueDate < context.Today ? DueStatus.Overdue
            : dueDate <= context.Today.AddDays(context.DueSoonDays) ? DueStatus.Due
            : DueStatus.Ok;

        var interval = dueDate.DayNumber - baseline.Date.DayNumber;
        var elapsed = context.Today.DayNumber - baseline.Date.DayNumber;
        return new LimitResult(limit, status, DueDate: dueDate, LifeUsed: interval > 0 ? (decimal)elapsed / interval : 1m);
    }
}

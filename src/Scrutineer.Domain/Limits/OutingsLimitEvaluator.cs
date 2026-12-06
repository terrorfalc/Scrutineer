using Scrutineer.Domain.Due;
using Scrutineer.Domain.Items;

namespace Scrutineer.Domain.Limits;

public sealed class OutingsLimitEvaluator : ILimitEvaluator
{
    public bool Handles(Limit limit) => limit is OutingsLimit;

    public LimitResult Evaluate(Limit limit, LogEntry baseline, CarUsage usage, DueContext context)
    {
        if (limit is not OutingsLimit outings)
            throw new ArgumentException("Not an outings limit.", nameof(limit));

        var count = usage.Uses.Count(u => baseline.Precedes(u)
            && (outings.UseTypeIds is null || outings.UseTypeIds.Contains(u.UseTypeId)));

        var status = count > outings.Count ? DueStatus.Overdue
            : count >= outings.Count ? DueStatus.Due
            : DueStatus.Ok;

        return new LimitResult(limit, status, OutingsLeft: Math.Max(0, outings.Count - count), LifeUsed: (decimal)count / outings.Count);
    }
}

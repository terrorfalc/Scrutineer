using Scrutineer.Domain.Baselines;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Limits;

namespace Scrutineer.Domain.Due;

public sealed class ServiceItemEvaluator(IEnumerable<ILimitEvaluator> evaluators, BaselineSelector baselines)
{
    public ServiceItemResult Evaluate(ServiceItem item, CarUsage usage, DueContext context)
    {
        var results = item.Limits.Select(limit => EvaluateLimit(item, limit, usage, context)).ToList();

        var status = results
            .Where(r => !r.Limit.GuideOnly)
            .Select(r => r.Status)
            .DefaultIfEmpty(DueStatus.Ok)
            .Max();

        return new ServiceItemResult(status, results);
    }

    private LimitResult EvaluateLimit(ServiceItem item, Limit limit, CarUsage usage, DueContext context)
    {
        var baseline = baselines.Select(item.Kind, limit, item.Entries);
        if (baseline is null)
            return new LimitResult(limit, DueStatus.NeedsStartingPoint);

        var evaluator = evaluators.FirstOrDefault(e => e.Handles(limit))
            ?? throw new InvalidOperationException($"No evaluator handles limit type {limit.GetType().Name}.");
        return evaluator.Evaluate(limit, baseline, usage, context) with { Since = baseline };
    }
}

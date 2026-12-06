using Scrutineer.Domain.Baselines;
using Scrutineer.Domain.Due;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Wear;

namespace Scrutineer.Domain.Limits;

public sealed class WearLimitEvaluator(WearShareCalculator wearShare, RoadMilesCalculator roadMiles) : ILimitEvaluator
{
    private const int ComparisonDecimals = 6;

    public bool Handles(Limit limit) => limit is WearLimit;

    public LimitResult Evaluate(Limit limit, LogEntry baseline, CarUsage usage, DueContext context)
    {
        if (limit is not WearLimit wear)
            throw new ArgumentException("Not a wear limit.", nameof(limit));

        var usesSinceBaseline = usage.Uses.Where(baseline.Precedes).ToList();
        var share = wearShare.Calculate(wear, usesSinceBaseline, roadMiles.Calculate(baseline, usage.Readings), context);

        var remaining = Math.Round(1m - share.Used, ComparisonDecimals);
        var typicalShare = share.TypicalOutingShare is { } s ? Math.Round(s, ComparisonDecimals) : (decimal?)null;

        var status = remaining < 0 ? DueStatus.Overdue
            : (typicalShare is { } t ? remaining < t : remaining <= 0) ? DueStatus.Due
            : DueStatus.Ok;

        decimal? typicalLeft = share.TypicalOutingShare is > 0 ? Math.Round((1m - share.Used) / share.TypicalOutingShare.Value, ComparisonDecimals) : null;
        return new LimitResult(limit, status, share.Used, typicalLeft, LifeUsed: share.Used, TypicalOutingShare: share.TypicalOutingShare);
    }
}

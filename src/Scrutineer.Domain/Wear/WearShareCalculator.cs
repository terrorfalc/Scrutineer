using Scrutineer.Domain.Due;
using Scrutineer.Domain.Limits;
using Scrutineer.Domain.Usage;

namespace Scrutineer.Domain.Wear;

public sealed class WearShareCalculator(UseTypeLifeResolver lifeResolver)
{
    public WearShare Calculate(WearLimit limit, IReadOnlyList<Use> usesSinceBaseline, int roadMilesSinceBaseline, DueContext context)
    {
        var used = 0m;
        foreach (var use in usesSinceBaseline)
        {
            var life = lifeResolver.LifeFor(limit, use.UseTypeId, context.UseTypes);
            if (life is not null)
                used += context.Intensity.MultiplierFor(use.Intensity) / life.Value;
        }

        if (limit.RoadMilesLife is { } roadLife)
            used += (decimal)roadMilesSinceBaseline / roadLife;

        var typicalLife = lifeResolver.LifeFor(limit, context.TypicalUseTypeId, context.UseTypes);
        decimal? typicalShare = typicalLife is null ? null : context.Intensity.Typical / typicalLife.Value;

        return new WearShare(used, typicalShare);
    }
}

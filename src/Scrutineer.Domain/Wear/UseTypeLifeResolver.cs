using Scrutineer.Domain.Limits;
using Scrutineer.Domain.Usage;

namespace Scrutineer.Domain.Wear;

public sealed class UseTypeLifeResolver
{
    public decimal? LifeFor(WearLimit limit, int useTypeId, IReadOnlyDictionary<int, UseType> useTypes)
    {
        if (limit.LifeByUseType.TryGetValue(useTypeId, out var own))
            return own;

        if (limit.LifeByUseType.TryGetValue(UseTypeIds.TrackDay, out var trackDayLife)
            && useTypes.TryGetValue(useTypeId, out var useType))
            return trackDayLife / useType.TrackDayEquivalent;

        return null;
    }
}

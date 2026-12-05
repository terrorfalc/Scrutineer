using Scrutineer.Domain.Usage;

namespace Scrutineer.Domain.Due;

public sealed class TypicalUseTypeSelector
{
    public int Select(IReadOnlyList<Use> uses, DateOnly today)
    {
        var cutoff = today.AddMonths(-12);

        return uses
            .Where(u => u.Date > cutoff)
            .GroupBy(u => u.UseTypeId)
            .OrderByDescending(g => g.Count())
            .ThenByDescending(g => g.Max(u => u.Date))
            .Select(g => (int?)g.Key)
            .FirstOrDefault() ?? UseTypeIds.TrackDay;
    }
}

using Microsoft.Extensions.Options;
using Scrutineer.Domain.Due;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data;
using Scrutineer.Web.Data.Records;

namespace Scrutineer.Web.Features.Shared;

public sealed class BuildDueContext(Clock clock, TypicalUseTypeSelector typical, IOptions<DueOptions> options)
{
    public DueContext Execute(IReadOnlyCollection<UseTypeRecord> useTypes, IReadOnlyList<Use> uses)
    {
        var due = options.Value;
        var today = clock.Today();

        return new DueContext(
            today,
            useTypes.Select(t => t.ToDomain()).ToDictionary(t => t.Id),
            new IntensityScale(due.IntensityLight, due.IntensityTypical, due.IntensityHeavy),
            typical.Select(uses, today),
            due.DueSoonDays);
    }
}

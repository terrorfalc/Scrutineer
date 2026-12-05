using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Features.Checklist;

/// <summary>Lowercase owner-facing names for a use type, e.g. ("track day", "track days").</summary>
public sealed record UseTypeNames(string Singular, string Plural);

public sealed record WordingContext(DateOnly Today, int TypicalUseTypeId, IReadOnlyDictionary<int, UseTypeNames> Names)
{
    public static WordingContext From(CarEvaluation evaluation, IReadOnlyCollection<UseTypeRecord> useTypes)
        => new(
            evaluation.Context.Today,
            evaluation.Context.TypicalUseTypeId,
            useTypes.ToDictionary(t => t.Id, t => new UseTypeNames(t.Name.ToLowerInvariant(), t.PluralName.ToLowerInvariant())));
}

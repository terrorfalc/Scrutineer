using Scrutineer.Domain.Usage;

namespace Scrutineer.Domain.Due;

public sealed record DueContext(
    DateOnly Today,
    IReadOnlyDictionary<int, UseType> UseTypes,
    IntensityScale Intensity,
    int TypicalUseTypeId,
    int DueSoonDays = 14);

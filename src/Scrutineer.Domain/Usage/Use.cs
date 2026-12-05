namespace Scrutineer.Domain.Usage;

public sealed record Use(DateOnly Date, int UseTypeId, Intensity Intensity, long? Sequence = null);

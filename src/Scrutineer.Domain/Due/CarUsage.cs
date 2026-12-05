using Scrutineer.Domain.Usage;

namespace Scrutineer.Domain.Due;

public sealed record CarUsage(IReadOnlyList<Use> Uses, IReadOnlyList<OdometerReading> Readings);

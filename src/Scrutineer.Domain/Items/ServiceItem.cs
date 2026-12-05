using Scrutineer.Domain.Limits;

namespace Scrutineer.Domain.Items;

public sealed record ServiceItem(ItemKind Kind, IReadOnlyList<Limit> Limits, IReadOnlyList<LogEntry> Entries);

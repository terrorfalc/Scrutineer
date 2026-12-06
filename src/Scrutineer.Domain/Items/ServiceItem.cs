using Scrutineer.Domain.Limits;

namespace Scrutineer.Domain.Items;

/// <param name="Added">When the item was added to the car. An outings check with no entries yet counts from here.</param>
public sealed record ServiceItem(ItemKind Kind, IReadOnlyList<Limit> Limits, IReadOnlyList<LogEntry> Entries, LogEntry? Added = null);

using Scrutineer.Domain.Items;

namespace Scrutineer.Web.Data.Records;

public sealed class ServiceItemRecord
{
    public int Id { get; set; }
    public int CarId { get; set; }
    public string Name { get; set; } = "";
    public ItemKind Kind { get; set; }
    public int SortOrder { get; set; }

    /// <summary>When the item was added; null for items added before this was recorded.</summary>
    public DateOnly? AddedOn { get; set; }
    public DateTime? AddedAtUtc { get; set; }

    public List<LimitRecord> Limits { get; set; } = [];
    public List<LogEntryRecord> Entries { get; set; } = [];
}

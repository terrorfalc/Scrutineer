using Scrutineer.Domain.Items;

namespace Scrutineer.Web.Data.Records;

public sealed class LogEntryRecord
{
    public int Id { get; set; }
    public int ServiceItemId { get; set; }
    public DateOnly Date { get; set; }
    public LogOutcome Outcome { get; set; }
    public int? Odometer { get; set; }
    public string? Notes { get; set; }
    public string? PartUsed { get; set; }
    public DateTime RecordedAtUtc { get; set; }
}

using Scrutineer.Domain.Items;

namespace Scrutineer.Web.Components.Garage;

/// <summary>The posted fields of a maintenance log entry, shared by the tick and entry-edit pages.</summary>
public sealed class LogEntryInput
{
    public LogOutcome? Outcome { get; set; }
    public DateOnly? Date { get; set; }
    public int? Odometer { get; set; }
    public string? Notes { get; set; }
    public string? PartUsed { get; set; }
}

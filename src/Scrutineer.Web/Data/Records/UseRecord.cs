using Scrutineer.Domain.Usage;

namespace Scrutineer.Web.Data.Records;

public sealed class UseRecord
{
    public int Id { get; set; }
    public int CarId { get; set; }
    public int UseTypeId { get; set; }
    public DateOnly Date { get; set; }
    public string? Venue { get; set; }
    public Intensity Intensity { get; set; }
    public string? Notes { get; set; }
    public DateTime RecordedAtUtc { get; set; }
}

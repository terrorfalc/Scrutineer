namespace Scrutineer.Web.Data.Records;

public sealed class UseTypeRecord
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string PluralName { get; set; } = "";
    public decimal TrackDayEquivalent { get; set; }
    public string? OwnerId { get; set; }
    public int SortOrder { get; set; }
}

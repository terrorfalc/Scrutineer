namespace Scrutineer.Web.Data.Records;

public sealed class CarRecord
{
    public int Id { get; set; }
    public string OwnerId { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Registration { get; set; }
    public string? Make { get; set; }
    public string? Model { get; set; }
    public int? Year { get; set; }

    public List<UseRecord> Uses { get; set; } = [];
    public List<OdometerRecord> Readings { get; set; } = [];
    public List<ServiceItemRecord> Items { get; set; } = [];
}

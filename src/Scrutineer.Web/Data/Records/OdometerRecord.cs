namespace Scrutineer.Web.Data.Records;

public sealed class OdometerRecord
{
    public int Id { get; set; }
    public int CarId { get; set; }
    public DateOnly Date { get; set; }
    public int Miles { get; set; }
}

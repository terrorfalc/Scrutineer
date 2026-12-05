namespace Scrutineer.Web.Features.Shared;

public sealed class DueOptions
{
    public const string Section = "Scrutineer:Due";

    public int DueSoonDays { get; set; } = 14;
    public decimal IntensityLight { get; set; } = 0.5m;
    public decimal IntensityTypical { get; set; } = 1m;
    public decimal IntensityHeavy { get; set; } = 1.5m;
}

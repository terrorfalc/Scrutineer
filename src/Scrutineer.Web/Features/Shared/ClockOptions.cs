namespace Scrutineer.Web.Features.Shared;

public sealed class ClockOptions
{
    public const string Section = "Scrutineer:Clock";

    public string TimeZoneId { get; set; } = "Europe/London";
}

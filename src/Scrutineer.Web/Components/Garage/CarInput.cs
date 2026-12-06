namespace Scrutineer.Web.Components.Garage;

/// <summary>The posted fields of a car, shared by the add and edit pages.</summary>
public sealed class CarInput
{
    public string? Name { get; set; }
    public string? Registration { get; set; }
    public string? Make { get; set; }
    public string? Model { get; set; }
    public int? Year { get; set; }
}

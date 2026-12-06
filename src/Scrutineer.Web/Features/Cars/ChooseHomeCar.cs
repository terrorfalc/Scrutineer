namespace Scrutineer.Web.Features.Cars;

public static class ChooseHomeCar
{
    /// <summary>The car "/" opens: the one last looked at if it is still the owner's, else the most recently used.</summary>
    public static int? Execute(IReadOnlyList<CarSummary> cars, int? lastCarId)
        => cars.Any(c => c.Id == lastCarId) ? lastCarId : cars.FirstOrDefault()?.Id;
}

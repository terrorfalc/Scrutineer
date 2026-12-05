using Scrutineer.Domain.Due;
using Scrutineer.Web.Data;
using Scrutineer.Web.Data.Records;

namespace Scrutineer.Web.Features.Shared;

public sealed record ItemEvaluation(ServiceItemRecord Item, ServiceItemResult Result);

public sealed record CarEvaluation(DueContext Context, IReadOnlyList<ItemEvaluation> Items);

public sealed class EvaluateCar(BuildDueContext dueContext, ServiceItemEvaluator evaluator)
{
    /// <summary>The car must be loaded with <see cref="CarQueries.WithMaintenanceData"/>.</summary>
    public CarEvaluation Execute(CarRecord car, IReadOnlyCollection<UseTypeRecord> useTypes)
    {
        var uses = car.Uses.Select(u => u.ToDomain()).ToList();
        var usage = new CarUsage(uses, car.Readings.Select(r => r.ToDomain()).ToList());
        var context = dueContext.Execute(useTypes, uses);

        var items = car.Items
            .Select(item => new ItemEvaluation(item, evaluator.Evaluate(item.ToDomain(), usage, context)))
            .ToList();

        return new CarEvaluation(context, items);
    }
}

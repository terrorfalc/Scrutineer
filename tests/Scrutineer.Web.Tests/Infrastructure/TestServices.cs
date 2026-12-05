using Microsoft.Extensions.Options;
using Scrutineer.Domain.Baselines;
using Scrutineer.Domain.Due;
using Scrutineer.Domain.Limits;
using Scrutineer.Domain.Wear;
using Scrutineer.Web.Features.Shared;

namespace Scrutineer.Web.Tests.Infrastructure;

internal static class TestServices
{
    public static ServiceItemEvaluator Evaluator()
        => new(
            new ILimitEvaluator[]
            {
                new WearLimitEvaluator(new WearShareCalculator(new UseTypeLifeResolver()), new RoadMilesCalculator()),
                new OutingsLimitEvaluator(),
                new TimeLimitEvaluator(),
            },
            new BaselineSelector());

    public static BuildDueContext DueContext(Clock clock, DueOptions? options = null)
        => new(clock, new TypicalUseTypeSelector(), Options.Create(options ?? new DueOptions()));

    public static EvaluateCar EvaluateCar(Clock clock, DueOptions? options = null)
        => new(DueContext(clock, options), Evaluator());
}

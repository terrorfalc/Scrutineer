using Scrutineer.Domain.Baselines;
using Scrutineer.Domain.Due;
using Scrutineer.Domain.Limits;
using Scrutineer.Domain.Wear;

namespace Scrutineer.Web.Features.Shared;

public static class ServiceRegistration
{
    public static IServiceCollection AddScrutineer(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RegistrationOptions>(configuration.GetSection(RegistrationOptions.Section));
        services.Configure<ClockOptions>(configuration.GetSection(ClockOptions.Section));
        services.Configure<DueOptions>(configuration.GetSection(DueOptions.Section));

        services.AddHttpContextAccessor();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<Clock>();

        services.AddSingleton<UseTypeLifeResolver>();
        services.AddSingleton<WearShareCalculator>();
        services.AddSingleton<RoadMilesCalculator>();
        services.AddSingleton<ILimitEvaluator, WearLimitEvaluator>();
        services.AddSingleton<ILimitEvaluator, OutingsLimitEvaluator>();
        services.AddSingleton<ILimitEvaluator, TimeLimitEvaluator>();
        services.AddSingleton<BaselineSelector>();
        services.AddSingleton<ServiceItemEvaluator>();
        services.AddSingleton<TypicalUseTypeSelector>();

        services.AddScoped<BuildDueContext>();
        services.AddScoped<EvaluateCar>();
        services.AddScoped<ICurrentUser, CurrentUser>();

        return services;
    }
}

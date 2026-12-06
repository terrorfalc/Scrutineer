using Scrutineer.Domain.Baselines;
using Scrutineer.Domain.Due;
using Scrutineer.Domain.Limits;
using Scrutineer.Domain.Wear;
using Scrutineer.Web.Features.Cars;
using Scrutineer.Web.Features.Checklist;
using Scrutineer.Web.Features.History;
using Scrutineer.Web.Features.Items;
using Scrutineer.Web.Features.Usage;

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

        services.AddScoped<AddCar>();
        services.AddScoped<ListCars>();
        services.AddScoped<GetCarDetails>();
        services.AddScoped<UpdateCar>();
        services.AddScoped<RemoveCar>();
        services.AddScoped<GetSetupItems>();
        services.AddScoped<SetStartingPoints>();

        services.AddScoped<CheckOdometerReading>();
        services.AddScoped<RecordOdometer>();
        services.AddScoped<GetCarHeader>();
        services.AddScoped<LogUse>();
        services.AddScoped<GetLogUseDefaults>();

        services.AddScoped<GetChecklist>();
        services.AddScoped<GetTickForm>();
        services.AddScoped<TickServiceItem>();
        services.AddScoped<TickRoutineChecks>();

        services.AddScoped<GetItemDetail>();
        services.AddScoped<GetItemForm>();
        services.AddScoped<GetNewItemForm>();
        services.AddScoped<UpdateServiceItem>();
        services.AddScoped<AddServiceItem>();
        services.AddScoped<RemoveServiceItem>();

        services.AddScoped<GetCarHistory>();
        services.AddScoped<GetUseForEdit>();
        services.AddScoped<UpdateUse>();
        services.AddScoped<DeleteUse>();
        services.AddScoped<GetReadingForEdit>();
        services.AddScoped<UpdateOdometerReading>();
        services.AddScoped<DeleteOdometerReading>();
        services.AddScoped<GetEntryForEdit>();
        services.AddScoped<UpdateLogEntry>();
        services.AddScoped<DeleteLogEntry>();

        services.AddSingleton<BuildItemLimits>();
        services.AddSingleton<DescribeLimit>();
        services.AddSingleton<DescribeChecklistItem>();

        return services;
    }
}

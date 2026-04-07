using Microsoft.Extensions.DependencyInjection;
using MonitoringDashboard.Application.Services;

namespace MonitoringDashboard.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAlertRuleService, AlertRuleService>();
        services.AddScoped<IAlertEventService, AlertEventService>();
        services.AddScoped<IApiLogService, ApiLogService>();
        services.AddScoped<IDataSourceService, DataSourceService>();
        services.AddScoped<IDataPointService, DataPointService>();
        services.AddScoped<IMonitoredApiService, MonitoredApiService>();
        services.AddScoped<ITelemetryIngestService, TelemetryIngestService>();
        return services;
    }
}

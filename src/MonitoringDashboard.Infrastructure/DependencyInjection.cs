using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MonitoringDashboard.Application.Abstractions;
using MonitoringDashboard.Infrastructure.Collectors;
using MonitoringDashboard.Infrastructure.Persistence;
using MonitoringDashboard.Infrastructure.Repositories;
using MonitoringDashboard.Infrastructure.Services;

namespace MonitoringDashboard.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var provider = configuration.GetValue<string>("DatabaseProvider");
        if (string.IsNullOrWhiteSpace(provider))
        {
            throw new InvalidOperationException("Database provider is missing. Set 'DatabaseProvider' in appsettings.");
        }

        services.AddDbContextPool<MonitoringDbContext>(options =>
        {
            if (provider.Equals("InMemory", StringComparison.OrdinalIgnoreCase))
            {
                var databaseName = configuration.GetValue<string>("InMemoryDatabaseName");
                if (string.IsNullOrWhiteSpace(databaseName))
                {
                    databaseName = "MonitoringDashboard";
                }

                options.UseInMemoryDatabase(databaseName);
                return;
            }

            var connectionString = configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");
            }

            if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
            {
                options.UseSqlServer(connectionString);
                return;
            }

            if (provider.Equals("Postgres", StringComparison.OrdinalIgnoreCase) ||
                provider.Equals("PostgreSQL", StringComparison.OrdinalIgnoreCase) ||
                provider.Equals("Npgsql", StringComparison.OrdinalIgnoreCase))
            {
                options.UseNpgsql(connectionString);
                return;
            }

            throw new InvalidOperationException($"Unsupported database provider '{provider}'.");
        });

        services.AddScoped<IMonitoredApiRepository, MonitoredApiRepository>();
        services.AddScoped<IApiLogRepository, ApiLogRepository>();
        services.AddScoped<IDataSourceRepository, DataSourceRepository>();
        services.AddScoped<IDataPointRepository, DataPointRepository>();
        services.AddScoped<IAlertRuleRepository, AlertRuleRepository>();
        services.AddScoped<IAlertEventRepository, AlertEventRepository>();
        services.AddScoped<IAlertEvaluationService, AlertEvaluationService>();
        services.AddSingleton<ISourceCollector, WebsiteSourceCollector>();
        services.AddSingleton<ISourceCollector, DatabaseSourceCollector>();

        return services;
    }
}

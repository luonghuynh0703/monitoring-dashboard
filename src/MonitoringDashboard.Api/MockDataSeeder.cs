using Microsoft.EntityFrameworkCore;
using MonitoringDashboard.Domain.Entities;
using MonitoringDashboard.Infrastructure.Persistence;

namespace MonitoringDashboard.Api;

public static class MockDataSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, IHostEnvironment environment)
    {
        if (!environment.IsDevelopment())
        {
            return;
        }

        var provider = configuration.GetValue<string>("DatabaseProvider");
        if (!string.Equals(provider, "InMemory", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<MonitoringDbContext>();
        await dbContext.Database.EnsureCreatedAsync();

        if (await dbContext.MonitoredApis.AnyAsync() || await dbContext.DataSources.AnyAsync())
        {
            return;
        }

        var now = DateTime.UtcNow;
        var apis = new List<MonitoredApi>
        {
            new MonitoredApi
            {
                Id = Guid.NewGuid(),
                Name = "Health API",
                Url = "https://example.com/health",
                HttpMethod = "GET",
                IntervalSeconds = 10,
                TimeoutSeconds = 5,
                IsActive = true,
                CreatedAtUtc = now.AddMinutes(-30)
            },
            new MonitoredApi
            {
                Id = Guid.NewGuid(),
                Name = "Orders API",
                Url = "https://example.com/orders",
                HttpMethod = "GET",
                IntervalSeconds = 20,
                TimeoutSeconds = 5,
                IsActive = true,
                CreatedAtUtc = now.AddMinutes(-20)
            },
            new MonitoredApi
            {
                Id = Guid.NewGuid(),
                Name = "Payments API",
                Url = "https://example.com/payments",
                HttpMethod = "POST",
                IntervalSeconds = 30,
                TimeoutSeconds = 8,
                IsActive = false,
                CreatedAtUtc = now.AddMinutes(-10)
            }
        };

        var logs = new List<ApiLog>
        {
            new ApiLog
            {
                Id = Guid.NewGuid(),
                MonitoredApiId = apis[0].Id,
                IsSuccess = true,
                StatusCode = 200,
                ResponseTimeMs = 120,
                CheckedAtUtc = now.AddMinutes(-5)
            },
            new ApiLog
            {
                Id = Guid.NewGuid(),
                MonitoredApiId = apis[0].Id,
                IsSuccess = true,
                StatusCode = 200,
                ResponseTimeMs = 90,
                CheckedAtUtc = now.AddMinutes(-2)
            },
            new ApiLog
            {
                Id = Guid.NewGuid(),
                MonitoredApiId = apis[1].Id,
                IsSuccess = false,
                StatusCode = 500,
                ResponseTimeMs = 310,
                ErrorMessage = "Internal Server Error",
                CheckedAtUtc = now.AddMinutes(-3)
            }
        };

        dbContext.MonitoredApis.AddRange(apis);
        dbContext.ApiLogs.AddRange(logs);

        var sources = new List<DataSource>
        {
            new DataSource
            {
                Id = Guid.NewGuid(),
                Name = "Public Website",
                Type = DataSourceType.Website,
                ConfigJson = "{\"url\":\"https://example.com\",\"method\":\"GET\"}",
                IntervalSeconds = 15,
                IsActive = true,
                CreatedAtUtc = now.AddMinutes(-25)
            },
            new DataSource
            {
                Id = Guid.NewGuid(),
                Name = "Orders Database",
                Type = DataSourceType.Database,
                ConfigJson = "{\"provider\":\"SqlServer\",\"connectionString\":\"Server=localhost;Database=Orders;User Id=sa;Password=Your_password123;\",\"query\":\"SELECT 1\"}",
                IntervalSeconds = 30,
                IsActive = false,
                CreatedAtUtc = now.AddMinutes(-15)
            }
        };

        var points = new List<DataPoint>
        {
            new DataPoint
            {
                Id = Guid.NewGuid(),
                DataSourceId = sources[0].Id,
                IsSuccess = true,
                StatusCode = 200,
                ResponseTimeMs = 120,
                CollectedAtUtc = now.AddMinutes(-6)
            },
            new DataPoint
            {
                Id = Guid.NewGuid(),
                DataSourceId = sources[0].Id,
                IsSuccess = true,
                StatusCode = 200,
                ResponseTimeMs = 95,
                CollectedAtUtc = now.AddMinutes(-3)
            },
            new DataPoint
            {
                Id = Guid.NewGuid(),
                DataSourceId = sources[0].Id,
                IsSuccess = false,
                StatusCode = 500,
                ResponseTimeMs = 240,
                ErrorMessage = "Internal Server Error",
                CollectedAtUtc = now.AddMinutes(-1)
            }
        };

        dbContext.DataSources.AddRange(sources);
        dbContext.DataPoints.AddRange(points);

        var alertRules = new List<AlertRule>
        {
            new AlertRule
            {
                Id = Guid.NewGuid(),
                DataSourceId = sources[0].Id,
                Name = "High Error Rate",
                FailureRateThresholdPercent = 20,
                LatencyThresholdMs = 300,
                EvaluationWindowMinutes = 10,
                IsActive = true,
                CreatedAtUtc = now.AddMinutes(-20)
            }
        };

        var alertEvents = new List<AlertEvent>
        {
            new AlertEvent
            {
                Id = Guid.NewGuid(),
                AlertRuleId = alertRules[0].Id,
                DataSourceId = sources[0].Id,
                Message = "Source 'Public Website' triggered rule 'High Error Rate'.",
                TriggeredAtUtc = now.AddMinutes(-2),
                IsAcknowledged = false
            }
        };

        dbContext.AlertRules.AddRange(alertRules);
        dbContext.AlertEvents.AddRange(alertEvents);
        await dbContext.SaveChangesAsync();
    }
}

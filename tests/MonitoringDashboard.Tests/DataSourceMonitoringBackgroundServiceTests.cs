using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MonitoringDashboard.Api.BackgroundServices;
using MonitoringDashboard.Api.Hubs;
using MonitoringDashboard.Application.Abstractions;
using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Domain.Entities;
using MonitoringDashboard.Infrastructure.Persistence;
using MonitoringDashboard.Infrastructure.Repositories;
using Xunit;

namespace MonitoringDashboard.Tests;

public class DataSourceMonitoringBackgroundServiceTests
{
    [Fact]
    public async Task RunOnceAsync_PersistsDataPointAndBroadcasts()
    {
        var dbName = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        services.AddDbContext<MonitoringDbContext>(options =>
            options.UseInMemoryDatabase(dbName));
        services.AddScoped<IDataSourceRepository, DataSourceRepository>();
        services.AddScoped<IDataPointRepository, DataPointRepository>();
        services.AddScoped<IAlertEvaluationService, NoopAlertEvaluationService>();

        await using var provider = services.BuildServiceProvider();

        var sourceId = Guid.NewGuid();
        using (var seedScope = provider.CreateScope())
        {
            var dbContext = seedScope.ServiceProvider.GetRequiredService<MonitoringDbContext>();
            dbContext.DataSources.Add(new DataSource
            {
                Id = sourceId,
                Name = "Website",
                Type = DataSourceType.Website,
                ConfigJson = "{\"url\":\"https://example.com\",\"method\":\"GET\"}",
                IntervalSeconds = 1,
                IsActive = true
            });
            await dbContext.SaveChangesAsync();
        }

        var clientProxy = new Mock<IClientProxy>();
        string? sentMethod = null;

        clientProxy
            .Setup(x => x.SendCoreAsync(
                It.IsAny<string>(),
                It.IsAny<object?[]>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, object?[], CancellationToken>((method, _, _) => sentMethod = method)
            .Returns(Task.CompletedTask);

        var hubClients = new Mock<IHubClients>();
        hubClients.SetupGet(x => x.All).Returns(clientProxy.Object);

        var hubContext = new Mock<IHubContext<DashboardHub>>();
        hubContext.SetupGet(x => x.Clients).Returns(hubClients.Object);

        var collectors = new List<ISourceCollector>
        {
            new FakeCollector()
        };

        var service = new TestableDataSourceMonitoringBackgroundService(
            NullLogger<DataSourceMonitoringBackgroundService>.Instance,
            provider.GetRequiredService<IServiceScopeFactory>(),
            collectors,
            hubContext.Object);

        await service.RunOncePublicAsync(CancellationToken.None);

        using var assertScope = provider.CreateScope();
        var assertContext = assertScope.ServiceProvider.GetRequiredService<MonitoringDbContext>();
        var point = await assertContext.DataPoints.SingleAsync();

        Assert.Equal(sourceId, point.DataSourceId);
        Assert.True(point.IsSuccess);
        Assert.Equal("monitoring:datapoint-created", sentMethod);
    }

    private sealed class FakeCollector : ISourceCollector
    {
        public bool CanHandle(DataSource source) => true;

        public Task<IReadOnlyList<CollectorResult>> CollectAsync(DataSource source, CancellationToken cancellationToken)
        {
            IReadOnlyList<CollectorResult> results = new List<CollectorResult>
            {
                CollectorResult.Success(200, 50, "GET")
            };
            return Task.FromResult(results);
        }
    }

    private sealed class TestableDataSourceMonitoringBackgroundService : DataSourceMonitoringBackgroundService
    {
        public TestableDataSourceMonitoringBackgroundService(
            ILogger<DataSourceMonitoringBackgroundService> logger,
            IServiceScopeFactory scopeFactory,
            IEnumerable<ISourceCollector> collectors,
            IHubContext<DashboardHub> hubContext)
            : base(logger, scopeFactory, collectors, hubContext)
        {
        }

        public Task RunOncePublicAsync(CancellationToken cancellationToken)
        {
            return base.RunOnceAsync(cancellationToken);
        }
    }

    private sealed class NoopAlertEvaluationService : IAlertEvaluationService
    {
        public Task EvaluateAsync(DataSource source, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}

using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MonitoringDashboard.Api.BackgroundServices;
using MonitoringDashboard.Api.Hubs;
using MonitoringDashboard.Application.Abstractions;
using MonitoringDashboard.Domain.Entities;
using MonitoringDashboard.Infrastructure.Persistence;
using MonitoringDashboard.Infrastructure.Repositories;
using Xunit;

namespace MonitoringDashboard.Tests;

public class MonitoringPollingServiceTests
{
    [Fact]
    public async Task SendHeartbeatAsync_SendsActiveCount()
    {
        var dbName = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        services.AddDbContext<MonitoringDbContext>(options =>
            options.UseInMemoryDatabase(dbName));
        services.AddScoped<IMonitoredApiRepository, MonitoredApiRepository>();

        await using var provider = services.BuildServiceProvider();

        using (var seedScope = provider.CreateScope())
        {
            var dbContext = seedScope.ServiceProvider.GetRequiredService<MonitoringDbContext>();
            dbContext.MonitoredApis.AddRange(
                new MonitoredApi
                {
                    Id = Guid.NewGuid(),
                    Name = "Active API",
                    Url = "https://active.example.com",
                    HttpMethod = "GET",
                    IsActive = true
                },
                new MonitoredApi
                {
                    Id = Guid.NewGuid(),
                    Name = "Inactive API",
                    Url = "https://inactive.example.com",
                    HttpMethod = "GET",
                    IsActive = false
                });
            await dbContext.SaveChangesAsync();
        }

        var clientProxy = new Mock<IClientProxy>();
        string? sentMethod = null;
        object?[]? sentArgs = null;

        clientProxy
            .Setup(x => x.SendCoreAsync(
                It.IsAny<string>(),
                It.IsAny<object?[]>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, object?[], CancellationToken>((method, args, _) =>
            {
                sentMethod = method;
                sentArgs = args;
            })
            .Returns(Task.CompletedTask);

        var hubClients = new Mock<IHubClients>();
        hubClients.SetupGet(x => x.All).Returns(clientProxy.Object);

        var hubContext = new Mock<IHubContext<DashboardHub>>();
        hubContext.SetupGet(x => x.Clients).Returns(hubClients.Object);

        var service = new TestableMonitoringPollingService(
            NullLogger<MonitoringPollingService>.Instance,
            hubContext.Object,
            provider.GetRequiredService<IServiceScopeFactory>());

        var count = await service.RunOnceAsync(CancellationToken.None);

        Assert.Equal(1, count);
        Assert.Equal("monitoring:heartbeat", sentMethod);
        Assert.NotNull(sentArgs);
        Assert.Single(sentArgs!);

        var payload = sentArgs![0];
        var activeApisProperty = payload?.GetType().GetProperty("ActiveApis");
        Assert.NotNull(activeApisProperty);
        Assert.Equal(1, activeApisProperty!.GetValue(payload));
    }

    private sealed class TestableMonitoringPollingService : MonitoringPollingService
    {
        public TestableMonitoringPollingService(
            ILogger<MonitoringPollingService> logger,
            IHubContext<DashboardHub> hubContext,
            IServiceScopeFactory scopeFactory)
            : base(logger, hubContext, scopeFactory)
        {
        }

        public Task<int> RunOnceAsync(CancellationToken stoppingToken)
        {
            return SendHeartbeatAsync(stoppingToken);
        }
    }
}

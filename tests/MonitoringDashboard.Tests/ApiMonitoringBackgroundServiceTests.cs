using System.Net;
using System.Net.Http;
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

public class ApiMonitoringBackgroundServiceTests
{
    [Fact]
    public async Task RunOnceAsync_CallsApiAndPersistsLog()
    {
        var dbName = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        services.AddDbContext<MonitoringDbContext>(options =>
            options.UseInMemoryDatabase(dbName));
        services.AddScoped<IMonitoredApiRepository, MonitoredApiRepository>();
        services.AddScoped<IApiLogRepository, ApiLogRepository>();

        await using var provider = services.BuildServiceProvider();

        var apiId = Guid.NewGuid();
        using (var seedScope = provider.CreateScope())
        {
            var dbContext = seedScope.ServiceProvider.GetRequiredService<MonitoringDbContext>();
            dbContext.MonitoredApis.Add(new MonitoredApi
            {
                Id = apiId,
                Name = "Health API",
                Url = "https://example.com/health",
                HttpMethod = "GET",
                IntervalSeconds = 1,
                TimeoutSeconds = 5,
                IsActive = true
            });
            await dbContext.SaveChangesAsync();
        }

        var handler = new TestHttpMessageHandler();
        var httpClient = new HttpClient(handler);
        var httpFactory = new Mock<IHttpClientFactory>();
        httpFactory.Setup(x => x.CreateClient(It.IsAny<string>()))
            .Returns(httpClient);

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

        var service = new TestableApiMonitoringBackgroundService(
            NullLogger<ApiMonitoringBackgroundService>.Instance,
            provider.GetRequiredService<IServiceScopeFactory>(),
            httpFactory.Object,
            hubContext.Object);

        await service.RunOncePublicAsync(CancellationToken.None);

        using var assertScope = provider.CreateScope();
        var assertContext = assertScope.ServiceProvider.GetRequiredService<MonitoringDbContext>();
        var log = await assertContext.ApiLogs.SingleAsync();

        Assert.Equal(apiId, log.MonitoredApiId);
        Assert.True(log.IsSuccess);
        Assert.Equal((int)HttpStatusCode.OK, log.StatusCode);
        Assert.True(log.ResponseTimeMs >= 0);
        Assert.Equal("monitoring:log-created", sentMethod);
        Assert.NotNull(sentArgs);
        Assert.Single(sentArgs!);
    }

    private sealed class TestHttpMessageHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK);
            return Task.FromResult(response);
        }
    }

    private sealed class TestableApiMonitoringBackgroundService : ApiMonitoringBackgroundService
    {
        public TestableApiMonitoringBackgroundService(
            ILogger<ApiMonitoringBackgroundService> logger,
            IServiceScopeFactory scopeFactory,
            IHttpClientFactory httpClientFactory,
            IHubContext<DashboardHub> hubContext)
            : base(logger, scopeFactory, httpClientFactory, hubContext)
        {
        }

        public Task RunOncePublicAsync(CancellationToken cancellationToken)
        {
            return base.RunOnceAsync(cancellationToken);
        }
    }
}

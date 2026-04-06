using Microsoft.EntityFrameworkCore;
using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Application.Services;
using MonitoringDashboard.Domain.Entities;
using MonitoringDashboard.Infrastructure.Persistence;
using MonitoringDashboard.Infrastructure.Repositories;
using Xunit;

namespace MonitoringDashboard.Tests;

public class MonitoredApiServiceTests
{
    [Fact]
    public async Task CreateAsync_PersistsApi()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        var repository = new MonitoredApiRepository(dbContext);
        var service = new MonitoredApiService(repository);

        var request = new CreateMonitoredApiRequest
        {
            Name = "Orders API",
            Url = "https://api.example.com/orders",
            HttpMethod = "get",
            IntervalSeconds = 30,
            TimeoutSeconds = 5,
            IsActive = true
        };

        var api = await service.CreateAsync(request, CancellationToken.None);

        var saved = await dbContext.MonitoredApis.SingleAsync();
        Assert.Equal(api.Id, saved.Id);
        Assert.Equal("GET", saved.HttpMethod);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsApis()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        dbContext.MonitoredApis.AddRange(
            new MonitoredApi
            {
                Id = Guid.NewGuid(),
                Name = "Api One",
                Url = "https://one.example.com",
                HttpMethod = "GET",
                IsActive = true
            },
            new MonitoredApi
            {
                Id = Guid.NewGuid(),
                Name = "Api Two",
                Url = "https://two.example.com",
                HttpMethod = "GET",
                IsActive = true
            });
        await dbContext.SaveChangesAsync();

        var repository = new MonitoredApiRepository(dbContext);
        var service = new MonitoredApiService(repository);

        var apis = await service.GetAllAsync(CancellationToken.None);

        Assert.Equal(2, apis.Count);
    }

    [Fact]
    public async Task ToggleActiveAsync_UpdatesState()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        var api = new MonitoredApi
        {
            Id = Guid.NewGuid(),
            Name = "Toggle API",
            Url = "https://toggle.example.com",
            HttpMethod = "GET",
            IsActive = true
        };
        dbContext.MonitoredApis.Add(api);
        await dbContext.SaveChangesAsync();

        var repository = new MonitoredApiRepository(dbContext);
        var service = new MonitoredApiService(repository);

        var updated = await service.ToggleActiveAsync(api.Id, false, CancellationToken.None);

        Assert.NotNull(updated);
        Assert.False(updated!.IsActive);
    }

    private static MonitoringDbContext CreateDbContext(string databaseName)
    {
        var options = new DbContextOptionsBuilder<MonitoringDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new MonitoringDbContext(options);
    }
}

using Microsoft.EntityFrameworkCore;
using MonitoringDashboard.Domain.Entities;
using MonitoringDashboard.Infrastructure.Persistence;
using MonitoringDashboard.Infrastructure.Repositories;
using Xunit;

namespace MonitoringDashboard.Tests;

public class MonitoredApiRepositoryTests
{
    [Fact]
    public async Task GetActiveAsync_ReturnsOnlyActive()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);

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

        var repository = new MonitoredApiRepository(dbContext);

        var result = await repository.GetActiveAsync(CancellationToken.None);

        Assert.Single(result);
        Assert.All(result, api => Assert.True(api.IsActive));
    }

    [Fact]
    public async Task AddAsync_PersistsEntity()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        var repository = new MonitoredApiRepository(dbContext);

        var api = new MonitoredApi
        {
            Id = Guid.NewGuid(),
            Name = "New API",
            Url = "https://new.example.com",
            HttpMethod = "GET",
            IsActive = true
        };

        await repository.AddAsync(api, CancellationToken.None);

        var saved = await dbContext.MonitoredApis.SingleAsync();
        Assert.Equal(api.Id, saved.Id);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsOrderedByName()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);

        dbContext.MonitoredApis.AddRange(
            new MonitoredApi
            {
                Id = Guid.NewGuid(),
                Name = "Zeta API",
                Url = "https://zeta.example.com",
                HttpMethod = "GET",
                IsActive = true
            },
            new MonitoredApi
            {
                Id = Guid.NewGuid(),
                Name = "Alpha API",
                Url = "https://alpha.example.com",
                HttpMethod = "GET",
                IsActive = true
            });

        await dbContext.SaveChangesAsync();

        var repository = new MonitoredApiRepository(dbContext);

        var result = await repository.GetAllAsync(CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.Equal("Alpha API", result[0].Name);
        Assert.Equal("Zeta API", result[1].Name);
    }

    [Fact]
    public async Task UpdateAsync_PersistsChanges()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        var repository = new MonitoredApiRepository(dbContext);

        var api = new MonitoredApi
        {
            Id = Guid.NewGuid(),
            Name = "Update API",
            Url = "https://update.example.com",
            HttpMethod = "GET",
            IsActive = true
        };

        dbContext.MonitoredApis.Add(api);
        await dbContext.SaveChangesAsync();

        api.IsActive = false;
        await repository.UpdateAsync(api, CancellationToken.None);

        var saved = await dbContext.MonitoredApis.SingleAsync();
        Assert.False(saved.IsActive);
    }

    private static MonitoringDbContext CreateDbContext(string databaseName)
    {
        var options = new DbContextOptionsBuilder<MonitoringDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new MonitoringDbContext(options);
    }
}

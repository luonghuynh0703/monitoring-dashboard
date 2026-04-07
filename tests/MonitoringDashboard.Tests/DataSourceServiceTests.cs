using Microsoft.EntityFrameworkCore;
using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Application.Services;
using MonitoringDashboard.Domain.Entities;
using MonitoringDashboard.Infrastructure.Persistence;
using MonitoringDashboard.Infrastructure.Repositories;
using Xunit;

namespace MonitoringDashboard.Tests;

public class DataSourceServiceTests
{
    [Fact]
    public async Task CreateAsync_PersistsWebsiteSource()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        var repository = new DataSourceRepository(dbContext);
        var service = new DataSourceService(repository);

        var request = new CreateDataSourceRequest
        {
            Name = "Public Site",
            Type = "Website",
            IntervalSeconds = 10,
            WebsiteConfig = new WebsiteSourceConfig
            {
                Url = "https://example.com",
                Method = "GET"
            }
        };

        var source = await service.CreateAsync(request, CancellationToken.None);

        var saved = await dbContext.DataSources.SingleAsync();
        Assert.Equal(source.Id, saved.Id);
        Assert.Equal(DataSourceType.Website, saved.Type);
    }

    [Fact]
    public async Task ToggleActiveAsync_UpdatesState()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        var repository = new DataSourceRepository(dbContext);
        var service = new DataSourceService(repository);

        var source = new DataSource
        {
            Id = Guid.NewGuid(),
            Name = "Source",
            Type = DataSourceType.Website,
            ConfigJson = "{}",
            IsActive = true
        };
        dbContext.DataSources.Add(source);
        await dbContext.SaveChangesAsync();

        var updated = await service.ToggleActiveAsync(source.Id, false, CancellationToken.None);

        Assert.NotNull(updated);
        Assert.False(updated!.IsActive);
    }

    [Fact]
    public async Task UpdateAsync_UpdatesSourceFields()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        var repository = new DataSourceRepository(dbContext);
        var service = new DataSourceService(repository);

        var source = new DataSource
        {
            Id = Guid.NewGuid(),
            Name = "Old Source",
            Type = DataSourceType.Website,
            ConfigJson = "{\"url\":\"https://old.com\",\"method\":\"GET\"}",
            IntervalSeconds = 10,
            IsActive = true
        };
        dbContext.DataSources.Add(source);
        await dbContext.SaveChangesAsync();

        var request = new UpdateDataSourceRequest
        {
            Name = "New Source",
            Type = "Database",
            IntervalSeconds = 30,
            IsActive = false,
            DatabaseConfig = new DatabaseSourceConfig
            {
                Provider = "SqlServer",
                ConnectionString = "Server=.;Database=Test;Trusted_Connection=True;",
                Query = "SELECT 1"
            }
        };

        var updated = await service.UpdateAsync(source.Id, request, CancellationToken.None);

        Assert.NotNull(updated);
        Assert.Equal("New Source", updated!.Name);
        Assert.Equal(DataSourceType.Database, updated.Type);
        Assert.False(updated.IsActive);
    }

    [Fact]
    public async Task DeleteAsync_RemovesSource()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        var repository = new DataSourceRepository(dbContext);
        var service = new DataSourceService(repository);

        var source = new DataSource
        {
            Id = Guid.NewGuid(),
            Name = "Source",
            Type = DataSourceType.Website,
            ConfigJson = "{}"
        };
        dbContext.DataSources.Add(source);
        await dbContext.SaveChangesAsync();

        var deleted = await service.DeleteAsync(source.Id, CancellationToken.None);

        Assert.True(deleted);
        Assert.Empty(dbContext.DataSources);
    }

    [Fact]
    public async Task GetConfigAsync_ReturnsWebsiteConfig()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        var repository = new DataSourceRepository(dbContext);
        var service = new DataSourceService(repository);

        var source = new DataSource
        {
            Id = Guid.NewGuid(),
            Name = "Website",
            Type = DataSourceType.Website,
            ConfigJson = "{\"url\":\"https://example.com\",\"method\":\"GET\"}"
        };
        dbContext.DataSources.Add(source);
        await dbContext.SaveChangesAsync();

        var config = await service.GetConfigAsync(source.Id, CancellationToken.None);

        Assert.NotNull(config);
        Assert.Equal("Website", config!.Type);
        Assert.Equal("https://example.com", config.WebsiteConfig!.Url);
    }

    private static MonitoringDbContext CreateDbContext(string databaseName)
    {
        var options = new DbContextOptionsBuilder<MonitoringDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new MonitoringDbContext(options);
    }
}

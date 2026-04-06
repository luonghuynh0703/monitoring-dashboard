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

    private static MonitoringDbContext CreateDbContext(string databaseName)
    {
        var options = new DbContextOptionsBuilder<MonitoringDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new MonitoringDbContext(options);
    }
}

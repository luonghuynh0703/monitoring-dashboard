using Microsoft.EntityFrameworkCore;
using MonitoringDashboard.Domain.Entities;
using MonitoringDashboard.Infrastructure.Persistence;
using MonitoringDashboard.Infrastructure.Repositories;
using Xunit;

namespace MonitoringDashboard.Tests;

public class DataSourceRepositoryTests
{
    [Fact]
    public async Task GetActiveAsync_ReturnsOnlyActive()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        dbContext.DataSources.AddRange(
            new DataSource
            {
                Id = Guid.NewGuid(),
                Name = "Active",
                Type = DataSourceType.Website,
                ConfigJson = "{}",
                IsActive = true
            },
            new DataSource
            {
                Id = Guid.NewGuid(),
                Name = "Inactive",
                Type = DataSourceType.Website,
                ConfigJson = "{}",
                IsActive = false
            });
        await dbContext.SaveChangesAsync();

        var repository = new DataSourceRepository(dbContext);

        var result = await repository.GetActiveAsync(CancellationToken.None);

        Assert.Single(result);
        Assert.True(result[0].IsActive);
    }

    [Fact]
    public async Task AddAsync_PersistsEntity()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        var repository = new DataSourceRepository(dbContext);

        var source = new DataSource
        {
            Id = Guid.NewGuid(),
            Name = "Website",
            Type = DataSourceType.Website,
            ConfigJson = "{}",
            IsActive = true
        };

        await repository.AddAsync(source, CancellationToken.None);

        var saved = await dbContext.DataSources.SingleAsync();
        Assert.Equal(source.Id, saved.Id);
    }

    [Fact]
    public async Task DeleteAsync_RemovesEntity()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        var repository = new DataSourceRepository(dbContext);

        var source = new DataSource
        {
            Id = Guid.NewGuid(),
            Name = "Website",
            Type = DataSourceType.Website,
            ConfigJson = "{}",
            IsActive = true
        };
        dbContext.DataSources.Add(source);
        await dbContext.SaveChangesAsync();

        await repository.DeleteAsync(source, CancellationToken.None);

        Assert.Empty(dbContext.DataSources);
    }

    private static MonitoringDbContext CreateDbContext(string databaseName)
    {
        var options = new DbContextOptionsBuilder<MonitoringDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new MonitoringDbContext(options);
    }
}

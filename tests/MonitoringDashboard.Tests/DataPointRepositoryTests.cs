using Microsoft.EntityFrameworkCore;
using MonitoringDashboard.Domain.Entities;
using MonitoringDashboard.Infrastructure.Persistence;
using MonitoringDashboard.Infrastructure.Repositories;
using Xunit;

namespace MonitoringDashboard.Tests;

public class DataPointRepositoryTests
{
    [Fact]
    public async Task GetLatestBySourceAsync_ReturnsLatestFirst()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        var sourceId = Guid.NewGuid();

        dbContext.DataPoints.AddRange(
            new DataPoint
            {
                Id = Guid.NewGuid(),
                DataSourceId = sourceId,
                CollectedAtUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                IsSuccess = true
            },
            new DataPoint
            {
                Id = Guid.NewGuid(),
                DataSourceId = sourceId,
                CollectedAtUtc = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc),
                IsSuccess = true
            });
        await dbContext.SaveChangesAsync();

        var repository = new DataPointRepository(dbContext);

        var result = await repository.GetLatestBySourceAsync(sourceId, 10, CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.True(result[0].CollectedAtUtc > result[1].CollectedAtUtc);
    }

    [Fact]
    public async Task AddAsync_PersistsEntity()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        var repository = new DataPointRepository(dbContext);

        var point = new DataPoint
        {
            Id = Guid.NewGuid(),
            DataSourceId = Guid.NewGuid(),
            IsSuccess = true,
            StatusCode = 200,
            ResponseTimeMs = 123,
            CollectedAtUtc = DateTime.UtcNow
        };

        await repository.AddAsync(point, CancellationToken.None);

        var saved = await dbContext.DataPoints.SingleAsync();
        Assert.Equal(point.Id, saved.Id);
    }

    [Fact]
    public async Task GetBySourceRangeAsync_ReturnsWithinRange()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        var sourceId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        dbContext.DataPoints.AddRange(
            new DataPoint
            {
                Id = Guid.NewGuid(),
                DataSourceId = sourceId,
                CollectedAtUtc = now.AddMinutes(-30),
                IsSuccess = true
            },
            new DataPoint
            {
                Id = Guid.NewGuid(),
                DataSourceId = sourceId,
                CollectedAtUtc = now.AddMinutes(-5),
                IsSuccess = true
            });
        await dbContext.SaveChangesAsync();

        var repository = new DataPointRepository(dbContext);

        var result = await repository.GetBySourceRangeAsync(
            sourceId,
            now.AddMinutes(-10),
            now,
            CancellationToken.None);

        Assert.Single(result);
    }

    private static MonitoringDbContext CreateDbContext(string databaseName)
    {
        var options = new DbContextOptionsBuilder<MonitoringDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new MonitoringDbContext(options);
    }
}

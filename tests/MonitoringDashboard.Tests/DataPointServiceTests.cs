using Microsoft.EntityFrameworkCore;
using MonitoringDashboard.Application.Services;
using MonitoringDashboard.Domain.Entities;
using MonitoringDashboard.Infrastructure.Persistence;
using MonitoringDashboard.Infrastructure.Repositories;
using Xunit;

namespace MonitoringDashboard.Tests;

public class DataPointServiceTests
{
    [Fact]
    public async Task GetLatestBySourceAsync_ReturnsPoints()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        var sourceId = Guid.NewGuid();

        dbContext.DataPoints.AddRange(
            new DataPoint
            {
                Id = Guid.NewGuid(),
                DataSourceId = sourceId,
                CollectedAtUtc = DateTime.UtcNow,
                IsSuccess = true
            },
            new DataPoint
            {
                Id = Guid.NewGuid(),
                DataSourceId = sourceId,
                CollectedAtUtc = DateTime.UtcNow.AddMinutes(-1),
                IsSuccess = true
            });
        await dbContext.SaveChangesAsync();

        var repository = new DataPointRepository(dbContext);
        var service = new DataPointService(repository);

        var result = await service.GetLatestBySourceAsync(sourceId, 10, CancellationToken.None);

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task GetStatsAsync_ComputesErrorRateAndPercentiles()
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
                CollectedAtUtc = now.AddMinutes(-5),
                IsSuccess = true,
                ResponseTimeMs = 100
            },
            new DataPoint
            {
                Id = Guid.NewGuid(),
                DataSourceId = sourceId,
                CollectedAtUtc = now.AddMinutes(-4),
                IsSuccess = false,
                ResponseTimeMs = 300
            },
            new DataPoint
            {
                Id = Guid.NewGuid(),
                DataSourceId = sourceId,
                CollectedAtUtc = now.AddMinutes(-3),
                IsSuccess = true,
                ResponseTimeMs = 200
            });
        await dbContext.SaveChangesAsync();

        var repository = new DataPointRepository(dbContext);
        var service = new DataPointService(repository);

        var stats = await service.GetStatsAsync(
            sourceId,
            now.AddMinutes(-10),
            now,
            CancellationToken.None);

        Assert.Equal(3, stats.TotalCount);
        Assert.Equal(1, stats.FailureCount);
        Assert.Equal(33.33, stats.ErrorRatePercent, 2);
        Assert.True(stats.P95LatencyMs >= 200);
    }

    private static MonitoringDbContext CreateDbContext(string databaseName)
    {
        var options = new DbContextOptionsBuilder<MonitoringDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new MonitoringDbContext(options);
    }
}

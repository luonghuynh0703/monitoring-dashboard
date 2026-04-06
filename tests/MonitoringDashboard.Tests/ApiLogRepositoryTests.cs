using Microsoft.EntityFrameworkCore;
using MonitoringDashboard.Domain.Entities;
using MonitoringDashboard.Infrastructure.Persistence;
using MonitoringDashboard.Infrastructure.Repositories;
using Xunit;

namespace MonitoringDashboard.Tests;

public class ApiLogRepositoryTests
{
    [Fact]
    public async Task GetByApiIdPagedAsync_ReturnsLatestFirst()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        var apiId = Guid.NewGuid();

        dbContext.ApiLogs.AddRange(
            new ApiLog
            {
                Id = Guid.NewGuid(),
                MonitoredApiId = apiId,
                CheckedAtUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                IsSuccess = true
            },
            new ApiLog
            {
                Id = Guid.NewGuid(),
                MonitoredApiId = apiId,
                CheckedAtUtc = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc),
                IsSuccess = true
            });

        await dbContext.SaveChangesAsync();

        var repository = new ApiLogRepository(dbContext);

        var result = await repository.GetByApiIdPagedAsync(apiId, 1, 10, CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.True(result[0].CheckedAtUtc > result[1].CheckedAtUtc);
    }

    [Fact]
    public async Task CountByApiIdAsync_ReturnsTotal()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        var apiId = Guid.NewGuid();

        dbContext.ApiLogs.AddRange(
            new ApiLog { Id = Guid.NewGuid(), MonitoredApiId = apiId, IsSuccess = true },
            new ApiLog { Id = Guid.NewGuid(), MonitoredApiId = apiId, IsSuccess = true },
            new ApiLog { Id = Guid.NewGuid(), MonitoredApiId = Guid.NewGuid(), IsSuccess = true });

        await dbContext.SaveChangesAsync();

        var repository = new ApiLogRepository(dbContext);

        var count = await repository.CountByApiIdAsync(apiId, CancellationToken.None);

        Assert.Equal(2, count);
    }

    [Fact]
    public async Task AddAsync_PersistsLog()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        var repository = new ApiLogRepository(dbContext);
        var apiId = Guid.NewGuid();

        var log = new ApiLog
        {
            Id = Guid.NewGuid(),
            MonitoredApiId = apiId,
            IsSuccess = true,
            StatusCode = 200,
            ResponseTimeMs = 25,
            CheckedAtUtc = DateTime.UtcNow
        };

        await repository.AddAsync(log, CancellationToken.None);

        var saved = await dbContext.ApiLogs.SingleAsync();
        Assert.Equal(log.Id, saved.Id);
    }

    private static MonitoringDbContext CreateDbContext(string databaseName)
    {
        var options = new DbContextOptionsBuilder<MonitoringDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new MonitoringDbContext(options);
    }
}

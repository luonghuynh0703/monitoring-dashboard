using Microsoft.EntityFrameworkCore;
using MonitoringDashboard.Application.Services;
using MonitoringDashboard.Domain.Entities;
using MonitoringDashboard.Infrastructure.Persistence;
using MonitoringDashboard.Infrastructure.Repositories;
using Xunit;

namespace MonitoringDashboard.Tests;

public class ApiLogServiceTests
{
    [Fact]
    public async Task GetByApiIdAsync_ReturnsPagedResult()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        var apiId = Guid.NewGuid();

        dbContext.ApiLogs.AddRange(
            new ApiLog
            {
                Id = Guid.NewGuid(),
                MonitoredApiId = apiId,
                CheckedAtUtc = new DateTime(2026, 1, 3, 0, 0, 0, DateTimeKind.Utc),
                IsSuccess = true
            },
            new ApiLog
            {
                Id = Guid.NewGuid(),
                MonitoredApiId = apiId,
                CheckedAtUtc = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc),
                IsSuccess = true
            },
            new ApiLog
            {
                Id = Guid.NewGuid(),
                MonitoredApiId = apiId,
                CheckedAtUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                IsSuccess = true
            });

        await dbContext.SaveChangesAsync();

        var repository = new ApiLogRepository(dbContext);
        var service = new ApiLogService(repository);

        var result = await service.GetByApiIdAsync(apiId, 1, 2, CancellationToken.None);

        Assert.Equal(3, result.TotalCount);
        Assert.Equal(1, result.Page);
        Assert.Equal(2, result.PageSize);
        Assert.Equal(2, result.Items.Count);
    }

    private static MonitoringDbContext CreateDbContext(string databaseName)
    {
        var options = new DbContextOptionsBuilder<MonitoringDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new MonitoringDbContext(options);
    }
}

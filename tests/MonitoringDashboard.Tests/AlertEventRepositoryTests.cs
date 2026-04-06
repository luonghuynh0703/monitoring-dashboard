using Microsoft.EntityFrameworkCore;
using MonitoringDashboard.Domain.Entities;
using MonitoringDashboard.Infrastructure.Persistence;
using MonitoringDashboard.Infrastructure.Repositories;
using Xunit;

namespace MonitoringDashboard.Tests;

public class AlertEventRepositoryTests
{
    [Fact]
    public async Task AddAsync_PersistsEvent()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        var repository = new AlertEventRepository(dbContext);

        var alertEvent = new AlertEvent
        {
            Id = Guid.NewGuid(),
            AlertRuleId = Guid.NewGuid(),
            DataSourceId = Guid.NewGuid(),
            Message = "Test alert",
            TriggeredAtUtc = DateTime.UtcNow
        };

        await repository.AddAsync(alertEvent, CancellationToken.None);

        var saved = await dbContext.AlertEvents.SingleAsync();
        Assert.Equal(alertEvent.Id, saved.Id);
    }

    private static MonitoringDbContext CreateDbContext(string databaseName)
    {
        var options = new DbContextOptionsBuilder<MonitoringDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new MonitoringDbContext(options);
    }
}

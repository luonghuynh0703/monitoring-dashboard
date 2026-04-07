using Microsoft.EntityFrameworkCore;
using MonitoringDashboard.Application.Services;
using MonitoringDashboard.Domain.Entities;
using MonitoringDashboard.Infrastructure.Persistence;
using MonitoringDashboard.Infrastructure.Repositories;
using Xunit;

namespace MonitoringDashboard.Tests;

public class AlertEventServiceTests
{
    [Fact]
    public async Task AcknowledgeAsync_UpdatesFlag()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        var repository = new AlertEventRepository(dbContext);
        var service = new AlertEventService(repository);

        var alertEvent = new AlertEvent
        {
            Id = Guid.NewGuid(),
            AlertRuleId = Guid.NewGuid(),
            DataSourceId = Guid.NewGuid(),
            Message = "Test",
            TriggeredAtUtc = DateTime.UtcNow,
            IsAcknowledged = false
        };
        dbContext.AlertEvents.Add(alertEvent);
        await dbContext.SaveChangesAsync();

        var updated = await service.AcknowledgeAsync(alertEvent.Id, true, CancellationToken.None);

        Assert.NotNull(updated);
        Assert.True(updated!.IsAcknowledged);
    }

    private static MonitoringDbContext CreateDbContext(string databaseName)
    {
        var options = new DbContextOptionsBuilder<MonitoringDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new MonitoringDbContext(options);
    }
}

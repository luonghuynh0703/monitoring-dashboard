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

    [Fact]
    public async Task GetByIdAsync_ReturnsEvent()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        var repository = new AlertEventRepository(dbContext);

        var alertEvent = new AlertEvent
        {
            Id = Guid.NewGuid(),
            AlertRuleId = Guid.NewGuid(),
            DataSourceId = Guid.NewGuid(),
            Message = "Lookup",
            TriggeredAtUtc = DateTime.UtcNow
        };
        dbContext.AlertEvents.Add(alertEvent);
        await dbContext.SaveChangesAsync();

        var found = await repository.GetByIdAsync(alertEvent.Id, CancellationToken.None);

        Assert.NotNull(found);
        Assert.Equal(alertEvent.Id, found!.Id);
    }

    [Fact]
    public async Task UpdateAsync_UpdatesEvent()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        var repository = new AlertEventRepository(dbContext);

        var alertEvent = new AlertEvent
        {
            Id = Guid.NewGuid(),
            AlertRuleId = Guid.NewGuid(),
            DataSourceId = Guid.NewGuid(),
            Message = "Before",
            TriggeredAtUtc = DateTime.UtcNow,
            IsAcknowledged = false
        };
        dbContext.AlertEvents.Add(alertEvent);
        await dbContext.SaveChangesAsync();

        alertEvent.IsAcknowledged = true;
        await repository.UpdateAsync(alertEvent, CancellationToken.None);

        var saved = await dbContext.AlertEvents.SingleAsync();
        Assert.True(saved.IsAcknowledged);
    }

    private static MonitoringDbContext CreateDbContext(string databaseName)
    {
        var options = new DbContextOptionsBuilder<MonitoringDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new MonitoringDbContext(options);
    }
}

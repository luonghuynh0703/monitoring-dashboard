using Microsoft.EntityFrameworkCore;
using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Application.Services;
using MonitoringDashboard.Domain.Entities;
using MonitoringDashboard.Infrastructure.Persistence;
using MonitoringDashboard.Infrastructure.Repositories;
using Xunit;

namespace MonitoringDashboard.Tests;

public class AlertRuleServiceTests
{
    [Fact]
    public async Task CreateAsync_PersistsRule()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        var repository = new AlertRuleRepository(dbContext);
        var service = new AlertRuleService(repository);

        var request = new CreateAlertRuleRequest
        {
            DataSourceId = Guid.NewGuid(),
            Name = "High Error Rate",
            FailureRateThresholdPercent = 20,
            LatencyThresholdMs = 500,
            EvaluationWindowMinutes = 5,
            IsActive = true
        };

        var rule = await service.CreateAsync(request, CancellationToken.None);

        var saved = await dbContext.AlertRules.SingleAsync();
        Assert.Equal(rule.Id, saved.Id);
        Assert.Equal("High Error Rate", saved.Name);
    }

    [Fact]
    public async Task ToggleAsync_UpdatesRule()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var dbContext = CreateDbContext(dbName);
        var repository = new AlertRuleRepository(dbContext);
        var service = new AlertRuleService(repository);

        var rule = new AlertRule
        {
            Id = Guid.NewGuid(),
            DataSourceId = Guid.NewGuid(),
            Name = "Latency",
            IsActive = true
        };
        dbContext.AlertRules.Add(rule);
        await dbContext.SaveChangesAsync();

        var updated = await service.ToggleAsync(rule.Id, false, CancellationToken.None);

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

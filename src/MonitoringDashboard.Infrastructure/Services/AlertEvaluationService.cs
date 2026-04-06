using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using MonitoringDashboard.Application.Abstractions;
using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Application.Services;
using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Infrastructure.Services;

public class AlertEvaluationService : IAlertEvaluationService
{
    private readonly IDataPointService _dataPointService;
    private readonly IAlertRuleRepository _ruleRepository;
    private readonly IAlertEventRepository _eventRepository;
    private readonly IAlertNotificationService _notificationService;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<AlertEvaluationService> _logger;

    public AlertEvaluationService(
        IDataPointService dataPointService,
        IAlertRuleRepository ruleRepository,
        IAlertEventRepository eventRepository,
        IAlertNotificationService notificationService,
        IHttpClientFactory httpClientFactory,
        ILogger<AlertEvaluationService> logger)
    {
        _dataPointService = dataPointService;
        _ruleRepository = ruleRepository;
        _eventRepository = eventRepository;
        _notificationService = notificationService;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task EvaluateAsync(DataSource source, CancellationToken cancellationToken)
    {
        var rules = await _ruleRepository.GetActiveBySourceAsync(source.Id, cancellationToken);
        if (rules.Count == 0)
        {
            return;
        }

        foreach (var rule in rules)
        {
            var now = DateTime.UtcNow;
            var from = now.AddMinutes(-Math.Max(1, rule.EvaluationWindowMinutes));
            var stats = await _dataPointService.GetStatsAsync(source.Id, from, now, cancellationToken);
            if (stats.TotalCount == 0)
            {
                continue;
            }

            var failureRateExceeded = stats.ErrorRatePercent >= rule.FailureRateThresholdPercent;
            var latencyExceeded = stats.P95LatencyMs >= rule.LatencyThresholdMs;
            if (!failureRateExceeded && !latencyExceeded)
            {
                continue;
            }

            var lastEvent = await _eventRepository.GetLatestForRuleAsync(rule.Id, cancellationToken);
            if (lastEvent is not null &&
                lastEvent.TriggeredAtUtc > now.AddMinutes(-Math.Max(1, rule.EvaluationWindowMinutes)))
            {
                continue;
            }

            var message = BuildMessage(source, rule, stats);
            var alertEvent = new AlertEvent
            {
                Id = Guid.NewGuid(),
                AlertRuleId = rule.Id,
                DataSourceId = source.Id,
                Message = message,
                TriggeredAtUtc = now
            };

            await _eventRepository.AddAsync(alertEvent, cancellationToken);
            await SendWebhookAsync(rule, alertEvent, cancellationToken);
            await _notificationService.NotifyAsync(alertEvent, source, cancellationToken);

            _logger.LogWarning("Alert triggered for {SourceName}: {Message}", source.Name, message);
        }
    }

    private static string BuildMessage(DataSource source, AlertRule rule, DataPointStatsDto stats)
    {
        return $"Source '{source.Name}' triggered rule '{rule.Name}'. " +
               $"ErrorRate={stats.ErrorRatePercent}%, P95={stats.P95LatencyMs}ms.";
    }

    private async Task SendWebhookAsync(
        AlertRule rule,
        AlertEvent alertEvent,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(rule.WebhookUrl))
        {
            return;
        }

        try
        {
            var client = _httpClientFactory.CreateClient();
            var payload = new
            {
                alertEvent.Id,
                alertEvent.DataSourceId,
                alertEvent.Message,
                alertEvent.TriggeredAtUtc
            };
            await client.PostAsJsonAsync(rule.WebhookUrl, payload, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send webhook for alert {AlertId}.", alertEvent.Id);
        }
    }
}

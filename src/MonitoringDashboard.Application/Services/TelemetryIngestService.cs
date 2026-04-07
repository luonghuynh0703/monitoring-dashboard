using MonitoringDashboard.Application.Abstractions;
using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.Services;

public class TelemetryIngestService : ITelemetryIngestService
{
    private readonly IDataSourceRepository _sourceRepository;
    private readonly IDataPointRepository _pointRepository;
    private readonly IAlertEvaluationService _alertEvaluationService;

    public TelemetryIngestService(
        IDataSourceRepository sourceRepository,
        IDataPointRepository pointRepository,
        IAlertEvaluationService alertEvaluationService)
    {
        _sourceRepository = sourceRepository;
        _pointRepository = pointRepository;
        _alertEvaluationService = alertEvaluationService;
    }

    public async Task<TelemetryIngestResult?> IngestAsync(
        string apiKey,
        TelemetryIngestRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return null;
        }

        var source = await _sourceRepository.GetByTelemetryApiKeyAsync(apiKey.Trim(), cancellationToken);
        if (source is null || !source.IsActive || source.Type != DataSourceType.Telemetry)
        {
            return null;
        }

        var collectedAtUtc = request.TimestampUtc?.ToUniversalTime() ?? DateTime.UtcNow;
        var method = string.IsNullOrWhiteSpace(request.Method) ? "GET" : request.Method.Trim().ToUpperInvariant();
        var endpoint = request.Endpoint.Trim();
        var isSuccess = request.StatusCode is >= 200 and < 400;

        var dataPoint = new DataPoint
        {
            Id = Guid.NewGuid(),
            DataSourceId = source.Id,
            Method = method,
            Endpoint = endpoint,
            IsSuccess = isSuccess,
            StatusCode = request.StatusCode,
            ResponseTimeMs = request.DurationMs,
            ErrorMessage = string.IsNullOrWhiteSpace(request.ErrorMessage) ? null : request.ErrorMessage.Trim(),
            CollectedAtUtc = collectedAtUtc
        };

        await _pointRepository.AddAsync(dataPoint, cancellationToken);
        await _alertEvaluationService.EvaluateAsync(source, cancellationToken);

        return new TelemetryIngestResult(source, dataPoint);
    }
}

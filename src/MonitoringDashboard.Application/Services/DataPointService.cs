using MonitoringDashboard.Application.Abstractions;
using MonitoringDashboard.Application.DTOs;
using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.Services;

public class DataPointService : IDataPointService
{
    private readonly IDataPointRepository _repository;

    public DataPointService(IDataPointRepository repository)
    {
        _repository = repository;
    }

    public Task<IReadOnlyList<DataPoint>> GetLatestBySourceAsync(
        Guid dataSourceId,
        int limit,
        CancellationToken cancellationToken)
    {
        return _repository.GetLatestBySourceAsync(dataSourceId, limit, cancellationToken);
    }

    public Task<IReadOnlyList<DataPoint>> GetBySourceRangeAsync(
        Guid dataSourceId,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken)
    {
        return _repository.GetBySourceRangeAsync(dataSourceId, fromUtc, toUtc, cancellationToken);
    }

    public async Task<DataPointStatsDto> GetStatsAsync(
        Guid dataSourceId,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken)
    {
        var points = await _repository.GetBySourceRangeAsync(dataSourceId, fromUtc, toUtc, cancellationToken);
        return BuildStats(points);
    }

    public async Task<IReadOnlyList<EndpointStatsDto>> GetStatsByEndpointAsync(
        Guid dataSourceId,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken)
    {
        var points = await _repository.GetBySourceRangeAsync(dataSourceId, fromUtc, toUtc, cancellationToken);
        if (points.Count == 0)
        {
            return Array.Empty<EndpointStatsDto>();
        }

        return points
            .GroupBy(point => string.IsNullOrWhiteSpace(point.Endpoint) ? "Unknown" : point.Endpoint.Trim())
            .Select(group =>
            {
                var stats = BuildStats(group.ToList());
                return new EndpointStatsDto
                {
                    Endpoint = group.Key,
                    TotalCount = stats.TotalCount,
                    SuccessCount = stats.SuccessCount,
                    FailureCount = stats.FailureCount,
                    ErrorRatePercent = stats.ErrorRatePercent,
                    AverageLatencyMs = stats.AverageLatencyMs,
                    P95LatencyMs = stats.P95LatencyMs,
                    P99LatencyMs = stats.P99LatencyMs
                };
            })
            .OrderByDescending(stat => stat.TotalCount)
            .ToList();
    }

    private static long Percentile(long[] sortedValues, double percentile)
    {
        if (sortedValues.Length == 0)
        {
            return 0;
        }

        var rank = (int)Math.Ceiling(percentile * sortedValues.Length);
        var index = Math.Clamp(rank - 1, 0, sortedValues.Length - 1);
        return sortedValues[index];
    }

    private static DataPointStatsDto BuildStats(IReadOnlyList<DataPoint> points)
    {
        if (points.Count == 0)
        {
            return new DataPointStatsDto();
        }

        var successCount = points.Count(p => p.IsSuccess);
        var failureCount = points.Count - successCount;
        var errorRate = points.Count == 0 ? 0 : (double)failureCount / points.Count * 100d;

        var latencies = points.Select(p => p.ResponseTimeMs).OrderBy(x => x).ToArray();
        var avgLatency = latencies.Length == 0 ? 0 : latencies.Average();

        return new DataPointStatsDto
        {
            TotalCount = points.Count,
            SuccessCount = successCount,
            FailureCount = failureCount,
            ErrorRatePercent = Math.Round(errorRate, 2),
            AverageLatencyMs = Math.Round(avgLatency, 2),
            P95LatencyMs = Percentile(latencies, 0.95),
            P99LatencyMs = Percentile(latencies, 0.99)
        };
    }
}

using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.DTOs;

public class DataPointDto
{
    public Guid Id { get; set; }
    public Guid DataSourceId { get; set; }
    public bool IsSuccess { get; set; }
    public int StatusCode { get; set; }
    public long ResponseTimeMs { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime CollectedAtUtc { get; set; }

    public static DataPointDto FromEntity(DataPoint point)
    {
        return new DataPointDto
        {
            Id = point.Id,
            DataSourceId = point.DataSourceId,
            IsSuccess = point.IsSuccess,
            StatusCode = point.StatusCode,
            ResponseTimeMs = point.ResponseTimeMs,
            ErrorMessage = point.ErrorMessage,
            CollectedAtUtc = point.CollectedAtUtc
        };
    }
}

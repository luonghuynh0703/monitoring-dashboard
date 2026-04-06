using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Application.DTOs;

public class ApiLogDto
{
    public Guid Id { get; set; }
    public Guid MonitoredApiId { get; set; }
    public bool IsSuccess { get; set; }
    public int StatusCode { get; set; }
    public long ResponseTimeMs { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime CheckedAtUtc { get; set; }

    public static ApiLogDto FromEntity(ApiLog log)
    {
        return new ApiLogDto
        {
            Id = log.Id,
            MonitoredApiId = log.MonitoredApiId,
            IsSuccess = log.IsSuccess,
            StatusCode = log.StatusCode,
            ResponseTimeMs = log.ResponseTimeMs,
            ErrorMessage = log.ErrorMessage,
            CheckedAtUtc = log.CheckedAtUtc
        };
    }
}

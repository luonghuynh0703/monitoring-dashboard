namespace MonitoringDashboard.Domain.Entities;

public class ApiLog
{
    public Guid Id { get; set; }
    public Guid MonitoredApiId { get; set; }
    public MonitoredApi? MonitoredApi { get; set; }
    public bool IsSuccess { get; set; }
    public int StatusCode { get; set; }
    public long ResponseTimeMs { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime CheckedAtUtc { get; set; } = DateTime.UtcNow;
}

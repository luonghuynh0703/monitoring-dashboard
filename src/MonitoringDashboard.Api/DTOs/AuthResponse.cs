namespace MonitoringDashboard.Api.DTOs;

public class AuthResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public int ExpiresInSeconds { get; set; }
}

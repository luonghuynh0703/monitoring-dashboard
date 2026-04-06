namespace MonitoringDashboard.Application.DTOs;

public class WebsiteSourceConfig
{
    public string Url { get; set; } = string.Empty;
    public string Method { get; set; } = "GET";
    public Dictionary<string, string>? Headers { get; set; }
}

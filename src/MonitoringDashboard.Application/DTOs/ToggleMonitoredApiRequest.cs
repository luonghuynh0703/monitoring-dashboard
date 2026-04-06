using System.ComponentModel.DataAnnotations;

namespace MonitoringDashboard.Application.DTOs;

public class ToggleMonitoredApiRequest
{
    [Required]
    public bool IsActive { get; set; }
}

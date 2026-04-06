using System.ComponentModel.DataAnnotations;

namespace MonitoringDashboard.Application.DTOs;

public class ToggleDataSourceRequest
{
    [Required]
    public bool IsActive { get; set; }
}

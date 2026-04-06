using System.ComponentModel.DataAnnotations;

namespace MonitoringDashboard.Application.DTOs;

public class ToggleAlertRuleRequest
{
    [Required]
    public bool IsActive { get; set; }
}

using System.ComponentModel.DataAnnotations;

namespace MonitoringDashboard.Application.DTOs;

public class AcknowledgeAlertEventRequest
{
    [Required]
    public bool IsAcknowledged { get; set; } = true;
}

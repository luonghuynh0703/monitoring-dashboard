using System.ComponentModel.DataAnnotations;

namespace MonitoringDashboard.Application.DTOs;

public class ApiLogQueryParameters
{
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 200)]
    public int PageSize { get; set; } = 50;
}

namespace MonitoringDashboard.Application.DTOs;

public class CollectorResult
{
    private CollectorResult(bool isSuccess, int statusCode, long responseTimeMs, string? errorMessage, bool shouldRetry)
    {
        IsSuccess = isSuccess;
        StatusCode = statusCode;
        ResponseTimeMs = responseTimeMs;
        ErrorMessage = errorMessage;
        ShouldRetry = shouldRetry;
    }

    public bool IsSuccess { get; }
    public int StatusCode { get; }
    public long ResponseTimeMs { get; }
    public string? ErrorMessage { get; }
    public bool ShouldRetry { get; }

    public static CollectorResult Success(int statusCode, long responseTimeMs)
    {
        return new CollectorResult(true, statusCode, responseTimeMs, null, shouldRetry: false);
    }

    public static CollectorResult Failure(int statusCode, long responseTimeMs, string errorMessage, bool shouldRetry)
    {
        return new CollectorResult(false, statusCode, responseTimeMs, errorMessage, shouldRetry);
    }
}

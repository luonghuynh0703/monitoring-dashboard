namespace MonitoringDashboard.Application.DTOs;

public class CollectorResult
{
    private CollectorResult(
        bool isSuccess,
        int statusCode,
        long responseTimeMs,
        string? errorMessage,
        bool shouldRetry,
        string? method,
        string? endpoint)
    {
        IsSuccess = isSuccess;
        StatusCode = statusCode;
        ResponseTimeMs = responseTimeMs;
        ErrorMessage = errorMessage;
        ShouldRetry = shouldRetry;
        Method = method;
        Endpoint = endpoint;
    }

    public bool IsSuccess { get; }
    public int StatusCode { get; }
    public long ResponseTimeMs { get; }
    public string? ErrorMessage { get; }
    public bool ShouldRetry { get; }
    public string? Method { get; }
    public string? Endpoint { get; }

    public static CollectorResult Success(int statusCode, long responseTimeMs, string? method = null, string? endpoint = null)
    {
        return new CollectorResult(true, statusCode, responseTimeMs, null, shouldRetry: false, method, endpoint);
    }

    public static CollectorResult Failure(int statusCode, long responseTimeMs, string errorMessage, bool shouldRetry, string? method = null, string? endpoint = null)
    {
        return new CollectorResult(false, statusCode, responseTimeMs, errorMessage, shouldRetry, method, endpoint);
    }
}

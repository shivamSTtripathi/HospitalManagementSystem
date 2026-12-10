namespace HMS.Application.Common.Models;

/// <summary>
/// Standard API response envelope returned across all HMS REST endpoints.
/// </summary>
public class ApiResponse<T>
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public T? Data { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = [];
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public string TraceId { get; init; } = string.Empty;

    public static ApiResponse<T> Ok(T data, string message = "Operation completed successfully", string? traceId = null) =>
        new()
        {
            Success = true,
            Message = message,
            Data = data,
            Errors = [],
            Timestamp = DateTime.UtcNow,
            TraceId = traceId ?? string.Empty
        };

    public static ApiResponse<T> Fail(string message, IEnumerable<string>? errors = null, string? traceId = null) =>
        new()
        {
            Success = false,
            Message = message,
            Data = default,
            Errors = errors?.ToArray() ?? [],
            Timestamp = DateTime.UtcNow,
            TraceId = traceId ?? string.Empty
        };
}

/// <summary>
/// Non-generic helper for responses without a typed payload.
/// </summary>
public sealed class ApiResponse : ApiResponse<object?>
{
    public static ApiResponse Ok(string message = "Operation completed successfully", string? traceId = null) =>
        new()
        {
            Success = true,
            Message = message,
            Data = null,
            Errors = [],
            Timestamp = DateTime.UtcNow,
            TraceId = traceId ?? string.Empty
        };

    public new static ApiResponse Fail(string message, IEnumerable<string>? errors = null, string? traceId = null) =>
        new()
        {
            Success = false,
            Message = message,
            Data = null,
            Errors = errors?.ToArray() ?? [],
            Timestamp = DateTime.UtcNow,
            TraceId = traceId ?? string.Empty
        };
}

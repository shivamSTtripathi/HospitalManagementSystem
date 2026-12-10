namespace HMS.Domain.Entities;

/// <summary>
/// Centralized application error log entry captured by the exception handling pipeline.
/// </summary>
public sealed class ErrorLog
{
    public long Id { get; set; }
    public string TraceId { get; set; } = string.Empty;
    public string? RequestPath { get; set; }
    public string? HttpMethod { get; set; }
    public int StatusCode { get; set; }
    public string ExceptionType { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? StackTrace { get; set; }
    public string? UserId { get; set; }
    public string? IpAddress { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

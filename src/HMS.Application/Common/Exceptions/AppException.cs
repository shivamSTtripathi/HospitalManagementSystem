namespace HMS.Application.Common.Exceptions;

/// <summary>
/// Base application exception mapped to HTTP status codes by the global exception handler.
/// </summary>
public abstract class AppException : Exception
{
    public int StatusCode { get; }
    public string ErrorCode { get; }
    public IReadOnlyList<string> Errors { get; }

    protected AppException(
        string message,
        int statusCode,
        string errorCode,
        IEnumerable<string>? errors = null) : base(message)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
        Errors = errors?.ToArray() ?? [message];
    }
}

public sealed class NotFoundException : AppException
{
    public NotFoundException(string entityName, object key)
        : base($"{entityName} with identifier '{key}' was not found.", 404, "RESOURCE_NOT_FOUND")
    {
    }

    public NotFoundException(string message)
        : base(message, 404, "RESOURCE_NOT_FOUND")
    {
    }
}

public sealed class ValidationAppException : AppException
{
    public ValidationAppException(IEnumerable<string> errors)
        : base("One or more validation errors occurred.", 400, "VALIDATION_ERROR", errors)
    {
    }
}

public sealed class ForbiddenException : AppException
{
    public ForbiddenException(string message = "You do not have permission to perform this action.")
        : base(message, 403, "FORBIDDEN")
    {
    }
}

public sealed class UnauthorizedAppException : AppException
{
    public UnauthorizedAppException(string message = "Authentication is required to access this resource.")
        : base(message, 401, "UNAUTHORIZED")
    {
    }
}

public sealed class ConflictException : AppException
{
    public ConflictException(string message, string code = "CONFLICT")
        : base(message, 409, code)
    {
    }
}

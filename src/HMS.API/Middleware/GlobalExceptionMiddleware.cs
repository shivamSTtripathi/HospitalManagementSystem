using System.Text.Json;
using FluentValidation;
using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.Interfaces;
using HMS.Domain.Exceptions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace HMS.API.Middleware;

/// <summary>
/// Centralized exception handler converting domain, validation, concurrency, and unexpected errors
/// into standardized ApiResponse payloads without leaking sensitive internals.
/// </summary>
public sealed class GlobalExceptionMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context, IErrorLogService errorLogService, ICurrentUserService currentUserService)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex, errorLogService, currentUserService);
        }
    }

    private async Task HandleExceptionAsync(
        HttpContext context,
        Exception exception,
        IErrorLogService errorLogService,
        ICurrentUserService currentUserService)
    {
        var traceId = context.TraceIdentifier;

        var (statusCode, message, errors) = MapException(exception);

        if (statusCode >= 500)
        {
            _logger.LogError(exception, "Unhandled server exception for {Method} {Path} (TraceId: {TraceId})",
                context.Request.Method, context.Request.Path, traceId);

            await errorLogService.LogAsync(
                traceId,
                context.Request.Path.Value,
                context.Request.Method,
                statusCode,
                exception,
                currentUserService.UserId,
                currentUserService.IpAddress,
                context.RequestAborted);
        }
        else
        {
            _logger.LogWarning("Handled client/domain exception ({StatusCode}) for {Method} {Path}: {Message}",
                statusCode, context.Request.Method, context.Request.Path, message);
        }

        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var payload = ApiResponse.Fail(message, errors, traceId);
        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions), context.RequestAborted);
    }

    private (int StatusCode, string Message, IReadOnlyList<string> Errors) MapException(Exception exception)
    {
        return exception switch
        {
            AppException appEx => (appEx.StatusCode, appEx.Message, appEx.Errors),
            DomainException domainEx => (StatusCodes.Status400BadRequest, domainEx.Message, [domainEx.Message]),
            ValidationException validationEx => (
                StatusCodes.Status400BadRequest,
                "One or more validation errors occurred.",
                validationEx.Errors.Select(e => e.ErrorMessage).Distinct().ToArray()),
            DbUpdateConcurrencyException => (
                StatusCodes.Status409Conflict,
                "The record was modified by another operation. Please reload and try again.",
                ["Concurrency conflict detected."]),
            DbUpdateException dbEx when dbEx.InnerException is SqlException sqlEx && (sqlEx.Number is 2601 or 2627 or 1205) => (
                StatusCodes.Status409Conflict,
                "A conflicting concurrent database update or duplicate constraint occurred. Please retry.",
                ["Concurrency or uniqueness conflict detected."]),
            SqlException sqlEx when sqlEx.Number is 2601 or 2627 or 1205 => (
                StatusCodes.Status409Conflict,
                "A conflicting concurrent database operation occurred. Please retry.",
                ["Concurrency conflict detected."]),
            UnauthorizedAccessException => (
                StatusCodes.Status403Forbidden,
                "Access denied.",
                ["Access denied."]),
            _ => (
                StatusCodes.Status500InternalServerError,
                _environment.IsDevelopment()
                    ? $"An unexpected error occurred: {exception.Message}"
                    : "An unexpected internal error occurred. Please contact support with your TraceId.",
                _environment.IsDevelopment()
                    ? [exception.Message]
                    : ["Internal server error."])
        };
    }
}

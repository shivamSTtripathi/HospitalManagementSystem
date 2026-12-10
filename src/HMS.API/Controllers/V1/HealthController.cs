using Asp.Versioning;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace HMS.API.Controllers.V1;

/// <summary>
/// Provides live API and SQL Server LocalDB health diagnostics.
/// </summary>
[ApiVersion("1.0")]
public sealed class HealthController : BaseApiController
{
    private readonly IDatabaseHealthService _databaseHealthService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IHostEnvironment _environment;
    private readonly IConfiguration _configuration;

    public HealthController(
        IDatabaseHealthService databaseHealthService,
        IDateTimeProvider dateTimeProvider,
        IHostEnvironment environment,
        IConfiguration configuration)
    {
        _databaseHealthService = databaseHealthService;
        _dateTimeProvider = dateTimeProvider;
        _environment = environment;
        _configuration = configuration;
    }

    /// <summary>
    /// Returns live application and HMS SQL Server database connectivity health status.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PlatformStatusDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<PlatformStatusDto>), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ApiResponse<PlatformStatusDto>>> GetHealth(CancellationToken cancellationToken)
    {
        var dbHealth = await _databaseHealthService.CheckAsync(cancellationToken);
        var payload = new PlatformStatusDto(
            _configuration["Platform:ApplicationName"] ?? "Enterprise Hospital Management System (HMS)",
            _environment.EnvironmentName,
            _configuration["Platform:Version"] ?? "1.0.0-phase1",
            _dateTimeProvider.UtcNow,
            dbHealth);

        if (!dbHealth.CanConnect)
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                ApiResponse<PlatformStatusDto>.Fail("Database connectivity check failed.", [dbHealth.ErrorMessage ?? "Database unreachable."], HttpContext.TraceIdentifier));
        }

        return SuccessResponse(payload, "HMS API and database are healthy.");
    }
}

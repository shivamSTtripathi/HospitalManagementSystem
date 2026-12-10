using Asp.Versioning;
using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.API.Controllers.V1;

/// <summary>
/// Provides read-only access to immutable security audit logs and authentication lifecycle logs.
/// </summary>
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/audit-logs")]
public sealed class AuditLogsController : BaseApiController
{
    private readonly IAuditService _auditService;

    public AuditLogsController(IAuditService auditService)
    {
        _auditService = auditService;
    }

    [HttpGet]
    [HasPermission("AuditLogs.AuditLog.View")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AuditLogDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<AuditLogDto>>>> GetAuditLogs(
        [FromQuery] AuditLogQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _auditService.GetAuditLogsAsync(query, cancellationToken);
        return SuccessResponse(result, "Audit logs retrieved.");
    }

    [HttpGet("authentication")]
    [HasPermission("AuditLogs.AuthLog.View")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AuthenticationLogDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<AuthenticationLogDto>>>> GetAuthLogs(
        [FromQuery] AuthLogQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _auditService.GetAuthenticationLogsAsync(query, cancellationToken);
        return SuccessResponse(result, "Authentication logs retrieved.");
    }
}

/// <summary>
/// Exposes role-specific, database-driven dashboard summaries.
/// </summary>
[ApiVersion("1.0")]
[Authorize]
public sealed class DashboardController : BaseApiController
{
    private readonly IDashboardService _dashboardService;
    private readonly ICurrentUserService _currentUser;

    public DashboardController(IDashboardService dashboardService, ICurrentUserService currentUser)
    {
        _dashboardService = dashboardService;
        _currentUser = currentUser;
    }

    [HttpGet("super-admin")]
    [HasPermission("Platform.Dashboard.View")]
    [ProducesResponseType(typeof(ApiResponse<SuperAdminDashboardDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<SuperAdminDashboardDto>>> GetSuperAdminDashboard(CancellationToken cancellationToken)
    {
        var data = await _dashboardService.GetSuperAdminDashboardAsync(cancellationToken);
        return SuccessResponse(data, "Super Administrator dashboard retrieved.");
    }

    [HttpGet("hospital-admin")]
    [HasPermission("Dashboard.HospitalAdmin.View")]
    [ProducesResponseType(typeof(ApiResponse<HospitalAdminDashboardDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<HospitalAdminDashboardDto>>> GetHospitalAdminDashboard(
        [FromQuery] Guid? hospitalId,
        CancellationToken cancellationToken)
    {
        var data = await _dashboardService.GetHospitalAdminDashboardAsync(hospitalId, cancellationToken);
        return SuccessResponse(data, "Hospital Administrator dashboard retrieved.");
    }

    [HttpGet("staff")]
    [HasPermission("Dashboard.Staff.View")]
    [ProducesResponseType(typeof(ApiResponse<StaffDashboardDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<StaffDashboardDto>>> GetStaffDashboard(CancellationToken cancellationToken)
    {
        if (!_currentUser.UserGuidId.HasValue)
            throw new UnauthorizedAppException();

        var data = await _dashboardService.GetStaffDashboardAsync(_currentUser.UserGuidId.Value, cancellationToken);
        return SuccessResponse(data, "Staff dashboard retrieved.");
    }

    [HttpGet("patient")]
    [HasPermission("Dashboard.Patient.View")]
    [ProducesResponseType(typeof(ApiResponse<PatientDashboardDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PatientDashboardDto>>> GetPatientDashboard(CancellationToken cancellationToken)
    {
        if (!_currentUser.UserGuidId.HasValue)
            throw new UnauthorizedAppException();

        var data = await _dashboardService.GetPatientDashboardAsync(_currentUser.UserGuidId.Value, cancellationToken);
        return SuccessResponse(data, "Patient dashboard retrieved.");
    }
}

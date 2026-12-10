using Asp.Versioning;
using FluentValidation;
using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Application.Services;
using HMS.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.API.Controllers.V1;

/// <summary>
/// Manages platform configuration defaults and feature flag status.
/// Protected by RBAC permissions in Phase 2+.
/// </summary>
[ApiVersion("1.0")]
[Authorize]
public sealed class SystemController : BaseApiController
{
    private readonly ISystemSettingService _systemSettingService;
    private readonly IFeatureFlagService _featureFlagService;
    private readonly IValidator<UpdateSystemSettingRequest> _updateValidator;
    private readonly IAuditService _auditService;

    public SystemController(
        ISystemSettingService systemSettingService,
        IFeatureFlagService featureFlagService,
        IValidator<UpdateSystemSettingRequest> updateValidator,
        IAuditService auditService)
    {
        _systemSettingService = systemSettingService;
        _featureFlagService = featureFlagService;
        _updateValidator = updateValidator;
        _auditService = auditService;
    }

    /// <summary>
    /// Lists non-sensitive platform settings with pagination and filtering.
    /// </summary>
    [HttpGet("settings")]
    [HasPermission("Settings.System.View")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<SystemSettingDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<SystemSettingDto>>>> GetSettings(
        [FromQuery] PagedRequest request,
        [FromQuery] string? category,
        CancellationToken cancellationToken)
    {
        var result = await _systemSettingService.GetPagedAsync(request, category, cancellationToken);
        return SuccessResponse(result, "Platform settings retrieved.");
    }

    /// <summary>
    /// Updates an editable platform setting by key.
    /// </summary>
    [HttpPut("settings/{key}")]
    [HasPermission("Settings.System.Configure")]
    [ProducesResponseType(typeof(ApiResponse<SystemSettingDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<SystemSettingDto>>> UpdateSetting(
        string key,
        [FromBody] UpdateSystemSettingRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _updateValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        var updated = await _systemSettingService.UpdateByKeyAsync(key, request, cancellationToken);

        await _auditService.LogAuditAsync(
            "Settings",
            "SYSTEM_SETTING_UPDATED",
            "SystemSetting",
            updated.Id.ToString(),
            $"Updated system setting '{updated.Key}'.",
            cancellationToken: cancellationToken);

        return SuccessResponse(updated, "Platform setting updated.");
    }

    /// <summary>
    /// Lists configured platform and module feature flags.
    /// </summary>
    [HttpGet("feature-flags")]
    [HasPermission("Platform.Settings.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<FeatureFlagDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<FeatureFlagDto>>>> GetFeatureFlags(CancellationToken cancellationToken)
    {
        var flags = await _featureFlagService.GetAllAsync(cancellationToken);
        return SuccessResponse(flags, "Feature flags retrieved.");
    }
}

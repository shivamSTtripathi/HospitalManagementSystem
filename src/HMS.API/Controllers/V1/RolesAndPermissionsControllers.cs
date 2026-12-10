using Asp.Versioning;
using FluentValidation;
using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Enums;
using HMS.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.API.Controllers.V1;

/// <summary>
/// Manages system and custom roles and their permission mappings.
/// </summary>
[ApiVersion("1.0")]
[Authorize]
public sealed class RolesController : BaseApiController
{
    private readonly IRolePermissionService _roleService;
    private readonly IValidator<CreateRoleRequest> _createValidator;
    private readonly IValidator<UpdateRoleRequest> _updateValidator;

    public RolesController(
        IRolePermissionService roleService,
        IValidator<CreateRoleRequest> createValidator,
        IValidator<UpdateRoleRequest> updateValidator)
    {
        _roleService = roleService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    [HasPermission("Roles.Role.View")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<RoleSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<RoleSummaryDto>>>> GetRoles(
        [FromQuery] RoleListQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _roleService.GetRolesAsync(query, cancellationToken);
        return SuccessResponse(result, "Roles retrieved.");
    }

    [HttpGet("{id:guid}")]
    [HasPermission("Roles.Role.View")]
    [ProducesResponseType(typeof(ApiResponse<RoleDetailDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<RoleDetailDto>>> GetRoleById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var role = await _roleService.GetRoleByIdAsync(id, cancellationToken);
        return SuccessResponse(role, "Role details retrieved.");
    }

    [HttpPost]
    [HasPermission("Roles.Role.Create")]
    [ProducesResponseType(typeof(ApiResponse<RoleDetailDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<RoleDetailDto>>> CreateRole(
        [FromBody] CreateRoleRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        var created = await _roleService.CreateRoleAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetRoleById), new { id = created.Id, version = "1.0" }, created, "Custom role created.");
    }

    [HttpPut("{id:guid}")]
    [HasPermission("Roles.Role.Edit")]
    [ProducesResponseType(typeof(ApiResponse<RoleDetailDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<RoleDetailDto>>> UpdateRole(
        Guid id,
        [FromBody] UpdateRoleRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _updateValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        var updated = await _roleService.UpdateRoleAsync(id, request, cancellationToken);
        return SuccessResponse(updated, "Role updated.");
    }

    [HttpDelete("{id:guid}")]
    [HasPermission("Roles.Role.Delete")]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object?>>> DeleteRole(
        Guid id,
        CancellationToken cancellationToken)
    {
        await _roleService.DeleteRoleAsync(id, cancellationToken);
        return Ok(ApiResponse.Ok("Role deleted.", HttpContext.TraceIdentifier));
    }

    [HttpPut("{id:guid}/permissions")]
    [HasPermission("Permissions.Permission.Manage")]
    [ProducesResponseType(typeof(ApiResponse<RoleDetailDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<RoleDetailDto>>> AssignPermissions(
        Guid id,
        [FromBody] AssignRolePermissionsRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _roleService.AssignPermissionsToRoleAsync(id, request, cancellationToken);
        return SuccessResponse(updated, "Role permissions updated.");
    }
}

/// <summary>
/// Exposes granular permission catalog and role-permission matrix views.
/// </summary>
[ApiVersion("1.0")]
[Authorize]
public sealed class PermissionsController : BaseApiController
{
    private readonly IRolePermissionService _roleService;

    public PermissionsController(IRolePermissionService roleService)
    {
        _roleService = roleService;
    }

    [HttpGet]
    [HasPermission("Permissions.Permission.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PermissionGroupDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PermissionGroupDto>>>> GetPermissions(
        [FromQuery] string? search,
        [FromQuery] string? module,
        CancellationToken cancellationToken)
    {
        var groups = await _roleService.GetPermissionGroupsAsync(search, module, cancellationToken);
        return SuccessResponse(groups, "Permissions retrieved.");
    }

    [HttpGet("matrix")]
    [HasPermission("Permissions.Permission.View")]
    [ProducesResponseType(typeof(ApiResponse<PermissionMatrixDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PermissionMatrixDto>>> GetMatrix(
        [FromQuery] RoleCategory? category,
        CancellationToken cancellationToken)
    {
        var matrix = await _roleService.GetPermissionMatrixAsync(category, cancellationToken);
        return SuccessResponse(matrix, "Permission matrix retrieved.");
    }
}

using Asp.Versioning;
using FluentValidation;
using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.API.Controllers.V1;

/// <summary>
/// Manages user accounts, roles, user-level permission overrides, and hospital/branch/department scopes.
/// </summary>
[ApiVersion("1.0")]
[Authorize]
public sealed class UsersController : BaseApiController
{
    private readonly IUserManagementService _userService;
    private readonly IValidator<CreateUserRequest> _createValidator;
    private readonly IValidator<UpdateUserRequest> _updateValidator;

    public UsersController(
        IUserManagementService userService,
        IValidator<CreateUserRequest> createValidator,
        IValidator<UpdateUserRequest> updateValidator)
    {
        _userService = userService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    [HasPermission("Users.User.View")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<UserSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<UserSummaryDto>>>> GetUsers(
        [FromQuery] UserListQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _userService.GetUsersAsync(query, cancellationToken);
        return SuccessResponse(result, "Users retrieved.");
    }

    [HttpGet("{id:guid}")]
    [HasPermission("Users.User.View")]
    [ProducesResponseType(typeof(ApiResponse<UserDetailDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<UserDetailDto>>> GetUserById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var user = await _userService.GetUserByIdAsync(id, cancellationToken);
        return SuccessResponse(user, "User details retrieved.");
    }

    [HttpPost]
    [HasPermission("Users.User.Create")]
    [ProducesResponseType(typeof(ApiResponse<UserDetailDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<UserDetailDto>>> CreateUser(
        [FromBody] CreateUserRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        var created = await _userService.CreateUserAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetUserById), new { id = created.Id, version = "1.0" }, created, "User created successfully.");
    }

    [HttpPut("{id:guid}")]
    [HasPermission("Users.User.Edit")]
    [ProducesResponseType(typeof(ApiResponse<UserDetailDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<UserDetailDto>>> UpdateUser(
        Guid id,
        [FromBody] UpdateUserRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _updateValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        var updated = await _userService.UpdateUserAsync(id, request, cancellationToken);
        return SuccessResponse(updated, "User updated successfully.");
    }

    [HttpPatch("{id:guid}/status")]
    [HasPermission("Users.User.Deactivate")]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object?>>> SetUserStatus(
        Guid id,
        [FromBody] SetUserStatusRequest request,
        CancellationToken cancellationToken)
    {
        await _userService.SetUserStatusAsync(id, request, cancellationToken);
        return Ok(ApiResponse.Ok("User status updated.", HttpContext.TraceIdentifier));
    }

    [HttpPut("{id:guid}/roles")]
    [HasPermission("Users.User.AssignRole")]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object?>>> AssignRoles(
        Guid id,
        [FromBody] AssignUserRolesRequest request,
        CancellationToken cancellationToken)
    {
        await _userService.AssignRolesAsync(id, request, cancellationToken);
        return Ok(ApiResponse.Ok("User roles updated.", HttpContext.TraceIdentifier));
    }

    [HttpPut("{id:guid}/permissions")]
    [HasPermission("Users.User.AssignPermission")]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object?>>> AssignPermissions(
        Guid id,
        [FromBody] AssignUserPermissionsRequest request,
        CancellationToken cancellationToken)
    {
        await _userService.AssignUserPermissionsAsync(id, request, cancellationToken);
        return Ok(ApiResponse.Ok("User permissions updated.", HttpContext.TraceIdentifier));
    }

    [HttpPut("{id:guid}/scopes")]
    [HasPermission("Users.User.AssignScope")]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object?>>> AssignScopes(
        Guid id,
        [FromBody] AssignUserScopesRequest request,
        CancellationToken cancellationToken)
    {
        await _userService.AssignScopesAsync(id, request, cancellationToken);
        return Ok(ApiResponse.Ok("User hospital/branch/department scopes updated.", HttpContext.TraceIdentifier));
    }

    [HttpPost("{id:guid}/reset-password")]
    [HasPermission("Users.User.ResetPassword")]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object?>>> ResetUserPassword(
        Guid id,
        [FromBody] AdminResetUserPasswordRequest request,
        CancellationToken cancellationToken)
    {
        await _userService.AdminResetPasswordAsync(id, request, cancellationToken);
        return Ok(ApiResponse.Ok("User password reset successfully.", HttpContext.TraceIdentifier));
    }
}

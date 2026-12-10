using Asp.Versioning;
using FluentValidation;
using HMS.API.Extensions;
using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace HMS.API.Controllers.V1;

/// <summary>
/// Provides portal-specific authentication, JWT issuance, refresh token rotation, and password management.
/// </summary>
[ApiVersion("1.0")]
public sealed class AuthController : BaseApiController
{
    private readonly IAuthService _authService;
    private readonly ICurrentUserService _currentUser;
    private readonly IValidator<LoginRequest> _loginValidator;
    private readonly IValidator<ChangePasswordRequest> _changePasswordValidator;
    private readonly IValidator<ResetPasswordRequest> _resetPasswordValidator;

    public AuthController(
        IAuthService authService,
        ICurrentUserService currentUser,
        IValidator<LoginRequest> loginValidator,
        IValidator<ChangePasswordRequest> changePasswordValidator,
        IValidator<ResetPasswordRequest> resetPasswordValidator)
    {
        _authService = authService;
        _currentUser = currentUser;
        _loginValidator = loginValidator;
        _changePasswordValidator = changePasswordValidator;
        _resetPasswordValidator = resetPasswordValidator;
    }

    [HttpPost("login/super-admin")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthenticationExtensions.AuthRateLimitPolicy)]
    [ProducesResponseType(typeof(ApiResponse<AuthTokenResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AuthTokenResponse>>> LoginSuperAdmin(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateAsync(_loginValidator, request, cancellationToken);
        var result = await _authService.LoginAsync(request, UserPortalType.SuperAdmin, cancellationToken);
        return SuccessResponse(result, "Super Administrator authentication successful.");
    }

    [HttpPost("login/hospital-admin")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthenticationExtensions.AuthRateLimitPolicy)]
    [ProducesResponseType(typeof(ApiResponse<AuthTokenResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AuthTokenResponse>>> LoginHospitalAdmin(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateAsync(_loginValidator, request, cancellationToken);
        var result = await _authService.LoginAsync(request, UserPortalType.HospitalAdmin, cancellationToken);
        return SuccessResponse(result, "Hospital Administrator authentication successful.");
    }

    [HttpPost("login/staff")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthenticationExtensions.AuthRateLimitPolicy)]
    [ProducesResponseType(typeof(ApiResponse<AuthTokenResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AuthTokenResponse>>> LoginStaff(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateAsync(_loginValidator, request, cancellationToken);
        var result = await _authService.LoginAsync(request, UserPortalType.Staff, cancellationToken);
        return SuccessResponse(result, "Staff authentication successful.");
    }

    [HttpPost("login/patient")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthenticationExtensions.AuthRateLimitPolicy)]
    [ProducesResponseType(typeof(ApiResponse<AuthTokenResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AuthTokenResponse>>> LoginPatient(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateAsync(_loginValidator, request, cancellationToken);
        var result = await _authService.LoginAsync(request, UserPortalType.Patient, cancellationToken);
        return SuccessResponse(result, "Patient authentication successful.");
    }

    [HttpPost("refresh-token")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<AuthTokenResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AuthTokenResponse>>> RefreshToken(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.RefreshTokenAsync(request, cancellationToken);
        return SuccessResponse(result, "Access token refreshed.");
    }

    [HttpPost("revoke-token")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object?>>> RevokeToken(
        [FromBody] RevokeTokenRequest request,
        CancellationToken cancellationToken)
    {
        await _authService.RevokeTokenAsync(request, cancellationToken);
        return Ok(ApiResponse.Ok("Refresh token revoked.", HttpContext.TraceIdentifier));
    }

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object?>>> Logout(
        [FromBody] RefreshTokenRequest? request,
        CancellationToken cancellationToken)
    {
        await _authService.LogoutAsync(request?.RefreshToken, cancellationToken);
        return Ok(ApiResponse.Ok("Logged out successfully.", HttpContext.TraceIdentifier));
    }

    [HttpPost("change-password")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object?>>> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.UserGuidId.HasValue)
            throw new UnauthorizedAppException();

        await ValidateAsync(_changePasswordValidator, request, cancellationToken);
        await _authService.ChangePasswordAsync(_currentUser.UserGuidId.Value, request, cancellationToken);
        return Ok(ApiResponse.Ok("Password updated successfully.", HttpContext.TraceIdentifier));
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthenticationExtensions.AuthRateLimitPolicy)]
    [ProducesResponseType(typeof(ApiResponse<ForgotPasswordResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ForgotPasswordResponse>>> ForgotPassword(
        [FromBody] ForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _authService.ForgotPasswordAsync(request, cancellationToken);
        return SuccessResponse(response, response.Message);
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthenticationExtensions.AuthRateLimitPolicy)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object?>>> ResetPassword(
        [FromBody] ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateAsync(_resetPasswordValidator, request, cancellationToken);
        await _authService.ResetPasswordAsync(request, cancellationToken);
        return Ok(ApiResponse.Ok("Password reset completed.", HttpContext.TraceIdentifier));
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<AuthUserProfileDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AuthUserProfileDto>>> GetCurrentUser(CancellationToken cancellationToken)
    {
        if (!_currentUser.UserGuidId.HasValue)
            throw new UnauthorizedAppException();

        var profile = await _authService.GetCurrentUserProfileAsync(_currentUser.UserGuidId.Value, cancellationToken);
        return SuccessResponse(profile, "Current user profile retrieved.");
    }

    private static async Task ValidateAsync<T>(IValidator<T> validator, T instance, CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(instance, cancellationToken);
        if (!result.IsValid)
        {
            throw new ValidationAppException(result.Errors.Select(e => e.ErrorMessage));
        }
    }
}

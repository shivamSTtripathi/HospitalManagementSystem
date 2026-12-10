using HMS.Domain.Enums;

namespace HMS.Application.DTOs;

public sealed record LoginRequest(
    string Identifier,
    string Password,
    bool RememberMe = false);

public sealed record AuthUserProfileDto(
    Guid Id,
    string UserName,
    string Email,
    string FullName,
    string? EmployeeCode,
    UserPortalType UserCategory,
    bool MustChangePassword,
    DateTime? LastLoginAtUtc,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<UserHospitalScopeDto> Hospitals,
    IReadOnlyList<UserBranchScopeDto> Branches,
    IReadOnlyList<UserDepartmentScopeDto> Departments);

public sealed record AuthTokenResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    string TokenType,
    AuthUserProfileDto User);

public sealed record RefreshTokenRequest(string RefreshToken);

public sealed record RevokeTokenRequest(string RefreshToken, string? Reason = null);

public sealed record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword,
    string ConfirmNewPassword);

public sealed record ForgotPasswordRequest(string Email);

public sealed record ForgotPasswordResponse(
    string Message,
    string? ResetTokenForDevelopmentOnly = null);

public sealed record ResetPasswordRequest(
    string Email,
    string Token,
    string NewPassword,
    string ConfirmNewPassword);

public sealed record UserHospitalScopeDto(
    Guid HospitalId,
    string? HospitalCode,
    string? HospitalName,
    bool IsPrimary,
    bool IsActive);

public sealed record UserBranchScopeDto(
    Guid HospitalId,
    Guid BranchId,
    string? BranchCode,
    string? BranchName,
    bool IsPrimary,
    bool IsActive);

public sealed record UserDepartmentScopeDto(
    Guid HospitalId,
    Guid? BranchId,
    Guid DepartmentId,
    string? DepartmentCode,
    string? DepartmentName,
    bool IsPrimary,
    bool IsActive);

using HMS.Application.Common.Models;
using HMS.Domain.Enums;

namespace HMS.Application.DTOs;

public sealed class UserListQuery : PagedRequest
{
    public UserPortalType? UserCategory { get; set; }
    public bool? IsActive { get; set; }
    public Guid? HospitalId { get; set; }
    public string? RoleName { get; set; }
}

public sealed record UserSummaryDto(
    Guid Id,
    string UserName,
    string Email,
    string FullName,
    string? EmployeeCode,
    UserPortalType UserCategory,
    bool IsActive,
    bool IsLockedOut,
    DateTime? LastLoginAtUtc,
    IReadOnlyList<string> Roles,
    IReadOnlyList<Guid> HospitalIds);

public sealed record UserDetailDto(
    Guid Id,
    string UserName,
    string Email,
    string FullName,
    string? PhoneNumber,
    string? EmployeeCode,
    UserPortalType UserCategory,
    bool IsActive,
    bool EmailConfirmed,
    bool LockoutEnabled,
    DateTimeOffset? LockoutEnd,
    int AccessFailedCount,
    bool MustChangePassword,
    DateTime? LastLoginAtUtc,
    string? LastLoginIp,
    DateTime CreatedAtUtc,
    IReadOnlyList<RoleSummaryDto> Roles,
    IReadOnlyList<UserPermissionOverrideDto> ExplicitPermissions,
    IReadOnlyList<string> EffectivePermissions,
    IReadOnlyList<UserHospitalScopeDto> Hospitals,
    IReadOnlyList<UserBranchScopeDto> Branches,
    IReadOnlyList<UserDepartmentScopeDto> Departments);

public sealed record CreateUserRequest(
    string UserName,
    string Email,
    string FullName,
    string Password,
    UserPortalType UserCategory,
    string? PhoneNumber = null,
    string? EmployeeCode = null,
    bool MustChangePassword = true,
    IReadOnlyList<Guid>? RoleIds = null,
    IReadOnlyList<HospitalScopeInput>? Hospitals = null,
    IReadOnlyList<BranchScopeInput>? Branches = null,
    IReadOnlyList<DepartmentScopeInput>? Departments = null);

public sealed record UpdateUserRequest(
    string FullName,
    string Email,
    string? PhoneNumber = null,
    string? EmployeeCode = null,
    bool IsActive = true,
    bool MustChangePassword = false);

public sealed record SetUserStatusRequest(bool IsActive, string? Reason = null);

public sealed record AssignUserRolesRequest(
    IReadOnlyList<Guid> RoleIds,
    Guid? HospitalId = null);

public sealed record UserPermissionOverrideInput(
    Guid PermissionId,
    bool IsGranted,
    Guid? HospitalId = null,
    string? Reason = null,
    DateTime? ExpiresAtUtc = null);

public sealed record AssignUserPermissionsRequest(
    IReadOnlyList<UserPermissionOverrideInput> Permissions);

public sealed record UserPermissionOverrideDto(
    Guid PermissionId,
    string PermissionCode,
    string Module,
    bool IsGranted,
    Guid? HospitalId,
    string? Reason,
    DateTime? ExpiresAtUtc);

public sealed record HospitalScopeInput(
    Guid HospitalId,
    string? HospitalCode,
    string? HospitalName,
    bool IsPrimary = false);

public sealed record BranchScopeInput(
    Guid HospitalId,
    Guid BranchId,
    string? BranchCode,
    string? BranchName,
    bool IsPrimary = false);

public sealed record DepartmentScopeInput(
    Guid HospitalId,
    Guid? BranchId,
    Guid DepartmentId,
    string? DepartmentCode,
    string? DepartmentName,
    bool IsPrimary = false);

public sealed record AssignUserScopesRequest(
    IReadOnlyList<HospitalScopeInput> Hospitals,
    IReadOnlyList<BranchScopeInput>? Branches = null,
    IReadOnlyList<DepartmentScopeInput>? Departments = null);

public sealed record AdminResetUserPasswordRequest(
    string NewPassword,
    bool MustChangePassword = true);

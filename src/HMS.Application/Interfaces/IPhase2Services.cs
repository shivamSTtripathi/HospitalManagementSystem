using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Domain.Enums;

namespace HMS.Application.Interfaces;

public interface IAuditService
{
    Task LogAuditAsync(
        string module,
        string action,
        string entityType,
        string? entityId,
        string description,
        AuditActionStatus status = AuditActionStatus.Success,
        Guid? hospitalId = null,
        Guid? branchId = null,
        string? oldValuesJson = null,
        string? newValuesJson = null,
        Guid? explicitActorUserId = null,
        string? explicitActorUserName = null,
        CancellationToken cancellationToken = default);

    Task LogAuthenticationAsync(
        AuthEventType eventType,
        bool isSuccess,
        Guid? userId = null,
        string? userNameAttempted = null,
        UserPortalType? portalType = null,
        string? failureReason = null,
        string? ipAddress = null,
        string? userAgent = null,
        CancellationToken cancellationToken = default);

    Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(AuditLogQuery query, CancellationToken cancellationToken = default);
    Task<PagedResult<AuthenticationLogDto>> GetAuthenticationLogsAsync(AuthLogQuery query, CancellationToken cancellationToken = default);
}

public interface IPermissionEvaluator
{
    Task<IReadOnlyList<string>> GetEffectivePermissionsAsync(
        Guid userId,
        Guid? hospitalId = null,
        CancellationToken cancellationToken = default);

    Task<bool> HasPermissionAsync(
        Guid userId,
        string permissionCode,
        Guid? hospitalId = null,
        CancellationToken cancellationToken = default);
}

public interface ITenantScopeService
{
    Task EnsureHospitalAccessAsync(Guid hospitalId, string operationContext, CancellationToken cancellationToken = default);
    Task EnsureBranchAccessAsync(Guid hospitalId, Guid branchId, string operationContext, CancellationToken cancellationToken = default);
    Task EnsureDepartmentAccessAsync(Guid hospitalId, Guid departmentId, string operationContext, CancellationToken cancellationToken = default);
}

public interface IAuthService
{
    Task<AuthTokenResponse> LoginAsync(LoginRequest request, UserPortalType expectedPortal, CancellationToken cancellationToken = default);
    Task<AuthUserProfileDto> ValidateCookieLoginAsync(LoginRequest request, UserPortalType expectedPortal, CancellationToken cancellationToken = default);
    Task<AuthTokenResponse> RefreshTokenAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default);
    Task RevokeTokenAsync(RevokeTokenRequest request, CancellationToken cancellationToken = default);
    Task LogoutAsync(string? refreshToken = null, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken = default);
    Task<ForgotPasswordResponse> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
    Task<AuthUserProfileDto> GetCurrentUserProfileAsync(Guid userId, CancellationToken cancellationToken = default);
}

public interface IUserManagementService
{
    Task<PagedResult<UserSummaryDto>> GetUsersAsync(UserListQuery query, CancellationToken cancellationToken = default);
    Task<UserDetailDto> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserDetailDto> CreateUserAsync(CreateUserRequest request, CancellationToken cancellationToken = default);
    Task<UserDetailDto> UpdateUserAsync(Guid userId, UpdateUserRequest request, CancellationToken cancellationToken = default);
    Task SetUserStatusAsync(Guid userId, SetUserStatusRequest request, CancellationToken cancellationToken = default);
    Task AssignRolesAsync(Guid userId, AssignUserRolesRequest request, CancellationToken cancellationToken = default);
    Task AssignUserPermissionsAsync(Guid userId, AssignUserPermissionsRequest request, CancellationToken cancellationToken = default);
    Task AssignScopesAsync(Guid userId, AssignUserScopesRequest request, CancellationToken cancellationToken = default);
    Task AdminResetPasswordAsync(Guid userId, AdminResetUserPasswordRequest request, CancellationToken cancellationToken = default);
}

public interface IRolePermissionService
{
    Task<PagedResult<RoleSummaryDto>> GetRolesAsync(RoleListQuery query, CancellationToken cancellationToken = default);
    Task<RoleDetailDto> GetRoleByIdAsync(Guid roleId, CancellationToken cancellationToken = default);
    Task<RoleDetailDto> CreateRoleAsync(CreateRoleRequest request, CancellationToken cancellationToken = default);
    Task<RoleDetailDto> UpdateRoleAsync(Guid roleId, UpdateRoleRequest request, CancellationToken cancellationToken = default);
    Task DeleteRoleAsync(Guid roleId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PermissionGroupDto>> GetPermissionGroupsAsync(string? search = null, string? module = null, CancellationToken cancellationToken = default);
    Task<PermissionMatrixDto> GetPermissionMatrixAsync(RoleCategory? category = null, CancellationToken cancellationToken = default);
    Task<RoleDetailDto> AssignPermissionsToRoleAsync(Guid roleId, AssignRolePermissionsRequest request, CancellationToken cancellationToken = default);
}

public interface IDashboardService
{
    Task<SuperAdminDashboardDto> GetSuperAdminDashboardAsync(CancellationToken cancellationToken = default);
    Task<HospitalAdminDashboardDto> GetHospitalAdminDashboardAsync(Guid? hospitalId = null, CancellationToken cancellationToken = default);
    Task<StaffDashboardDto> GetStaffDashboardAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<PatientDashboardDto> GetPatientDashboardAsync(Guid userId, CancellationToken cancellationToken = default);
}

public interface ISuperAdminProvisioningService
{
    Task<Guid> ProvisionInitialSuperAdminAsync(
        string userName,
        string email,
        string fullName,
        string password,
        CancellationToken cancellationToken = default);
}

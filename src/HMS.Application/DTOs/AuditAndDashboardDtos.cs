using HMS.Application.Common.Models;
using HMS.Domain.Enums;

namespace HMS.Application.DTOs;

public sealed class AuditLogQuery : PagedRequest
{
    public Guid? ActorUserId { get; set; }
    public Guid? HospitalId { get; set; }
    public string? Module { get; set; }
    public string? Action { get; set; }
    public AuditActionStatus? Status { get; set; }
    public DateTime? FromUtc { get; set; }
    public DateTime? ToUtc { get; set; }
}

public sealed class AuthLogQuery : PagedRequest
{
    public Guid? UserId { get; set; }
    public AuthEventType? EventType { get; set; }
    public UserPortalType? PortalType { get; set; }
    public bool? IsSuccess { get; set; }
    public DateTime? FromUtc { get; set; }
    public DateTime? ToUtc { get; set; }
}

public sealed record AuditLogDto(
    long Id,
    Guid? ActorUserId,
    string? ActorUserName,
    string? ActorRoles,
    Guid? HospitalId,
    Guid? BranchId,
    string Module,
    string Action,
    string EntityType,
    string? EntityId,
    string Description,
    AuditActionStatus Status,
    string? IpAddress,
    string? TraceId,
    DateTime CreatedAtUtc);

public sealed record AuthenticationLogDto(
    long Id,
    Guid? UserId,
    string? UserNameAttempted,
    AuthEventType EventType,
    UserPortalType? PortalType,
    bool IsSuccess,
    string? FailureReason,
    string? IpAddress,
    string? TraceId,
    DateTime CreatedAtUtc);

public sealed record SuperAdminDashboardDto(
    int TotalUsers,
    int ActiveUsers,
    int LockedUsers,
    int TotalRoles,
    int SystemRolesCount,
    int CustomRolesCount,
    int TotalPermissions,
    int DistinctAssignedHospitalsCount,
    int RecentSuccessfulLogins24h,
    int RecentFailedLogins24h,
    int RecentAuditEvents24h,
    int RecentErrorLogs24h,
    IReadOnlyList<FeatureFlagDto> FeatureFlags,
    IReadOnlyList<AuditLogDto> RecentAuditLogs);

public sealed record HospitalAdminDashboardDto(
    Guid? ActiveHospitalId,
    int HospitalUsersCount,
    int ActiveHospitalUsersCount,
    int LockedHospitalUsersCount,
    int HospitalBranchesAssignedCount,
    int HospitalDepartmentsAssignedCount,
    int HospitalCustomRolesCount,
    int RecentHospitalAuditEvents24h,
    IReadOnlyList<UserSummaryDto> RecentUsers,
    IReadOnlyList<AuditLogDto> RecentAuditLogs);

public sealed record StaffDashboardDto(
    Guid UserId,
    string FullName,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> EffectivePermissions,
    IReadOnlyList<UserHospitalScopeDto> Hospitals,
    IReadOnlyList<UserBranchScopeDto> Branches,
    IReadOnlyList<UserDepartmentScopeDto> Departments,
    DateTime? LastLoginAtUtc,
    IReadOnlyList<AuthenticationLogDto> RecentOwnLogins);

public sealed record PatientDashboardDto(
    Guid UserId,
    string FullName,
    string Email,
    DateTime? LastLoginAtUtc,
    IReadOnlyList<string> EffectivePermissions,
    IReadOnlyList<AuthenticationLogDto> RecentOwnLogins);

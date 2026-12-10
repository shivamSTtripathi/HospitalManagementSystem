using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services;

/// <summary>
/// Computes real database-driven statistics for the 4 Phase 2 role dashboards.
/// Never returns hardcoded counts or fabricated placeholder metrics.
/// </summary>
public sealed class DashboardService : IDashboardService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly IPermissionEvaluator _permissionEvaluator;
    private readonly ITenantScopeService _tenantScopeService;
    private readonly IDateTimeProvider _dateTimeProvider;

    public DashboardService(
        IApplicationDbContext dbContext,
        ICurrentUserService currentUser,
        IPermissionEvaluator permissionEvaluator,
        ITenantScopeService tenantScopeService,
        IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _permissionEvaluator = permissionEvaluator;
        _tenantScopeService = tenantScopeService;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<SuperAdminDashboardDto> GetSuperAdminDashboardAsync(CancellationToken cancellationToken = default)
    {
        var utcNow = _dateTimeProvider.UtcNow;
        var since24h = utcNow.AddHours(-24);

        var totalUsers = await _dbContext.Users.CountAsync(cancellationToken);
        var activeUsers = await _dbContext.Users.CountAsync(u => u.IsActive, cancellationToken);
        var lockedUsers = await _dbContext.Users.CountAsync(u => u.LockoutEnd != null && u.LockoutEnd > utcNow, cancellationToken);

        var totalRoles = await _dbContext.Roles.CountAsync(cancellationToken);
        var systemRoles = await _dbContext.Roles.CountAsync(r => r.IsSystemRole, cancellationToken);
        var customRoles = totalRoles - systemRoles;

        var totalPermissions = await _dbContext.Permissions.CountAsync(cancellationToken);
        var distinctHospitals = await _dbContext.UserHospitalAssignments
            .Where(h => h.IsActive)
            .Select(h => h.HospitalId)
            .Distinct()
            .CountAsync(cancellationToken);

        var recentSuccessLogins = await _dbContext.AuthenticationLogs
            .CountAsync(l => l.CreatedAtUtc >= since24h && l.IsSuccess && l.EventType == Domain.Enums.AuthEventType.LoginSuccess, cancellationToken);

        var recentFailedLogins = await _dbContext.AuthenticationLogs
            .CountAsync(l => l.CreatedAtUtc >= since24h && !l.IsSuccess, cancellationToken);

        var recentAudits = await _dbContext.AuditLogs
            .CountAsync(a => a.CreatedAtUtc >= since24h, cancellationToken);

        var recentErrors = await _dbContext.ErrorLogs
            .CountAsync(e => e.CreatedAtUtc >= since24h, cancellationToken);

        var flags = await _dbContext.FeatureFlags
            .AsNoTracking()
            .OrderBy(f => f.Code)
            .Select(f => new FeatureFlagDto(f.Id, f.Code, f.Name, f.IsEnabled, f.Scope, f.Description))
            .ToListAsync(cancellationToken);

        var recentLogs = await _dbContext.AuditLogs
            .AsNoTracking()
            .OrderByDescending(a => a.CreatedAtUtc)
            .ThenByDescending(a => a.Id)
            .Take(10)
            .Select(a => new AuditLogDto(
                a.Id, a.ActorUserId, a.ActorUserName, a.ActorRoles,
                a.HospitalId, a.BranchId, a.Module, a.Action, a.EntityType,
                a.EntityId, a.Description, a.Status, a.IpAddress, a.TraceId, a.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new SuperAdminDashboardDto(
            totalUsers,
            activeUsers,
            lockedUsers,
            totalRoles,
            systemRoles,
            customRoles,
            totalPermissions,
            distinctHospitals,
            recentSuccessLogins,
            recentFailedLogins,
            recentAudits,
            recentErrors,
            flags,
            recentLogs);
    }

    public async Task<HospitalAdminDashboardDto> GetHospitalAdminDashboardAsync(Guid? hospitalId = null, CancellationToken cancellationToken = default)
    {
        var targetHospitalId = hospitalId ?? _currentUser.HospitalId ?? _currentUser.AssignedHospitalIds.FirstOrDefault();

        if (targetHospitalId == Guid.Empty)
        {
            if (!_currentUser.IsSuperAdmin)
            {
                throw new ForbiddenException("No active hospital assignment was found for this administrator.");
            }

            return new HospitalAdminDashboardDto(null, 0, 0, 0, 0, 0, 0, 0, [], []);
        }

        await _tenantScopeService.EnsureHospitalAccessAsync(targetHospitalId, "HospitalAdminDashboard", cancellationToken);

        var utcNow = _dateTimeProvider.UtcNow;
        var since24h = utcNow.AddHours(-24);

        var scopedUserIdsQuery = _dbContext.UserHospitalAssignments
            .Where(h => h.IsActive && h.HospitalId == targetHospitalId)
            .Select(h => h.UserId)
            .Distinct();

        var hospitalUsers = await _dbContext.Users
            .AsNoTracking()
            .Where(u => scopedUserIdsQuery.Contains(u.Id))
            .Select(u => new
            {
                u.Id,
                u.UserName,
                u.Email,
                u.FullName,
                u.EmployeeCode,
                u.UserCategory,
                u.IsActive,
                u.LockoutEnd,
                u.LastLoginAtUtc,
                u.CreatedAtUtc,
                Roles = u.UserRoles.Select(ur => ur.Role.Name ?? string.Empty).ToList(),
                Hospitals = u.HospitalAssignments.Where(h => h.IsActive).Select(h => h.HospitalId).ToList()
            })
            .ToListAsync(cancellationToken);

        var totalUsers = hospitalUsers.Count;
        var activeUsers = hospitalUsers.Count(u => u.IsActive);
        var lockedUsers = hospitalUsers.Count(u => u.LockoutEnd != null && u.LockoutEnd > utcNow);

        var branchesCount = await _dbContext.UserBranchAssignments
            .Where(b => b.IsActive && b.HospitalId == targetHospitalId)
            .Select(b => b.BranchId)
            .Distinct()
            .CountAsync(cancellationToken);

        var departmentsCount = await _dbContext.UserDepartmentAssignments
            .Where(d => d.IsActive && d.HospitalId == targetHospitalId)
            .Select(d => d.DepartmentId)
            .Distinct()
            .CountAsync(cancellationToken);

        var customRolesCount = await _dbContext.Roles
            .CountAsync(r => !r.IsSystemRole && r.HospitalId == targetHospitalId, cancellationToken);

        var recentAuditCount = await _dbContext.AuditLogs
            .CountAsync(a => a.HospitalId == targetHospitalId && a.CreatedAtUtc >= since24h, cancellationToken);

        var recentUsers = hospitalUsers
            .OrderByDescending(u => u.CreatedAtUtc)
            .Take(8)
            .Select(u => new UserSummaryDto(
                u.Id,
                u.UserName ?? string.Empty,
                u.Email ?? string.Empty,
                u.FullName,
                u.EmployeeCode,
                u.UserCategory,
                u.IsActive,
                u.LockoutEnd.HasValue && u.LockoutEnd > utcNow,
                u.LastLoginAtUtc,
                u.Roles,
                u.Hospitals))
            .ToList();

        var recentLogs = await _dbContext.AuditLogs
            .AsNoTracking()
            .Where(a => a.HospitalId == targetHospitalId)
            .OrderByDescending(a => a.CreatedAtUtc)
            .ThenByDescending(a => a.Id)
            .Take(10)
            .Select(a => new AuditLogDto(
                a.Id, a.ActorUserId, a.ActorUserName, a.ActorRoles,
                a.HospitalId, a.BranchId, a.Module, a.Action, a.EntityType,
                a.EntityId, a.Description, a.Status, a.IpAddress, a.TraceId, a.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new HospitalAdminDashboardDto(
            targetHospitalId,
            totalUsers,
            activeUsers,
            lockedUsers,
            branchesCount,
            departmentsCount,
            customRolesCount,
            recentAuditCount,
            recentUsers,
            recentLogs);
    }

    public async Task<StaffDashboardDto> GetStaffDashboardAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users
            .AsNoTracking()
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .Include(u => u.HospitalAssignments)
            .Include(u => u.BranchAssignments)
            .Include(u => u.DepartmentAssignments)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
            throw new NotFoundException("User", userId);

        var effectivePermissions = await _permissionEvaluator.GetEffectivePermissionsAsync(userId, _currentUser.HospitalId, cancellationToken);

        var recentLogins = await _dbContext.AuthenticationLogs
            .AsNoTracking()
            .Where(l => l.UserId == userId)
            .OrderByDescending(l => l.CreatedAtUtc)
            .Take(10)
            .Select(l => new AuthenticationLogDto(
                l.Id, l.UserId, l.UserNameAttempted, l.EventType, l.PortalType,
                l.IsSuccess, l.FailureReason, l.IpAddress, l.TraceId, l.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new StaffDashboardDto(
            user.Id,
            user.FullName,
            user.UserRoles.Select(ur => ur.Role.Name ?? string.Empty).OrderBy(n => n).ToList(),
            effectivePermissions,
            user.HospitalAssignments.Where(h => h.IsActive).Select(h => new UserHospitalScopeDto(h.HospitalId, h.HospitalCode, h.HospitalName, h.IsPrimary, h.IsActive)).ToList(),
            user.BranchAssignments.Where(b => b.IsActive).Select(b => new UserBranchScopeDto(b.HospitalId, b.BranchId, b.BranchCode, b.BranchName, b.IsPrimary, b.IsActive)).ToList(),
            user.DepartmentAssignments.Where(d => d.IsActive).Select(d => new UserDepartmentScopeDto(d.HospitalId, d.BranchId, d.DepartmentId, d.DepartmentCode, d.DepartmentName, d.IsPrimary, d.IsActive)).ToList(),
            user.LastLoginAtUtc,
            recentLogins);
    }

    public async Task<PatientDashboardDto> GetPatientDashboardAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
            throw new NotFoundException("User", userId);

        var effectivePermissions = await _permissionEvaluator.GetEffectivePermissionsAsync(userId, null, cancellationToken);

        var recentLogins = await _dbContext.AuthenticationLogs
            .AsNoTracking()
            .Where(l => l.UserId == userId)
            .OrderByDescending(l => l.CreatedAtUtc)
            .Take(10)
            .Select(l => new AuthenticationLogDto(
                l.Id, l.UserId, l.UserNameAttempted, l.EventType, l.PortalType,
                l.IsSuccess, l.FailureReason, l.IpAddress, l.TraceId, l.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PatientDashboardDto(
            user.Id,
            user.FullName,
            user.Email ?? string.Empty,
            user.LastLoginAtUtc,
            effectivePermissions,
            recentLogins);
    }
}

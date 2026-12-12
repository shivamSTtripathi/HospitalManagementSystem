using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Constants;
using HMS.Domain.Entities.Identity;
using HMS.Domain.Enums;
using HMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HMS.Infrastructure.Services.Identity;

public sealed class UserManagementService : IUserManagementService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly HmsDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly IPermissionEvaluator _permissionEvaluator;
    private readonly ITenantScopeService _tenantScopeService;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTimeProvider;

    public UserManagementService(
        UserManager<AppUser> userManager,
        HmsDbContext dbContext,
        ICurrentUserService currentUser,
        IPermissionEvaluator permissionEvaluator,
        ITenantScopeService tenantScopeService,
        IAuditService auditService,
        IDateTimeProvider dateTimeProvider)
    {
        _userManager = userManager;
        _dbContext = dbContext;
        _currentUser = currentUser;
        _permissionEvaluator = permissionEvaluator;
        _tenantScopeService = tenantScopeService;
        _auditService = auditService;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<PagedResult<UserSummaryDto>> GetUsersAsync(UserListQuery query, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Users.AsNoTracking();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(u => u.UserCategory != UserPortalType.SuperAdmin &&
                             u.HospitalAssignments.Any(h => h.IsActive && allowedHospitals.Contains(h.HospitalId)));
        }
        else if (query.HospitalId.HasValue)
        {
            q = q.Where(u => u.HospitalAssignments.Any(h => h.IsActive && h.HospitalId == query.HospitalId.Value));
        }

        if (query.UserCategory.HasValue)
            q = q.Where(u => u.UserCategory == query.UserCategory.Value);

        if (query.IsActive.HasValue)
            q = q.Where(u => u.IsActive == query.IsActive.Value);

        if (!string.IsNullOrWhiteSpace(query.RoleName))
        {
            var roleFilter = query.RoleName.Trim().ToUpperInvariant();
            q = q.Where(u => u.UserRoles.Any(ur => ur.Role.NormalizedName == roleFilter));
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(u =>
                u.FullName.Contains(term) ||
                (u.UserName != null && u.UserName.Contains(term)) ||
                (u.Email != null && u.Email.Contains(term)) ||
                (u.EmployeeCode != null && u.EmployeeCode.Contains(term)));
        }

        var total = await q.CountAsync(cancellationToken);
        var utcNow = _dateTimeProvider.UtcNow;

        var items = await q
            .OrderBy(u => u.FullName)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(u => new UserSummaryDto(
                u.Id,
                u.UserName ?? string.Empty,
                u.Email ?? string.Empty,
                u.FullName,
                u.EmployeeCode,
                u.UserCategory,
                u.IsActive,
                u.LockoutEnd != null && u.LockoutEnd > utcNow,
                u.LastLoginAtUtc,
                u.UserRoles.Where(ur => !ur.Role.IsDeleted).Select(ur => ur.Role.Name ?? string.Empty).OrderBy(n => n).ToList(),
                u.HospitalAssignments.Where(h => h.IsActive).Select(h => h.HospitalId).ToList()))
            .ToListAsync(cancellationToken);

        return new PagedResult<UserSummaryDto>
        {
            Items = items,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<UserDetailDto> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users
            .AsNoTracking()
            .Include(u => u.HospitalAssignments)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
            throw new NotFoundException("User", userId);

        await EnsureCanAccessTargetUserAsync(user, "ViewUser", cancellationToken);

        var primaryHospitalId = user.HospitalAssignments.FirstOrDefault(h => h.IsActive && h.IsPrimary)?.HospitalId
                                ?? user.HospitalAssignments.FirstOrDefault(h => h.IsActive)?.HospitalId;

        var effectivePermissions = await _permissionEvaluator.GetEffectivePermissionsAsync(user.Id, primaryHospitalId, cancellationToken);

        var roleRows = await _dbContext.UserRoles
            .AsNoTracking()
            .Where(ur => ur.UserId == user.Id && !ur.Role.IsDeleted)
            .Select(ur => new
            {
                ur.Role.Id,
                Name = ur.Role.Name ?? string.Empty,
                ur.Role.Description,
                ur.Role.Category,
                ur.Role.IsSystemRole,
                ur.Role.IsPlatformRole,
                ur.Role.HospitalId
            })
            .ToListAsync(cancellationToken);

        var roleIds = roleRows.Select(r => r.Id).ToList();
        var permCounts = roleIds.Count == 0
            ? new Dictionary<Guid, int>()
            : await _dbContext.RolePermissions
                .AsNoTracking()
                .Where(rp => roleIds.Contains(rp.RoleId))
                .GroupBy(rp => rp.RoleId)
                .Select(g => new { RoleId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.RoleId, x => x.Count, cancellationToken);

        var roles = roleRows
            .Select(r => new RoleSummaryDto(
                r.Id,
                r.Name,
                r.Description,
                r.Category,
                r.IsSystemRole,
                r.IsPlatformRole,
                r.HospitalId,
                permCounts.GetValueOrDefault(r.Id),
                0))
            .OrderBy(r => r.Name)
            .ToList();

        var explicitPerms = await _dbContext.UserPermissions
            .AsNoTracking()
            .Where(up => up.UserId == user.Id && !up.Permission.IsDeleted)
            .OrderBy(up => up.Permission.Code)
            .Select(up => new UserPermissionOverrideDto(
                up.PermissionId,
                up.Permission.Code,
                up.Permission.Module,
                up.IsGranted,
                up.HospitalId,
                up.Reason,
                up.ExpiresAtUtc))
            .ToListAsync(cancellationToken);

        var hospitals = user.HospitalAssignments
            .Where(h => h.IsActive)
            .Select(h => new UserHospitalScopeDto(h.HospitalId, h.HospitalCode, h.HospitalName, h.IsPrimary, h.IsActive))
            .ToList();

        var branches = await _dbContext.UserBranchAssignments
            .AsNoTracking()
            .Where(b => b.UserId == user.Id && b.IsActive)
            .Select(b => new UserBranchScopeDto(b.HospitalId, b.BranchId, b.BranchCode, b.BranchName, b.IsPrimary, b.IsActive))
            .ToListAsync(cancellationToken);

        var departments = await _dbContext.UserDepartmentAssignments
            .AsNoTracking()
            .Where(d => d.UserId == user.Id && d.IsActive)
            .Select(d => new UserDepartmentScopeDto(d.HospitalId, d.BranchId, d.DepartmentId, d.DepartmentCode, d.DepartmentName, d.IsPrimary, d.IsActive))
            .ToListAsync(cancellationToken);

        return new UserDetailDto(
            user.Id,
            user.UserName ?? string.Empty,
            user.Email ?? string.Empty,
            user.FullName,
            user.PhoneNumber,
            user.EmployeeCode,
            user.UserCategory,
            user.IsActive,
            user.EmailConfirmed,
            user.LockoutEnabled,
            user.LockoutEnd,
            user.AccessFailedCount,
            user.MustChangePassword,
            user.LastLoginAtUtc,
            user.LastLoginIp,
            user.CreatedAtUtc,
            roles,
            explicitPerms,
            effectivePermissions,
            hospitals,
            branches,
            departments);
    }

    public async Task<UserDetailDto> CreateUserAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsSuperAdmin)
        {
            if (request.UserCategory == UserPortalType.SuperAdmin)
            {
                await _auditService.LogAuditAsync(
                    "Users",
                    "PRIVILEGE_ESCALATION_DENIED",
                    "User",
                    null,
                    "Blocked non-SuperAdmin attempt to create a SuperAdmin account.",
                    AuditActionStatus.Denied,
                    cancellationToken: cancellationToken);
                throw new ForbiddenException("Only a Super Administrator may create platform-level SuperAdmin accounts.");
            }

            if (request.Hospitals is null || request.Hospitals.Count == 0)
            {
                throw new ValidationAppException(["At least one hospital assignment is required when creating hospital or staff users."]);
            }
        }

        if (request.Hospitals is { Count: > 0 })
        {
            foreach (var h in request.Hospitals)
            {
                await _tenantScopeService.EnsureHospitalAccessAsync(h.HospitalId, "CreateUser", cancellationToken);
            }
        }

        var normalizedEmail = request.Email.Trim();
        var normalizedUserName = request.UserName.Trim();

        if (await _userManager.FindByNameAsync(normalizedUserName) is not null)
            throw new ConflictException($"Username '{normalizedUserName}' is already taken.", "DUPLICATE_USERNAME");

        if (await _userManager.FindByEmailAsync(normalizedEmail) is not null)
            throw new ConflictException($"Email '{normalizedEmail}' is already registered.", "DUPLICATE_EMAIL");

        var user = new AppUser
        {
            UserName = normalizedUserName,
            Email = normalizedEmail,
            FullName = request.FullName.Trim(),
            PhoneNumber = request.PhoneNumber?.Trim(),
            EmployeeCode = string.IsNullOrWhiteSpace(request.EmployeeCode) ? null : request.EmployeeCode.Trim(),
            UserCategory = request.UserCategory,
            IsActive = true,
            EmailConfirmed = true,
            LockoutEnabled = true,
            MustChangePassword = request.MustChangePassword
        };

        var strategy = _dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            var createResult = await _userManager.CreateAsync(user, request.Password);
            if (!createResult.Succeeded)
            {
                throw new ValidationAppException(createResult.Errors.Select(e => e.Description));
            }

            if (request.Hospitals is { Count: > 0 })
            {
                ApplyScopeAssignments(user.Id, request.Hospitals, request.Branches, request.Departments);
            }

            if (request.RoleIds is { Count: > 0 })
            {
                var primaryHospitalId = request.Hospitals?.FirstOrDefault(h => h.IsPrimary)?.HospitalId
                                        ?? request.Hospitals?.FirstOrDefault()?.HospitalId;
                await ApplyUserRolesAsync(user.Id, request.RoleIds, primaryHospitalId, cancellationToken);
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });

        await _auditService.LogAuditAsync(
            "Users",
            "USER_CREATED",
            "User",
            user.Id.ToString(),
            $"Created user '{user.UserName}' ({user.UserCategory}).",
            AuditActionStatus.Success,
            hospitalId: request.Hospitals?.FirstOrDefault()?.HospitalId,
            cancellationToken: cancellationToken);

        return await GetUserByIdAsync(user.Id, cancellationToken);
    }

    public async Task<UserDetailDto> UpdateUserAsync(Guid userId, UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users
            .Include(u => u.HospitalAssignments)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
            throw new NotFoundException("User", userId);

        await EnsureCanAccessTargetUserAsync(user, "UpdateUser", cancellationToken);

        var normalizedEmail = request.Email.Trim();
        var emailOwner = await _userManager.FindByEmailAsync(normalizedEmail);
        if (emailOwner is not null && emailOwner.Id != user.Id)
            throw new ConflictException($"Email '{normalizedEmail}' is already registered.", "DUPLICATE_EMAIL");

        user.FullName = request.FullName.Trim();
        user.Email = normalizedEmail;
        user.NormalizedEmail = _userManager.NormalizeEmail(normalizedEmail);
        user.PhoneNumber = request.PhoneNumber?.Trim();
        user.EmployeeCode = string.IsNullOrWhiteSpace(request.EmployeeCode) ? null : request.EmployeeCode.Trim();
        user.IsActive = request.IsActive;
        user.MustChangePassword = request.MustChangePassword;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            throw new ValidationAppException(result.Errors.Select(e => e.Description));

        await _auditService.LogAuditAsync(
            "Users",
            "USER_UPDATED",
            "User",
            user.Id.ToString(),
            $"Updated user '{user.UserName}'.",
            AuditActionStatus.Success,
            hospitalId: user.HospitalAssignments.FirstOrDefault(h => h.IsActive)?.HospitalId,
            cancellationToken: cancellationToken);

        return await GetUserByIdAsync(user.Id, cancellationToken);
    }

    public async Task SetUserStatusAsync(Guid userId, SetUserStatusRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users
            .Include(u => u.HospitalAssignments)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
            throw new NotFoundException("User", userId);

        await EnsureCanAccessTargetUserAsync(user, "SetUserStatus", cancellationToken);

        if (_currentUser.UserGuidId == user.Id && !request.IsActive)
            throw new ConflictException("You cannot deactivate your own currently active account.", "SELF_DEACTIVATION_BLOCKED");

        user.IsActive = request.IsActive;
        await _userManager.UpdateAsync(user);

        if (!request.IsActive)
        {
            var tokens = await _dbContext.RefreshTokens
                .Where(rt => rt.UserId == user.Id && rt.RevokedAtUtc == null)
                .ToListAsync(cancellationToken);

            foreach (var token in tokens)
            {
                token.RevokedAtUtc = _dateTimeProvider.UtcNow;
                token.RevokedReason = "Account deactivated";
            }
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        await _auditService.LogAuditAsync(
            "Users",
            request.IsActive ? "USER_ACTIVATED" : "USER_DEACTIVATED",
            "User",
            user.Id.ToString(),
            $"{(request.IsActive ? "Activated" : "Deactivated")} user '{user.UserName}'. Reason: {request.Reason ?? "N/A"}",
            AuditActionStatus.Success,
            hospitalId: user.HospitalAssignments.FirstOrDefault(h => h.IsActive)?.HospitalId,
            cancellationToken: cancellationToken);
    }

    public async Task AssignRolesAsync(Guid userId, AssignUserRolesRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users
            .Include(u => u.HospitalAssignments)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
            throw new NotFoundException("User", userId);

        await EnsureCanAccessTargetUserAsync(user, "AssignRoles", cancellationToken);

        await ApplyUserRolesAsync(userId, request.RoleIds, request.HospitalId, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "Users",
            "USER_ROLES_ASSIGNED",
            "User",
            user.Id.ToString(),
            $"Updated role assignments for user '{user.UserName}' ({request.RoleIds.Count} role(s)).",
            AuditActionStatus.Success,
            hospitalId: request.HospitalId ?? user.HospitalAssignments.FirstOrDefault(h => h.IsActive)?.HospitalId,
            cancellationToken: cancellationToken);
    }

    public async Task AssignUserPermissionsAsync(Guid userId, AssignUserPermissionsRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users
            .Include(u => u.HospitalAssignments)
            .Include(u => u.UserPermissions)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
            throw new NotFoundException("User", userId);

        await EnsureCanAccessTargetUserAsync(user, "AssignUserPermissions", cancellationToken);

        var requestedIds = request.Permissions.Select(p => p.PermissionId).Distinct().ToList();
        var permissions = await _dbContext.Permissions
            .Where(p => requestedIds.Contains(p.Id))
            .ToListAsync(cancellationToken);

        if (permissions.Count != requestedIds.Count)
            throw new ValidationAppException(["One or more permission IDs are invalid."]);

        if (!_currentUser.IsSuperAdmin)
        {
            if (permissions.Any(p => p.IsPlatformOnly))
                throw new ForbiddenException("Cannot assign platform-only permissions.");

            if (!_currentUser.UserGuidId.HasValue)
                throw new UnauthorizedAppException();

            var actorPerms = (await _permissionEvaluator.GetEffectivePermissionsAsync(
                _currentUser.UserGuidId.Value, _currentUser.HospitalId, cancellationToken))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var grantedIds = request.Permissions
                .Where(p => p.IsGranted)
                .Select(p => p.PermissionId)
                .ToHashSet();

            // Restricting (IsGranted = false) is allowed without holding the permission; granting (IsGranted = true) requires holding it.
            var escalated = permissions
                .Where(p => grantedIds.Contains(p.Id) && !actorPerms.Contains(p.Code))
                .Select(p => p.Code)
                .ToList();
            if (escalated.Count > 0)
            {
                await _auditService.LogAuditAsync(
                    "Users",
                    "USER_PERMISSION_ESCALATION_DENIED",
                    "User",
                    user.Id.ToString(),
                    $"Blocked user permission escalation: {string.Join(", ", escalated)}",
                    AuditActionStatus.Denied,
                    cancellationToken: cancellationToken);
                throw new ForbiddenException($"You cannot grant permissions you do not hold: {string.Join(", ", escalated)}");
            }
        }

        _dbContext.UserPermissions.RemoveRange(user.UserPermissions);

        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
        foreach (var item in request.Permissions)
        {
            if (item.HospitalId.HasValue)
            {
                await _tenantScopeService.EnsureHospitalAccessAsync(item.HospitalId.Value, "AssignUserPermissions", cancellationToken);
            }

            _dbContext.UserPermissions.Add(new UserPermission
            {
                UserId = userId,
                PermissionId = item.PermissionId,
                IsGranted = item.IsGranted,
                HospitalId = item.HospitalId,
                Reason = item.Reason?.Trim(),
                ExpiresAtUtc = item.ExpiresAtUtc,
                AssignedAtUtc = _dateTimeProvider.UtcNow,
                AssignedBy = actor
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "Users",
            "USER_PERMISSIONS_UPDATED",
            "User",
            user.Id.ToString(),
            $"Updated {request.Permissions.Count} explicit user permission overrides for '{user.UserName}'.",
            AuditActionStatus.Success,
            hospitalId: user.HospitalAssignments.FirstOrDefault(h => h.IsActive)?.HospitalId,
            cancellationToken: cancellationToken);
    }

    public async Task AssignScopesAsync(Guid userId, AssignUserScopesRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users
            .Include(u => u.HospitalAssignments)
            .Include(u => u.BranchAssignments)
            .Include(u => u.DepartmentAssignments)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
            throw new NotFoundException("User", userId);

        await EnsureCanAccessTargetUserAsync(user, "AssignScopes", cancellationToken);

        foreach (var h in request.Hospitals)
        {
            await _tenantScopeService.EnsureHospitalAccessAsync(h.HospitalId, "AssignHospitalScope", cancellationToken);
        }

        _dbContext.UserHospitalAssignments.RemoveRange(user.HospitalAssignments);
        _dbContext.UserBranchAssignments.RemoveRange(user.BranchAssignments);
        _dbContext.UserDepartmentAssignments.RemoveRange(user.DepartmentAssignments);
        await _dbContext.SaveChangesAsync(cancellationToken);

        ApplyScopeAssignments(userId, request.Hospitals, request.Branches, request.Departments);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "Users",
            "USER_SCOPES_UPDATED",
            "User",
            user.Id.ToString(),
            $"Updated hospital/branch/department assignments for user '{user.UserName}'.",
            AuditActionStatus.Success,
            hospitalId: request.Hospitals.FirstOrDefault()?.HospitalId,
            cancellationToken: cancellationToken);
    }

    public async Task AdminResetPasswordAsync(Guid userId, AdminResetUserPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users
            .Include(u => u.HospitalAssignments)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
            throw new NotFoundException("User", userId);

        await EnsureCanAccessTargetUserAsync(user, "AdminResetPassword", cancellationToken);

        var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(user, resetToken, request.NewPassword);
        if (!result.Succeeded)
        {
            throw new ValidationAppException(result.Errors.Select(e => e.Description));
        }

        user.MustChangePassword = request.MustChangePassword;
        await _userManager.UpdateAsync(user);

        await _auditService.LogAuditAsync(
            "Users",
            "ADMIN_PASSWORD_RESET",
            "User",
            user.Id.ToString(),
            $"Administrator reset password for user '{user.UserName}'.",
            AuditActionStatus.Success,
            hospitalId: user.HospitalAssignments.FirstOrDefault(h => h.IsActive)?.HospitalId,
            cancellationToken: cancellationToken);
    }

    private async Task ApplyUserRolesAsync(
        Guid userId,
        IReadOnlyList<Guid> roleIds,
        Guid? hospitalId,
        CancellationToken cancellationToken)
    {
        var distinctRoleIds = roleIds.Distinct().ToList();
        var roles = await _dbContext.Roles
            .Include(r => r.RolePermissions).ThenInclude(rp => rp.Permission)
            .Where(r => distinctRoleIds.Contains(r.Id))
            .ToListAsync(cancellationToken);

        if (roles.Count != distinctRoleIds.Count)
            throw new ValidationAppException(["One or more specified role IDs do not exist."]);

        if (!_currentUser.IsSuperAdmin)
        {
            // Non-SuperAdmins cannot assign platform roles or Hospital Administrator roles.
            var forbiddenRoles = roles
                .Where(r => r.IsPlatformRole ||
                            SystemRoleCatalog.SuperAdminPortalRoles.Contains(r.Name ?? string.Empty) ||
                            string.Equals(r.Name, "Hospital Administrator", StringComparison.OrdinalIgnoreCase))
                .Select(r => r.Name)
                .ToList();

            if (forbiddenRoles.Count > 0)
            {
                await _auditService.LogAuditAsync(
                    "Users",
                    "ROLE_ESCALATION_DENIED",
                    "User",
                    userId.ToString(),
                    $"Blocked unauthorized assignment of privileged roles: {string.Join(", ", forbiddenRoles)}",
                    AuditActionStatus.Denied,
                    hospitalId: hospitalId,
                    cancellationToken: cancellationToken);

                throw new ForbiddenException($"You are not authorized to assign privileged role(s): {string.Join(", ", forbiddenRoles)}");
            }

            if (hospitalId.HasValue)
            {
                await _tenantScopeService.EnsureHospitalAccessAsync(hospitalId.Value, "AssignUserRoles", cancellationToken);
            }

            foreach (var role in roles.Where(r => r.HospitalId.HasValue))
            {
                await _tenantScopeService.EnsureHospitalAccessAsync(role.HospitalId!.Value, "AssignCustomHospitalRole", cancellationToken);
            }
        }

        var existing = await _dbContext.UserRoles
            .Where(ur => ur.UserId == userId)
            .ToListAsync(cancellationToken);

        _dbContext.UserRoles.RemoveRange(existing);

        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
        foreach (var role in roles)
        {
            _dbContext.UserRoles.Add(new AppUserRole
            {
                UserId = userId,
                RoleId = role.Id,
                HospitalId = hospitalId,
                AssignedAtUtc = _dateTimeProvider.UtcNow,
                AssignedBy = actor
            });
        }
    }

    private void ApplyScopeAssignments(
        Guid userId,
        IReadOnlyList<HospitalScopeInput> hospitals,
        IReadOnlyList<BranchScopeInput>? branches,
        IReadOnlyList<DepartmentScopeInput>? departments)
    {
        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
        var utcNow = _dateTimeProvider.UtcNow;

        foreach (var h in hospitals.DistinctBy(x => x.HospitalId))
        {
            _dbContext.UserHospitalAssignments.Add(new UserHospitalAssignment
            {
                UserId = userId,
                HospitalId = h.HospitalId,
                HospitalCode = h.HospitalCode?.Trim(),
                HospitalName = h.HospitalName?.Trim(),
                IsPrimary = h.IsPrimary,
                IsActive = true,
                AssignedAtUtc = utcNow,
                AssignedBy = actor
            });
        }

        if (branches is not null)
        {
            foreach (var b in branches.DistinctBy(x => x.BranchId))
            {
                _dbContext.UserBranchAssignments.Add(new UserBranchAssignment
                {
                    UserId = userId,
                    HospitalId = b.HospitalId,
                    BranchId = b.BranchId,
                    BranchCode = b.BranchCode?.Trim(),
                    BranchName = b.BranchName?.Trim(),
                    IsPrimary = b.IsPrimary,
                    IsActive = true,
                    AssignedAtUtc = utcNow,
                    AssignedBy = actor
                });
            }
        }

        if (departments is not null)
        {
            foreach (var d in departments.DistinctBy(x => x.DepartmentId))
            {
                _dbContext.UserDepartmentAssignments.Add(new UserDepartmentAssignment
                {
                    UserId = userId,
                    HospitalId = d.HospitalId,
                    BranchId = d.BranchId,
                    DepartmentId = d.DepartmentId,
                    DepartmentCode = d.DepartmentCode?.Trim(),
                    DepartmentName = d.DepartmentName?.Trim(),
                    IsPrimary = d.IsPrimary,
                    IsActive = true,
                    AssignedAtUtc = utcNow,
                    AssignedBy = actor
                });
            }
        }
    }

    private async Task EnsureCanAccessTargetUserAsync(AppUser targetUser, string operation, CancellationToken cancellationToken)
    {
        if (_currentUser.IsSuperAdmin)
            return;

        if (targetUser.UserCategory == UserPortalType.SuperAdmin)
        {
            await _auditService.LogAuditAsync(
                "Users",
                "SUPERADMIN_ACCESS_DENIED",
                "User",
                targetUser.Id.ToString(),
                $"Blocked non-SuperAdmin '{operation}' on SuperAdmin account.",
                AuditActionStatus.Denied,
                cancellationToken: cancellationToken);
            throw new ForbiddenException("Access denied: insufficient privileges for platform administrator accounts.");
        }

        var targetHospitalIds = targetUser.HospitalAssignments.Where(h => h.IsActive).Select(h => h.HospitalId).ToList();
        var hasIntersection = targetHospitalIds.Any(id => _currentUser.AssignedHospitalIds.Contains(id));

        if (!hasIntersection)
        {
            await _auditService.LogAuditAsync(
                "Users",
                "CROSS_HOSPITAL_USER_ACCESS_DENIED",
                "User",
                targetUser.Id.ToString(),
                $"Blocked cross-hospital '{operation}' attempt on user '{targetUser.UserName}'.",
                AuditActionStatus.Denied,
                cancellationToken: cancellationToken);
            throw new ForbiddenException("Access denied: user does not belong to your assigned hospital.");
        }
    }
}

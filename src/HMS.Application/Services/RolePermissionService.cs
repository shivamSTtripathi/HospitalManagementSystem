using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Constants;
using HMS.Domain.Entities.Identity;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services;

public sealed class RolePermissionService : IRolePermissionService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly IPermissionEvaluator _permissionEvaluator;
    private readonly ITenantScopeService _tenantScopeService;
    private readonly IAuditService _auditService;

    public RolePermissionService(
        IApplicationDbContext dbContext,
        ICurrentUserService currentUser,
        IPermissionEvaluator permissionEvaluator,
        ITenantScopeService tenantScopeService,
        IAuditService auditService)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _permissionEvaluator = permissionEvaluator;
        _tenantScopeService = tenantScopeService;
        _auditService = auditService;
    }

    public async Task<PagedResult<RoleSummaryDto>> GetRolesAsync(RoleListQuery query, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Roles.AsNoTracking();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(r => !r.IsPlatformRole && (!r.HospitalId.HasValue || allowedHospitals.Contains(r.HospitalId.Value)));
        }

        if (query.Category.HasValue)
            q = q.Where(r => r.Category == query.Category.Value);

        if (query.IsSystemRole.HasValue)
            q = q.Where(r => r.IsSystemRole == query.IsSystemRole.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(r => (r.Name != null && r.Name.Contains(term)) || (r.Description != null && r.Description.Contains(term)));
        }

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderByDescending(r => r.IsSystemRole)
            .ThenBy(r => r.Category)
            .ThenBy(r => r.Name)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(r => new RoleSummaryDto(
                r.Id,
                r.Name ?? string.Empty,
                r.Description,
                r.Category,
                r.IsSystemRole,
                r.IsPlatformRole,
                r.HospitalId,
                r.RolePermissions.Count,
                r.UserRoles.Count))
            .ToListAsync(cancellationToken);

        return new PagedResult<RoleSummaryDto>
        {
            Items = items,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<RoleDetailDto> GetRoleByIdAsync(Guid roleId, CancellationToken cancellationToken = default)
    {
        var role = await _dbContext.Roles
            .AsNoTracking()
            .Include(r => r.RolePermissions)
                .ThenInclude(rp => rp.Permission)
                    .ThenInclude(p => p.PermissionGroup)
            .FirstOrDefaultAsync(r => r.Id == roleId, cancellationToken);

        if (role is null)
            throw new NotFoundException("Role", roleId);

        if (!_currentUser.IsSuperAdmin && (role.IsPlatformRole || (role.HospitalId.HasValue && !_currentUser.AssignedHospitalIds.Contains(role.HospitalId.Value))))
        {
            throw new ForbiddenException("You do not have access to view this role.");
        }

        var perms = role.RolePermissions
            .Select(rp => rp.Permission)
            .Where(p => !p.IsDeleted)
            .OrderBy(p => p.PermissionGroup.DisplayOrder)
            .ThenBy(p => p.Code)
            .Select(ToPermissionDto)
            .ToList();

        return new RoleDetailDto(
            role.Id,
            role.Name ?? string.Empty,
            role.Description,
            role.Category,
            role.IsSystemRole,
            role.IsPlatformRole,
            role.HospitalId,
            perms);
    }

    public async Task<RoleDetailDto> CreateRoleAsync(CreateRoleRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedName = request.Name.Trim();
        var upperName = normalizedName.ToUpperInvariant();

        if (SystemRoleCatalog.All.Any(r => r.Name.Equals(normalizedName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ConflictException($"'{normalizedName}' is a reserved mandatory system role name.", "RESERVED_SYSTEM_ROLE");
        }

        var exists = await _dbContext.Roles.AnyAsync(r => r.NormalizedName == upperName, cancellationToken);
        if (exists)
        {
            throw new ConflictException($"Role '{normalizedName}' already exists.", "DUPLICATE_ROLE_NAME");
        }

        if (!_currentUser.IsSuperAdmin)
        {
            if (request.Category == RoleCategory.PlatformAdministration)
            {
                throw new ForbiddenException("Only platform administrators may create Platform Administration roles.");
            }

            if (!request.HospitalId.HasValue)
            {
                throw new ForbiddenException("Hospital administrators must scope custom roles to an assigned hospital.");
            }

            await _tenantScopeService.EnsureHospitalAccessAsync(request.HospitalId.Value, "CreateRole", cancellationToken);
        }
        else if (request.HospitalId.HasValue)
        {
            await _tenantScopeService.EnsureHospitalAccessAsync(request.HospitalId.Value, "CreateRole", cancellationToken);
        }

        var role = new AppRole
        {
            Name = normalizedName,
            NormalizedName = upperName,
            Description = request.Description?.Trim(),
            Category = request.Category,
            IsSystemRole = false,
            IsPlatformRole = false,
            HospitalId = request.HospitalId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        _dbContext.Roles.Add(role);

        if (request.PermissionIds is { Count: > 0 })
        {
            await ValidateAndSetRolePermissionsAsync(role, request.PermissionIds, cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "RBAC",
            "ROLE_CREATED",
            "Role",
            role.Id.ToString(),
            $"Created custom role '{role.Name}' in category '{role.Category}'.",
            AuditActionStatus.Success,
            hospitalId: role.HospitalId,
            cancellationToken: cancellationToken);

        return await GetRoleByIdAsync(role.Id, cancellationToken);
    }

    public async Task<RoleDetailDto> UpdateRoleAsync(Guid roleId, UpdateRoleRequest request, CancellationToken cancellationToken = default)
    {
        var role = await _dbContext.Roles.FirstOrDefaultAsync(r => r.Id == roleId, cancellationToken);
        if (role is null)
            throw new NotFoundException("Role", roleId);

        if (role.IsSystemRole)
        {
            throw new ForbiddenException("Protected system roles cannot be renamed or modified structurally.");
        }

        if (!_currentUser.IsSuperAdmin)
        {
            if (!role.HospitalId.HasValue)
                throw new ForbiddenException("Hospital administrators cannot edit global roles.");

            await _tenantScopeService.EnsureHospitalAccessAsync(role.HospitalId.Value, "UpdateRole", cancellationToken);

            if (request.Category == RoleCategory.PlatformAdministration)
                throw new ForbiddenException("Cannot elevate a custom role to Platform Administration.");
        }

        var normalizedName = request.Name.Trim();
        var upperName = normalizedName.ToUpperInvariant();

        var nameConflict = await _dbContext.Roles
            .AnyAsync(r => r.Id != roleId && r.NormalizedName == upperName, cancellationToken);

        if (nameConflict)
            throw new ConflictException($"Role '{normalizedName}' already exists.", "DUPLICATE_ROLE_NAME");

        var oldSummary = $"{role.Name}|{role.Category}";
        role.Name = normalizedName;
        role.NormalizedName = upperName;
        role.Description = request.Description?.Trim();
        role.Category = request.Category;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "RBAC",
            "ROLE_UPDATED",
            "Role",
            role.Id.ToString(),
            $"Updated custom role '{role.Name}'.",
            AuditActionStatus.Success,
            hospitalId: role.HospitalId,
            oldValuesJson: oldSummary,
            newValuesJson: $"{role.Name}|{role.Category}",
            cancellationToken: cancellationToken);

        return await GetRoleByIdAsync(role.Id, cancellationToken);
    }

    public async Task DeleteRoleAsync(Guid roleId, CancellationToken cancellationToken = default)
    {
        var role = await _dbContext.Roles
            .Include(r => r.UserRoles)
            .FirstOrDefaultAsync(r => r.Id == roleId, cancellationToken);

        if (role is null)
            throw new NotFoundException("Role", roleId);

        if (role.IsSystemRole)
            throw new ForbiddenException("Mandatory system roles cannot be deleted.");

        if (!_currentUser.IsSuperAdmin)
        {
            if (!role.HospitalId.HasValue)
                throw new ForbiddenException("Hospital administrators cannot delete global roles.");

            await _tenantScopeService.EnsureHospitalAccessAsync(role.HospitalId.Value, "DeleteRole", cancellationToken);
        }

        if (role.UserRoles.Count > 0)
            throw new ConflictException("Cannot delete a role that is currently assigned to users.", "ROLE_IN_USE");

        _dbContext.Roles.Remove(role);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "RBAC",
            "ROLE_DELETED",
            "Role",
            role.Id.ToString(),
            $"Deleted custom role '{role.Name}'.",
            AuditActionStatus.Success,
            hospitalId: role.HospitalId,
            cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<PermissionGroupDto>> GetPermissionGroupsAsync(
        string? search = null,
        string? module = null,
        CancellationToken cancellationToken = default)
    {
        var groups = await _dbContext.PermissionGroups
            .AsNoTracking()
            .Include(g => g.Permissions)
            .OrderBy(g => g.DisplayOrder)
            .ToListAsync(cancellationToken);

        var result = new List<PermissionGroupDto>();

        foreach (var group in groups)
        {
            var permissions = group.Permissions.AsEnumerable();

            if (!_currentUser.IsSuperAdmin)
            {
                permissions = permissions.Where(p => !p.IsPlatformOnly);
            }

            if (!string.IsNullOrWhiteSpace(module))
            {
                var mod = module.Trim();
                permissions = permissions.Where(p => p.Module.Equals(mod, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                permissions = permissions.Where(p =>
                    p.Code.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (p.Description?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
            }

            var ordered = permissions
                .OrderBy(p => p.Code)
                .Select(p => new PermissionDto(
                    p.Id,
                    p.PermissionGroupId,
                    group.Code,
                    p.Code,
                    p.Module,
                    p.Resource,
                    p.Action,
                    p.Description,
                    p.IsSystemPermission,
                    p.IsPlatformOnly))
                .ToList();

            if (ordered.Count > 0)
            {
                result.Add(new PermissionGroupDto(
                    group.Id,
                    group.Code,
                    group.Name,
                    group.DisplayOrder,
                    group.Description,
                    ordered));
            }
        }

        return result;
    }

    public async Task<PermissionMatrixDto> GetPermissionMatrixAsync(RoleCategory? category = null, CancellationToken cancellationToken = default)
    {
        var rolesQuery = _dbContext.Roles.AsNoTracking();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            rolesQuery = rolesQuery.Where(r => !r.IsPlatformRole && (!r.HospitalId.HasValue || allowedHospitals.Contains(r.HospitalId.Value)));
        }

        if (category.HasValue)
        {
            rolesQuery = rolesQuery.Where(r => r.Category == category.Value);
        }

        var roles = await rolesQuery
            .OrderByDescending(r => r.IsSystemRole)
            .ThenBy(r => r.Category)
            .ThenBy(r => r.Name)
            .Select(r => new RoleSummaryDto(
                r.Id,
                r.Name ?? string.Empty,
                r.Description,
                r.Category,
                r.IsSystemRole,
                r.IsPlatformRole,
                r.HospitalId,
                r.RolePermissions.Count,
                r.UserRoles.Count))
            .ToListAsync(cancellationToken);

        var roleIds = roles.Select(r => r.Id).ToHashSet();

        var mappings = await _dbContext.RolePermissions
            .AsNoTracking()
            .Where(rp => roleIds.Contains(rp.RoleId))
            .Select(rp => new { rp.RoleId, rp.PermissionId })
            .ToListAsync(cancellationToken);

        var map = mappings
            .GroupBy(m => m.RoleId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<Guid>)g.Select(x => x.PermissionId).ToList());

        foreach (var r in roles)
        {
            if (!map.ContainsKey(r.Id))
            {
                map[r.Id] = [];
            }
        }

        var groups = await GetPermissionGroupsAsync(cancellationToken: cancellationToken);

        return new PermissionMatrixDto(roles, groups, map);
    }

    public async Task<RoleDetailDto> AssignPermissionsToRoleAsync(
        Guid roleId,
        AssignRolePermissionsRequest request,
        CancellationToken cancellationToken = default)
    {
        var role = await _dbContext.Roles
            .Include(r => r.RolePermissions)
            .FirstOrDefaultAsync(r => r.Id == roleId, cancellationToken);

        if (role is null)
            throw new NotFoundException("Role", roleId);

        if (role.IsSystemRole)
        {
            var canManageSystemRoles = _currentUser.UserGuidId.HasValue &&
                await _permissionEvaluator.HasPermissionAsync(_currentUser.UserGuidId.Value, "Roles.SystemRole.Manage", cancellationToken: cancellationToken);

            if (!canManageSystemRoles)
            {
                await _auditService.LogAuditAsync(
                    "RBAC",
                    "SYSTEM_ROLE_PERMISSION_DENIED",
                    "Role",
                    role.Id.ToString(),
                    $"Blocked unauthorized permission modification attempt on protected system role '{role.Name}'.",
                    AuditActionStatus.Denied,
                    hospitalId: role.HospitalId,
                    cancellationToken: cancellationToken);

                throw new ForbiddenException("You are not authorized to modify permissions of protected system roles.");
            }
        }

        if (!_currentUser.IsSuperAdmin)
        {
            if (role.IsPlatformRole)
                throw new ForbiddenException("Hospital administrators cannot modify platform-level roles.");

            if (role.HospitalId.HasValue)
                await _tenantScopeService.EnsureHospitalAccessAsync(role.HospitalId.Value, "AssignPermissionsToRole", cancellationToken);
        }

        var oldIds = role.RolePermissions.Select(rp => rp.PermissionId).OrderBy(x => x).ToList();
        await ValidateAndSetRolePermissionsAsync(role, request.PermissionIds, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var newIds = request.PermissionIds.Distinct().OrderBy(x => x).ToList();

        await _auditService.LogAuditAsync(
            "RBAC",
            "ROLE_PERMISSIONS_UPDATED",
            "Role",
            role.Id.ToString(),
            $"Updated permissions for role '{role.Name}' ({newIds.Count} assigned).",
            AuditActionStatus.Success,
            hospitalId: role.HospitalId,
            oldValuesJson: string.Join(",", oldIds),
            newValuesJson: string.Join(",", newIds),
            cancellationToken: cancellationToken);

        return await GetRoleByIdAsync(role.Id, cancellationToken);
    }

    private async Task ValidateAndSetRolePermissionsAsync(
        AppRole role,
        IReadOnlyList<Guid> requestedPermissionIds,
        CancellationToken cancellationToken)
    {
        var distinctIds = requestedPermissionIds.Distinct().ToList();

        var permissions = await _dbContext.Permissions
            .Where(p => distinctIds.Contains(p.Id))
            .ToListAsync(cancellationToken);

        if (permissions.Count != distinctIds.Count)
        {
            throw new ValidationAppException(["One or more specified permission IDs do not exist."]);
        }

        // Prevent privilege escalation: non-SuperAdmins cannot grant platform-only permissions
        // or permissions they do not personally hold.
        if (!_currentUser.IsSuperAdmin)
        {
            if (permissions.Any(p => p.IsPlatformOnly))
            {
                throw new ForbiddenException("Cannot assign platform-only permissions.");
            }

            if (!_currentUser.UserGuidId.HasValue)
                throw new UnauthorizedAppException();

            var actorPermissions = await _permissionEvaluator.GetEffectivePermissionsAsync(
                _currentUser.UserGuidId.Value,
                _currentUser.HospitalId,
                cancellationToken);

            var actorSet = actorPermissions.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var unauthorized = permissions.Where(p => !actorSet.Contains(p.Code)).Select(p => p.Code).ToList();

            if (unauthorized.Count > 0)
            {
                await _auditService.LogAuditAsync(
                    "RBAC",
                    "PERMISSION_ESCALATION_DENIED",
                    "Role",
                    role.Id.ToString(),
                    $"Blocked privilege escalation attempt assigning permissions: {string.Join(", ", unauthorized)}",
                    AuditActionStatus.Denied,
                    hospitalId: role.HospitalId,
                    cancellationToken: cancellationToken);

                throw new ForbiddenException($"You cannot grant permissions you do not hold: {string.Join(", ", unauthorized)}");
            }
        }

        var existing = role.RolePermissions.ToList();
        foreach (var item in existing.Where(e => !distinctIds.Contains(e.PermissionId)))
        {
            _dbContext.RolePermissions.Remove(item);
        }

        var existingIds = existing.Select(e => e.PermissionId).ToHashSet();
        var actorName = _currentUser.UserName ?? _currentUser.UserId ?? "system";

        foreach (var permissionId in distinctIds.Where(id => !existingIds.Contains(id)))
        {
            _dbContext.RolePermissions.Add(new RolePermission
            {
                RoleId = role.Id,
                PermissionId = permissionId,
                AssignedAtUtc = DateTime.UtcNow,
                AssignedBy = actorName
            });
        }
    }

    private static PermissionDto ToPermissionDto(Permission p) =>
        new(
            p.Id,
            p.PermissionGroupId,
            p.PermissionGroup?.Code ?? p.Module.ToUpperInvariant(),
            p.Code,
            p.Module,
            p.Resource,
            p.Action,
            p.Description,
            p.IsSystemPermission,
            p.IsPlatformOnly);
}

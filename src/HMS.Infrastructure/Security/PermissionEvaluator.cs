using HMS.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace HMS.Infrastructure.Security;

/// <summary>
/// Evaluates effective user permissions dynamically from active role-permission mappings
/// and user-specific grants/denies stored in SQL Server.
/// </summary>
public sealed class PermissionEvaluator : IPermissionEvaluator
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IDateTimeProvider _dateTimeProvider;

    public PermissionEvaluator(IApplicationDbContext dbContext, IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<IReadOnlyList<string>> GetEffectivePermissionsAsync(
        Guid userId,
        Guid? hospitalId = null,
        CancellationToken cancellationToken = default)
    {
        var isActiveUser = await _dbContext.Users
            .AsNoTracking()
            .AnyAsync(u => u.Id == userId && u.IsActive && !u.IsDeleted, cancellationToken);

        if (!isActiveUser)
        {
            return [];
        }

        var utcNow = _dateTimeProvider.UtcNow;

        var rolePermissions = await _dbContext.UserRoles
            .AsNoTracking()
            .Where(ur => ur.UserId == userId && (!ur.HospitalId.HasValue || !hospitalId.HasValue || ur.HospitalId == hospitalId))
            .Where(ur => !ur.Role.IsDeleted)
            .SelectMany(ur => ur.Role.RolePermissions)
            .Where(rp => !rp.Permission.IsDeleted)
            .Select(rp => rp.Permission.Code)
            .Distinct()
            .ToListAsync(cancellationToken);

        var effective = new HashSet<string>(rolePermissions, StringComparer.OrdinalIgnoreCase);

        var userOverrides = await _dbContext.UserPermissions
            .AsNoTracking()
            .Where(up => up.UserId == userId)
            .Where(up => !up.ExpiresAtUtc.HasValue || up.ExpiresAtUtc > utcNow)
            .Where(up => !up.HospitalId.HasValue || !hospitalId.HasValue || up.HospitalId == hospitalId)
            .Where(up => !up.Permission.IsDeleted)
            .Select(up => new { up.Permission.Code, up.IsGranted })
            .ToListAsync(cancellationToken);

        foreach (var ov in userOverrides.Where(o => o.IsGranted))
        {
            effective.Add(ov.Code);
        }

        // Explicit user-level restrictions always override role-based grants.
        foreach (var ov in userOverrides.Where(o => !o.IsGranted))
        {
            effective.Remove(ov.Code);
        }

        return effective.OrderBy(c => c, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public async Task<bool> HasPermissionAsync(
        Guid userId,
        string permissionCode,
        Guid? hospitalId = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(permissionCode))
            return false;

        var effective = await GetEffectivePermissionsAsync(userId, hospitalId, cancellationToken);
        return effective.Contains(permissionCode.Trim(), StringComparer.OrdinalIgnoreCase);
    }
}

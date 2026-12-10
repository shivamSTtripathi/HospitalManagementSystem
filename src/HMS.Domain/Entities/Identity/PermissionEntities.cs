using HMS.Domain.Common;

namespace HMS.Domain.Entities.Identity;

/// <summary>
/// Logical module grouping for permissions in the RBAC matrix UI.
/// </summary>
public sealed class PermissionGroup : AuditableEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public string? Description { get; set; }

    public ICollection<Permission> Permissions { get; set; } = [];
}

/// <summary>
/// Granular permission following Module.Resource.Action naming.
/// </summary>
public sealed class Permission : AuditableEntity
{
    public Guid PermissionGroupId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Module { get; set; } = string.Empty;
    public string Resource { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsSystemPermission { get; set; } = true;
    public bool IsPlatformOnly { get; set; }

    public PermissionGroup PermissionGroup { get; set; } = null!;
    public ICollection<RolePermission> RolePermissions { get; set; } = [];
    public ICollection<UserPermission> UserPermissions { get; set; } = [];
}

/// <summary>
/// Maps granular permissions to roles.
/// </summary>
public sealed class RolePermission : BaseEntity
{
    public Guid RoleId { get; set; }
    public Guid PermissionId { get; set; }
    public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;
    public string? AssignedBy { get; set; }

    public AppRole Role { get; set; } = null!;
    public Permission Permission { get; set; } = null!;
}

/// <summary>
/// Explicit user-level permission grant (IsGranted = true) or explicit restriction/deny (IsGranted = false).
/// </summary>
public sealed class UserPermission : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid PermissionId { get; set; }
    public bool IsGranted { get; set; } = true;
    public Guid? HospitalId { get; set; }
    public string? Reason { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
    public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;
    public string? AssignedBy { get; set; }

    public AppUser User { get; set; } = null!;
    public Permission Permission { get; set; } = null!;
}

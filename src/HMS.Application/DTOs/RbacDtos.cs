using HMS.Application.Common.Models;
using HMS.Domain.Enums;

namespace HMS.Application.DTOs;

public sealed class RoleListQuery : PagedRequest
{
    public RoleCategory? Category { get; set; }
    public bool? IsSystemRole { get; set; }
}

public sealed record RoleSummaryDto(
    Guid Id,
    string Name,
    string? Description,
    RoleCategory Category,
    bool IsSystemRole,
    bool IsPlatformRole,
    Guid? HospitalId,
    int PermissionCount,
    int UserCount);

public sealed record RoleDetailDto(
    Guid Id,
    string Name,
    string? Description,
    RoleCategory Category,
    bool IsSystemRole,
    bool IsPlatformRole,
    Guid? HospitalId,
    IReadOnlyList<PermissionDto> Permissions);

public sealed record CreateRoleRequest(
    string Name,
    string? Description,
    RoleCategory Category,
    Guid? HospitalId = null,
    IReadOnlyList<Guid>? PermissionIds = null);

public sealed record UpdateRoleRequest(
    string Name,
    string? Description,
    RoleCategory Category);

public sealed record AssignRolePermissionsRequest(
    IReadOnlyList<Guid> PermissionIds);

public sealed record PermissionGroupDto(
    Guid Id,
    string Code,
    string Name,
    int DisplayOrder,
    string? Description,
    IReadOnlyList<PermissionDto> Permissions);

public sealed record PermissionDto(
    Guid Id,
    Guid PermissionGroupId,
    string GroupCode,
    string Code,
    string Module,
    string Resource,
    string Action,
    string? Description,
    bool IsSystemPermission,
    bool IsPlatformOnly);

public sealed record PermissionMatrixDto(
    IReadOnlyList<RoleSummaryDto> Roles,
    IReadOnlyList<PermissionGroupDto> PermissionGroups,
    IReadOnlyDictionary<Guid, IReadOnlyList<Guid>> RolePermissionMap);

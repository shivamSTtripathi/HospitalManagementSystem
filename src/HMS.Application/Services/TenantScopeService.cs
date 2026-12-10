using HMS.Application.Common.Exceptions;
using HMS.Application.Interfaces;
using HMS.Domain.Enums;

namespace HMS.Application.Services;

/// <summary>
/// Enforces server-side hospital, branch, and department data isolation and audits unauthorized access attempts.
/// </summary>
public sealed class TenantScopeService : ITenantScopeService
{
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _auditService;

    public TenantScopeService(ICurrentUserService currentUser, IAuditService auditService)
    {
        _currentUser = currentUser;
        _auditService = auditService;
    }

    public async Task EnsureHospitalAccessAsync(Guid hospitalId, string operationContext, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated)
        {
            throw new UnauthorizedAppException();
        }

        if (_currentUser.IsSuperAdmin)
        {
            return;
        }

        if (!_currentUser.AssignedHospitalIds.Contains(hospitalId))
        {
            await _auditService.LogAuditAsync(
                "Security",
                "CROSS_HOSPITAL_ACCESS_DENIED",
                "Hospital",
                hospitalId.ToString(),
                $"Blocked unauthorized cross-hospital access attempt for '{operationContext}'.",
                AuditActionStatus.Denied,
                hospitalId: hospitalId,
                cancellationToken: cancellationToken);

            throw new ForbiddenException("Access denied: you are not assigned to the requested hospital.");
        }
    }

    public async Task EnsureBranchAccessAsync(Guid hospitalId, Guid branchId, string operationContext, CancellationToken cancellationToken = default)
    {
        await EnsureHospitalAccessAsync(hospitalId, operationContext, cancellationToken);

        if (_currentUser.IsSuperAdmin)
        {
            return;
        }

        // Users with explicit branch assignments are restricted to those branches only.
        if (_currentUser.AssignedBranchIds.Count > 0 && !_currentUser.AssignedBranchIds.Contains(branchId))
        {
            await _auditService.LogAuditAsync(
                "Security",
                "CROSS_BRANCH_ACCESS_DENIED",
                "Branch",
                branchId.ToString(),
                $"Blocked unauthorized cross-branch access attempt for '{operationContext}'.",
                AuditActionStatus.Denied,
                hospitalId: hospitalId,
                branchId: branchId,
                cancellationToken: cancellationToken);

            throw new ForbiddenException("Access denied: you are not assigned to the requested branch.");
        }
    }

    public async Task EnsureDepartmentAccessAsync(Guid hospitalId, Guid departmentId, string operationContext, CancellationToken cancellationToken = default)
    {
        await EnsureHospitalAccessAsync(hospitalId, operationContext, cancellationToken);

        if (_currentUser.IsSuperAdmin)
        {
            return;
        }

        // Users with explicit department assignments are restricted to those departments only.
        if (_currentUser.AssignedDepartmentIds.Count > 0 && !_currentUser.AssignedDepartmentIds.Contains(departmentId))
        {
            await _auditService.LogAuditAsync(
                "Security",
                "CROSS_DEPARTMENT_ACCESS_DENIED",
                "Department",
                departmentId.ToString(),
                $"Blocked unauthorized cross-department access attempt for '{operationContext}'.",
                AuditActionStatus.Denied,
                hospitalId: hospitalId,
                cancellationToken: cancellationToken);

            throw new ForbiddenException("Access denied: you are not assigned to the requested department.");
        }
    }
}

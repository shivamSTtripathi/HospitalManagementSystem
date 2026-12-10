using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Infrastructure.Security;
using HMS.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.Web.Controllers;

[Authorize]
public sealed class UsersController : Controller
{
    private readonly IUserManagementService _userService;
    private readonly IRolePermissionService _roleService;

    public UsersController(IUserManagementService userService, IRolePermissionService roleService)
    {
        _userService = userService;
        _roleService = roleService;
    }

    [HttpGet]
    [HasPermission("Users.User.View")]
    public async Task<IActionResult> Index([FromQuery] UserListQuery query, CancellationToken cancellationToken)
    {
        var result = await _userService.GetUsersAsync(query, cancellationToken);
        return View(new UserListPageViewModel { Query = query, Result = result });
    }

    [HttpGet]
    [HasPermission("Users.User.Create")]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var roles = await _roleService.GetRolesAsync(new RoleListQuery { PageSize = 200 }, cancellationToken);
        return View(new CreateUserViewModel { AvailableRoles = roles.Items });
    }

    [HttpPost]
    [HasPermission("Users.User.Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUserViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            model.AvailableRoles = (await _roleService.GetRolesAsync(new RoleListQuery { PageSize = 200 }, cancellationToken)).Items;
            return View(model);
        }

        try
        {
            var hospitals = model.HospitalId.HasValue
                ? new List<HospitalScopeInput> { new(model.HospitalId.Value, null, model.HospitalName, true) }
                : null;

            var branches = model.HospitalId.HasValue && model.BranchId.HasValue
                ? new List<BranchScopeInput> { new(model.HospitalId.Value, model.BranchId.Value, null, model.BranchName, true) }
                : null;

            var departments = model.HospitalId.HasValue && model.DepartmentId.HasValue
                ? new List<DepartmentScopeInput> { new(model.HospitalId.Value, model.BranchId, model.DepartmentId.Value, null, model.DepartmentName, true) }
                : null;

            var created = await _userService.CreateUserAsync(new CreateUserRequest(
                model.UserName,
                model.Email,
                model.FullName,
                model.Password,
                model.UserCategory,
                model.PhoneNumber,
                model.EmployeeCode,
                model.MustChangePassword,
                model.SelectedRoleIds,
                hospitals,
                branches,
                departments), cancellationToken);

            TempData["Success"] = $"User '{created.UserName}' created successfully.";
            return RedirectToAction(nameof(ManageAccess), new { id = created.Id });
        }
        catch (AppException ex)
        {
            foreach (var err in ex.Errors)
                ModelState.AddModelError(string.Empty, err);
            model.AvailableRoles = (await _roleService.GetRolesAsync(new RoleListQuery { PageSize = 200 }, cancellationToken)).Items;
            return View(model);
        }
    }

    [HttpGet]
    [HasPermission("Users.User.Edit")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var user = await _userService.GetUserByIdAsync(id, cancellationToken);
        return View(new EditUserViewModel
        {
            Id = user.Id,
            UserName = user.UserName,
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            EmployeeCode = user.EmployeeCode,
            IsActive = user.IsActive,
            MustChangePassword = user.MustChangePassword
        });
    }

    [HttpPost]
    [HasPermission("Users.User.Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditUserViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            await _userService.UpdateUserAsync(
                model.Id,
                new UpdateUserRequest(model.FullName, model.Email, model.PhoneNumber, model.EmployeeCode, model.IsActive, model.MustChangePassword),
                cancellationToken);

            TempData["Success"] = "User profile updated.";
            return RedirectToAction(nameof(Index));
        }
        catch (AppException ex)
        {
            foreach (var err in ex.Errors)
                ModelState.AddModelError(string.Empty, err);
            return View(model);
        }
    }

    [HttpPost]
    [HasPermission("Users.User.Deactivate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(Guid id, bool isActive, CancellationToken cancellationToken)
    {
        try
        {
            await _userService.SetUserStatusAsync(id, new SetUserStatusRequest(isActive, "Updated via Web administration"), cancellationToken);
            TempData["Success"] = isActive ? "User activated." : "User deactivated.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [HasPermission("Users.User.View")]
    public async Task<IActionResult> ManageAccess(Guid id, CancellationToken cancellationToken)
    {
        var user = await _userService.GetUserByIdAsync(id, cancellationToken);
        var roles = await _roleService.GetRolesAsync(new RoleListQuery { PageSize = 200 }, cancellationToken);
        var permissionGroups = await _roleService.GetPermissionGroupsAsync(cancellationToken: cancellationToken);

        var primaryHosp = user.Hospitals.FirstOrDefault(h => h.IsPrimary) ?? user.Hospitals.FirstOrDefault();
        var primaryBranch = user.Branches.FirstOrDefault(b => b.IsPrimary) ?? user.Branches.FirstOrDefault();
        var primaryDept = user.Departments.FirstOrDefault(d => d.IsPrimary) ?? user.Departments.FirstOrDefault();

        return View(new ManageUserAccessViewModel
        {
            User = user,
            AvailableRoles = roles.Items,
            PermissionGroups = permissionGroups,
            SelectedRoleIds = user.Roles.Select(r => r.Id).ToList(),
            PrimaryHospitalId = primaryHosp?.HospitalId,
            PrimaryHospitalName = primaryHosp?.HospitalName,
            PrimaryBranchId = primaryBranch?.BranchId,
            PrimaryBranchName = primaryBranch?.BranchName,
            PrimaryDepartmentId = primaryDept?.DepartmentId,
            PrimaryDepartmentName = primaryDept?.DepartmentName
        });
    }

    [HttpPost]
    [HasPermission("Users.User.AssignRole")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignRoles(Guid id, List<Guid> selectedRoleIds, Guid? hospitalId, CancellationToken cancellationToken)
    {
        try
        {
            await _userService.AssignRolesAsync(id, new AssignUserRolesRequest(selectedRoleIds ?? [], hospitalId), cancellationToken);
            TempData["Success"] = "User roles saved.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(ManageAccess), new { id });
    }

    [HttpPost]
    [HasPermission("Users.User.AssignPermission")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignUserPermissions(
        Guid id,
        List<Guid>? grantPermissionIds,
        List<Guid>? denyPermissionIds,
        string? reason,
        CancellationToken cancellationToken)
    {
        try
        {
            var grants = (grantPermissionIds ?? []).Distinct();
            var denies = (denyPermissionIds ?? []).Distinct().ToHashSet();

            var list = new List<UserPermissionOverrideInput>();
            foreach (var gid in grants.Where(g => !denies.Contains(g)))
            {
                list.Add(new UserPermissionOverrideInput(gid, true, null, reason));
            }
            foreach (var did in denies)
            {
                list.Add(new UserPermissionOverrideInput(did, false, null, reason));
            }

            await _userService.AssignUserPermissionsAsync(id, new AssignUserPermissionsRequest(list), cancellationToken);
            TempData["Success"] = "User-specific permission overrides updated.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(ManageAccess), new { id });
    }

    [HttpPost]
    [HasPermission("Users.User.AssignScope")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignScopes(
        Guid id,
        Guid hospitalId,
        string? hospitalName,
        Guid? branchId,
        string? branchName,
        Guid? departmentId,
        string? departmentName,
        CancellationToken cancellationToken)
    {
        try
        {
            var hospitals = new List<HospitalScopeInput> { new(hospitalId, null, hospitalName, true) };
            var branches = branchId.HasValue
                ? new List<BranchScopeInput> { new(hospitalId, branchId.Value, null, branchName, true) }
                : null;
            var departments = departmentId.HasValue
                ? new List<DepartmentScopeInput> { new(hospitalId, branchId, departmentId.Value, null, departmentName, true) }
                : null;

            await _userService.AssignScopesAsync(id, new AssignUserScopesRequest(hospitals, branches, departments), cancellationToken);
            TempData["Success"] = "Hospital, branch, and department scopes updated.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(ManageAccess), new { id });
    }

    [HttpPost]
    [HasPermission("Users.User.ResetPassword")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdminResetPassword(Guid id, string newPassword, CancellationToken cancellationToken)
    {
        try
        {
            await _userService.AdminResetPasswordAsync(id, new AdminResetUserPasswordRequest(newPassword, true), cancellationToken);
            TempData["Success"] = "Password reset successfully. User must change password at next sign in.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = string.Join(" ", ex.Errors);
        }
        return RedirectToAction(nameof(ManageAccess), new { id });
    }
}

using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Enums;
using HMS.Infrastructure.Security;
using HMS.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.Web.Controllers;

[Authorize]
public sealed class RbacController : Controller
{
    private readonly IRolePermissionService _roleService;

    public RbacController(IRolePermissionService roleService)
    {
        _roleService = roleService;
    }

    [HttpGet]
    [HasPermission("Roles.Role.View")]
    public async Task<IActionResult> Roles([FromQuery] RoleListQuery query, CancellationToken cancellationToken)
    {
        if (query.PageSize == 20)
            query.PageSize = 100;

        var result = await _roleService.GetRolesAsync(query, cancellationToken);
        ViewBag.Query = query;
        return View(result);
    }

    [HttpGet]
    [HasPermission("Roles.Role.Create")]
    public IActionResult CreateRole() => View(new RoleFormViewModel());

    [HttpPost]
    [HasPermission("Roles.Role.Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateRole(RoleFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            var created = await _roleService.CreateRoleAsync(
                new CreateRoleRequest(model.Name, model.Description, model.Category, model.HospitalId),
                cancellationToken);
            TempData["Success"] = $"Custom role '{created.Name}' created.";
            return RedirectToAction(nameof(Matrix), new { roleId = created.Id });
        }
        catch (AppException ex)
        {
            foreach (var err in ex.Errors)
                ModelState.AddModelError(string.Empty, err);
            return View(model);
        }
    }

    [HttpGet]
    [HasPermission("Roles.Role.Edit")]
    public async Task<IActionResult> EditRole(Guid id, CancellationToken cancellationToken)
    {
        var role = await _roleService.GetRoleByIdAsync(id, cancellationToken);
        return View(new RoleFormViewModel
        {
            Id = role.Id,
            Name = role.Name,
            Description = role.Description,
            Category = role.Category,
            HospitalId = role.HospitalId
        });
    }

    [HttpPost]
    [HasPermission("Roles.Role.Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditRole(RoleFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || !model.Id.HasValue)
            return View(model);

        try
        {
            await _roleService.UpdateRoleAsync(
                model.Id.Value,
                new UpdateRoleRequest(model.Name, model.Description, model.Category),
                cancellationToken);
            TempData["Success"] = "Custom role updated.";
            return RedirectToAction(nameof(Roles));
        }
        catch (AppException ex)
        {
            foreach (var err in ex.Errors)
                ModelState.AddModelError(string.Empty, err);
            return View(model);
        }
    }

    [HttpPost]
    [HasPermission("Roles.Role.Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteRole(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _roleService.DeleteRoleAsync(id, cancellationToken);
            TempData["Success"] = "Custom role deleted.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Roles));
    }

    [HttpGet]
    [HasPermission("Permissions.Permission.View")]
    public async Task<IActionResult> Matrix(
        RoleCategory? category,
        Guid? roleId,
        string? module,
        string? search,
        CancellationToken cancellationToken)
    {
        var matrix = await _roleService.GetPermissionMatrixAsync(category, cancellationToken);
        var selectedRoleId = roleId ?? matrix.Roles.FirstOrDefault()?.Id;
        var activeRole = selectedRoleId.HasValue
            ? await _roleService.GetRoleByIdAsync(selectedRoleId.Value, cancellationToken)
            : null;

        if (!string.IsNullOrWhiteSpace(search) || !string.IsNullOrWhiteSpace(module))
        {
            var filteredGroups = await _roleService.GetPermissionGroupsAsync(search, module, cancellationToken);
            matrix = new PermissionMatrixDto(matrix.Roles, filteredGroups, matrix.RolePermissionMap);
        }

        return View(new PermissionMatrixViewModel
        {
            SelectedCategory = category,
            SelectedRoleId = selectedRoleId,
            ModuleFilter = module,
            Search = search,
            Matrix = matrix,
            ActiveRole = activeRole
        });
    }

    [HttpPost]
    [HasPermission("Permissions.Permission.Manage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveRolePermissions(
        Guid roleId,
        List<Guid>? permissionIds,
        RoleCategory? category,
        CancellationToken cancellationToken)
    {
        try
        {
            await _roleService.AssignPermissionsToRoleAsync(
                roleId,
                new AssignRolePermissionsRequest(permissionIds ?? []),
                cancellationToken);
            TempData["Success"] = "Role permissions updated and audited.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Matrix), new { category, roleId });
    }
}

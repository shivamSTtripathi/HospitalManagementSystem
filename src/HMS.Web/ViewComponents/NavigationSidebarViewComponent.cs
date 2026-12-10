using HMS.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace HMS.Web.ViewComponents;

public sealed class NavigationSidebarViewModel
{
    public bool IsAuthenticated { get; init; }
    public string? PortalType { get; init; }
    public string? FullName { get; init; }
    public IReadOnlySet<string> Permissions { get; init; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    public bool Has(string permissionCode) => Permissions.Contains(permissionCode);
}

public sealed class NavigationSidebarViewComponent : ViewComponent
{
    private readonly ICurrentUserService _currentUser;
    private readonly IPermissionEvaluator _permissionEvaluator;

    public NavigationSidebarViewComponent(
        ICurrentUserService currentUser,
        IPermissionEvaluator permissionEvaluator)
    {
        _currentUser = currentUser;
        _permissionEvaluator = permissionEvaluator;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (!_currentUser.IsAuthenticated || !_currentUser.UserGuidId.HasValue)
        {
            return View(new NavigationSidebarViewModel { IsAuthenticated = false });
        }

        var permissions = await _permissionEvaluator.GetEffectivePermissionsAsync(
            _currentUser.UserGuidId.Value,
            _currentUser.HospitalId,
            HttpContext.RequestAborted);

        var portalType = HttpContext.User.FindFirst("portal_type")?.Value;
        var fullName = HttpContext.User.FindFirst("full_name")?.Value ?? _currentUser.UserName;

        return View(new NavigationSidebarViewModel
        {
            IsAuthenticated = true,
            PortalType = portalType,
            FullName = fullName,
            Permissions = permissions.ToHashSet(StringComparer.OrdinalIgnoreCase)
        });
    }
}

using HMS.Application.Interfaces;
using HMS.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.Web.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize]
[HasPermission("Platform.Dashboard.View")]
public sealed class DashboardController : Controller
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = await _dashboardService.GetSuperAdminDashboardAsync(cancellationToken);
        return View(model);
    }
}

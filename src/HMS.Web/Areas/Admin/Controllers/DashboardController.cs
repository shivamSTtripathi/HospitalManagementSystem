using HMS.Application.Interfaces;
using HMS.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize]
[HasPermission("Dashboard.HospitalAdmin.View")]
public sealed class DashboardController : Controller
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(Guid? hospitalId, CancellationToken cancellationToken)
    {
        var model = await _dashboardService.GetHospitalAdminDashboardAsync(hospitalId, cancellationToken);
        return View(model);
    }
}

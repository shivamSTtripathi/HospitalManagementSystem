using HMS.Application.Interfaces;
using HMS.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.Web.Areas.Patient.Controllers;

[Area("Patient")]
[Authorize]
[HasPermission("Dashboard.Patient.View")]
public sealed class DashboardController : Controller
{
    private readonly IDashboardService _dashboardService;
    private readonly ICurrentUserService _currentUser;

    public DashboardController(IDashboardService dashboardService, ICurrentUserService currentUser)
    {
        _dashboardService = dashboardService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (!_currentUser.UserGuidId.HasValue)
            return Challenge();

        var model = await _dashboardService.GetPatientDashboardAsync(_currentUser.UserGuidId.Value, cancellationToken);
        return View(model);
    }
}

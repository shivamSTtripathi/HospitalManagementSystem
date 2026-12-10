using System.Diagnostics;
using HMS.Application.Common.Models;
using HMS.Application.Interfaces;
using HMS.Application.Services;
using HMS.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace HMS.Web.Controllers;

public sealed class HomeController : Controller
{
    private readonly IDatabaseHealthService _databaseHealthService;
    private readonly ISystemSettingService _systemSettingService;
    private readonly IFeatureFlagService _featureFlagService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IHostEnvironment _environment;

    public HomeController(
        IDatabaseHealthService databaseHealthService,
        ISystemSettingService systemSettingService,
        IFeatureFlagService featureFlagService,
        IDateTimeProvider dateTimeProvider,
        IHostEnvironment environment)
    {
        _databaseHealthService = databaseHealthService;
        _systemSettingService = systemSettingService;
        _featureFlagService = featureFlagService;
        _dateTimeProvider = dateTimeProvider;
        _environment = environment;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var dbHealth = await _databaseHealthService.CheckAsync(cancellationToken);

        IReadOnlyList<HMS.Application.DTOs.SystemSettingDto> settings = [];
        IReadOnlyList<HMS.Application.DTOs.FeatureFlagDto> flags = [];

        if (dbHealth.CanConnect && dbHealth.PendingMigrationsCount == 0)
        {
            var pagedSettings = await _systemSettingService.GetPagedAsync(new PagedRequest { PageSize = 20 }, null, cancellationToken);
            settings = pagedSettings.Items;
            flags = await _featureFlagService.GetAllAsync(cancellationToken);
        }

        var vm = new FoundationStatusViewModel
        {
            EnvironmentName = _environment.EnvironmentName,
            CheckedAtUtc = _dateTimeProvider.UtcNow,
            Database = dbHealth,
            PlatformSettings = settings,
            FeatureFlags = flags
        };

        return View(vm);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

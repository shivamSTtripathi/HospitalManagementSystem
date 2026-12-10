using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.Web.Controllers;

[Authorize]
public sealed class AuditLogsController : Controller
{
    private readonly IAuditService _auditService;

    public AuditLogsController(IAuditService auditService)
    {
        _auditService = auditService;
    }

    [HttpGet]
    [HasPermission("AuditLogs.AuditLog.View")]
    public async Task<IActionResult> Index([FromQuery] AuditLogQuery query, CancellationToken cancellationToken)
    {
        var result = await _auditService.GetAuditLogsAsync(query, cancellationToken);
        ViewBag.Query = query;
        return View(result);
    }

    [HttpGet]
    [HasPermission("AuditLogs.AuthLog.View")]
    public async Task<IActionResult> AuthLogs([FromQuery] AuthLogQuery query, CancellationToken cancellationToken)
    {
        var result = await _auditService.GetAuthenticationLogsAsync(query, cancellationToken);
        ViewBag.Query = query;
        return View(result);
    }
}

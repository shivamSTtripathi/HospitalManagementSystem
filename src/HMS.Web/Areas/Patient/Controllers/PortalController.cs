using FluentValidation;
using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.Web.Areas.Patient.Controllers;

[Area("Patient")]
[Authorize]
[HasPermission("Telemedicine.Portal.Access")]
public sealed class PortalController : Controller
{
    private readonly ITelemedicineAndPortalService _portalService;
    private readonly IValidator<SubmitPatientFeedbackRequest> _feedbackValidator;

    public PortalController(
        ITelemedicineAndPortalService portalService,
        IValidator<SubmitPatientFeedbackRequest> feedbackValidator)
    {
        _portalService = portalService;
        _feedbackValidator = feedbackValidator;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        try
        {
            var summary = await _portalService.GetOwnPortalSummaryAsync(cancellationToken);
            return View(summary);
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction("Index", "Dashboard", new { area = "Patient" });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitFeedback(SubmitPatientFeedbackRequest request, CancellationToken cancellationToken)
    {
        var val = await _feedbackValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index));
        }

        try
        {
            await _portalService.SubmitOwnFeedbackAsync(request, cancellationToken);
            TempData["Success"] = "Thank you for your feedback.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecordConsent(Guid sessionId, CancellationToken cancellationToken)
    {
        try
        {
            await _portalService.RecordOwnSessionConsentAsync(sessionId, cancellationToken);
            TempData["Success"] = "Telemedicine session consent recorded.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }
}

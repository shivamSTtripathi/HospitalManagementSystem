using FluentValidation;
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
public sealed class NursingController : Controller
{
    private readonly IIpdAdmissionService _admissionService;
    private readonly INursingService _nursingService;
    private readonly IValidator<AssignNurseRequest> _assignValidator;
    private readonly IValidator<RecordNursingVitalsRequest> _vitalsValidator;
    private readonly IValidator<CreateNursingNoteRequest> _noteValidator;
    private readonly IValidator<ScheduleMarRequest> _marValidator;

    public NursingController(
        IIpdAdmissionService admissionService,
        INursingService nursingService,
        IValidator<AssignNurseRequest> assignValidator,
        IValidator<RecordNursingVitalsRequest> vitalsValidator,
        IValidator<CreateNursingNoteRequest> noteValidator,
        IValidator<ScheduleMarRequest> marValidator)
    {
        _admissionService = admissionService;
        _nursingService = nursingService;
        _assignValidator = assignValidator;
        _vitalsValidator = vitalsValidator;
        _noteValidator = noteValidator;
        _marValidator = marValidator;
    }

    [HttpGet]
    [HasPermission("Nursing.Care.View")]
    public async Task<IActionResult> Index(Guid? admissionId, CancellationToken cancellationToken)
    {
        if (!admissionId.HasValue)
            return RedirectToAction(nameof(AdmissionsController.Index), "Admissions");

        var admission = await _admissionService.GetAdmissionByIdAsync(admissionId.Value, cancellationToken);
        var assignments = await _nursingService.GetNursingAssignmentsAsync(admissionId.Value, cancellationToken);
        var vitals = await _nursingService.GetVitalsAsync(admissionId.Value, cancellationToken);
        var notes = await _nursingService.GetNursingNotesAsync(admissionId.Value, cancellationToken);
        var mar = await _nursingService.GetMarRecordsAsync(admissionId.Value, cancellationToken);

        return View(new NursingCareViewModel
        {
            Admission = admission,
            Assignments = assignments,
            Vitals = vitals,
            Notes = notes,
            MarRecords = mar
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Nursing.Assignment.Manage")]
    public async Task<IActionResult> AssignNurse(Guid admissionId, AssignNurseRequest assignNurse, CancellationToken cancellationToken)
    {
        var val = await _assignValidator.ValidateAsync(assignNurse, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { admissionId });
        }

        try
        {
            await _nursingService.AssignNurseAsync(admissionId, assignNurse, cancellationToken);
            TempData["Success"] = $"Nurse '{assignNurse.NurseName}' assigned to {assignNurse.ShiftName} shift.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { admissionId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Nursing.Care.Record")]
    public async Task<IActionResult> RecordVitals(Guid admissionId, RecordNursingVitalsRequest recordVitals, CancellationToken cancellationToken)
    {
        var val = await _vitalsValidator.ValidateAsync(recordVitals, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { admissionId });
        }

        try
        {
            await _nursingService.RecordVitalsAsync(admissionId, recordVitals, cancellationToken);
            TempData["Success"] = "Nursing vitals recorded.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { admissionId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Nursing.Care.Record")]
    public async Task<IActionResult> AddNote(Guid admissionId, CreateNursingNoteRequest addNote, CancellationToken cancellationToken)
    {
        var val = await _noteValidator.ValidateAsync(addNote, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { admissionId });
        }

        try
        {
            await _nursingService.AddNursingNoteAsync(admissionId, addNote, cancellationToken);
            TempData["Success"] = "Nursing note saved.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { admissionId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Nursing.MAR.Administer")]
    public async Task<IActionResult> ScheduleMar(Guid admissionId, ScheduleMarRequest scheduleMar, CancellationToken cancellationToken)
    {
        var val = await _marValidator.ValidateAsync(scheduleMar, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { admissionId });
        }

        try
        {
            await _nursingService.ScheduleMarAsync(admissionId, scheduleMar, cancellationToken);
            TempData["Success"] = "MAR dose scheduled.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { admissionId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Nursing.MAR.Administer")]
    public async Task<IActionResult> ExecuteMar(Guid marId, Guid admissionId, MarStatus status, string? notes, CancellationToken cancellationToken)
    {
        try
        {
            await _nursingService.ExecuteMarAsync(marId, new ExecuteMarRequest { Status = status, Notes = notes }, cancellationToken);
            TempData["Success"] = $"MAR marked {status}.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { admissionId });
    }
}

using FluentValidation;
using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Infrastructure.Security;
using HMS.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.Web.Controllers;

[Authorize]
public sealed class OperationTheatreController : Controller
{
    private readonly IOperationTheatreService _otService;
    private readonly IHospitalService _hospitalService;
    private readonly IBranchService _branchService;
    private readonly IPatientService _patientService;
    private readonly IDoctorService _doctorService;
    private readonly IValidator<CreateOperatingTheatreRequest> _otValidator;
    private readonly IValidator<ScheduleSurgeryRequest> _surgeryValidator;

    public OperationTheatreController(
        IOperationTheatreService otService,
        IHospitalService hospitalService,
        IBranchService branchService,
        IPatientService patientService,
        IDoctorService doctorService,
        IValidator<CreateOperatingTheatreRequest> otValidator,
        IValidator<ScheduleSurgeryRequest> surgeryValidator)
    {
        _otService = otService;
        _hospitalService = hospitalService;
        _branchService = branchService;
        _patientService = patientService;
        _doctorService = doctorService;
        _otValidator = otValidator;
        _surgeryValidator = surgeryValidator;
    }

    [HttpGet]
    [HasPermission("OT.Schedule.View")]
    public async Task<IActionResult> Index(Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken)
    {
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var selectedHospitalId = hospitalId ?? hospitals.FirstOrDefault()?.Id;
        var branches = selectedHospitalId.HasValue
            ? (await _branchService.GetBranchesAsync(new BranchListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 100 }, cancellationToken)).Items
            : [];
        var selectedBranchId = branchId ?? branches.FirstOrDefault()?.Id;

        return View(new OtIndexViewModel
        {
            HospitalId = selectedHospitalId,
            BranchId = selectedBranchId,
            Hospitals = hospitals,
            Branches = branches,
            Patients = (await _patientService.GetPatientsAsync(new PatientListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items,
            Doctors = (await _doctorService.GetDoctorsAsync(new DoctorListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items,
            Theatres = await _otService.GetTheatresAsync(selectedHospitalId, selectedBranchId, cancellationToken),
            Surgeries = await _otService.GetSurgeriesAsync(selectedHospitalId, selectedBranchId, cancellationToken)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("OT.Schedule.Manage")]
    public async Task<IActionResult> CreateTheatre(CreateOperatingTheatreRequest request, CancellationToken cancellationToken)
    {
        var val = await _otValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId = request.BranchId });
        }

        try
        {
            var created = await _otService.CreateTheatreAsync(request, cancellationToken);
            TempData["Success"] = $"Operating Theatre {created.Code} ({created.Name}) created.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId = request.BranchId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("OT.Schedule.Manage")]
    public async Task<IActionResult> ScheduleSurgery(ScheduleSurgeryRequest request, CancellationToken cancellationToken)
    {
        var val = await _surgeryValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId = request.BranchId });
        }

        try
        {
            var created = await _otService.ScheduleSurgeryAsync(request, cancellationToken);
            TempData["Success"] = $"Surgery {created.SurgeryNumber} scheduled.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId = request.BranchId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("OT.Record.Manage")]
    public async Task<IActionResult> CompletePreOp(Guid id, CompletePreOpChecklistRequest request, Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken)
    {
        try
        {
            await _otService.CompletePreOpChecklistAsync(id, request, cancellationToken);
            TempData["Success"] = "Pre-op safety checklist and consent recorded.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { hospitalId, branchId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("OT.Record.Manage")]
    public async Task<IActionResult> StartSurgery(Guid id, Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken)
    {
        try
        {
            await _otService.StartSurgeryAsync(id, cancellationToken);
            TempData["Success"] = "Surgery started.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { hospitalId, branchId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("OT.Record.Manage")]
    public async Task<IActionResult> CompleteSurgery(Guid id, CompleteSurgeryRequest request, Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken)
    {
        try
        {
            await _otService.CompleteSurgeryAsync(id, request, cancellationToken);
            TempData["Success"] = "Surgery completed and operative notes saved.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { hospitalId, branchId });
    }
}

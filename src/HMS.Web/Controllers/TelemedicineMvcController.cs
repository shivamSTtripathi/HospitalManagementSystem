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
public sealed class TelemedicineController : Controller
{
    private readonly ITelemedicineAndPortalService _service;
    private readonly IHospitalService _hospitalService;
    private readonly IBranchService _branchService;
    private readonly IPatientService _patientService;
    private readonly IDoctorService _doctorService;
    private readonly IValidator<ScheduleTelemedicineSessionRequest> _validator;

    public TelemedicineController(
        ITelemedicineAndPortalService service,
        IHospitalService hospitalService,
        IBranchService branchService,
        IPatientService patientService,
        IDoctorService doctorService,
        IValidator<ScheduleTelemedicineSessionRequest> validator)
    {
        _service = service;
        _hospitalService = hospitalService;
        _branchService = branchService;
        _patientService = patientService;
        _doctorService = doctorService;
        _validator = validator;
    }

    [HttpGet]
    [HasPermission("Telemedicine.Session.View")]
    public async Task<IActionResult> Index(Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken)
    {
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var selectedHospitalId = hospitalId ?? hospitals.FirstOrDefault()?.Id;
        var branches = selectedHospitalId.HasValue
            ? (await _branchService.GetBranchesAsync(new BranchListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 100 }, cancellationToken)).Items
            : [];
        var selectedBranchId = branchId ?? branches.FirstOrDefault()?.Id;

        return View(new TelemedicineIndexViewModel
        {
            HospitalId = selectedHospitalId,
            BranchId = selectedBranchId,
            Hospitals = hospitals,
            Branches = branches,
            Patients = (await _patientService.GetPatientsAsync(new PatientListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items,
            Doctors = (await _doctorService.GetDoctorsAsync(new DoctorListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items,
            Sessions = await _service.GetSessionsAsync(selectedHospitalId, null, cancellationToken)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Telemedicine.Session.Manage")]
    public async Task<IActionResult> ScheduleSession(ScheduleTelemedicineSessionRequest request, CancellationToken cancellationToken)
    {
        var val = await _validator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId = request.BranchId });
        }

        try
        {
            var created = await _service.ScheduleSessionAsync(request, cancellationToken);
            TempData["Success"] = $"Telemedicine session {created.SessionNumber} scheduled.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId = request.BranchId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Telemedicine.Session.Manage")]
    public async Task<IActionResult> StartSession(Guid id, Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken)
    {
        try
        {
            await _service.StartSessionAsync(id, cancellationToken);
            TempData["Success"] = "Telemedicine session started.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { hospitalId, branchId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Telemedicine.Session.Manage")]
    public async Task<IActionResult> CompleteSession(Guid id, CompleteTelemedicineSessionRequest request, Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken)
    {
        try
        {
            await _service.CompleteSessionAsync(id, request, cancellationToken);
            TempData["Success"] = "Telemedicine session completed.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { hospitalId, branchId });
    }
}

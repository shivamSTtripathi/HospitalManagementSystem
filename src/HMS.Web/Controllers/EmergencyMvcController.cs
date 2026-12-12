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
public sealed class EmergencyController : Controller
{
    private readonly IEmergencyService _emergencyService;
    private readonly IHospitalService _hospitalService;
    private readonly IBranchService _branchService;
    private readonly IDepartmentService _departmentService;
    private readonly IDoctorService _doctorService;
    private readonly IPatientService _patientService;
    private readonly IWardAndBedService _wardAndBedService;
    private readonly IValidator<RegisterEmergencyCaseRequest> _registerValidator;
    private readonly IValidator<RecordTriageRequest> _triageValidator;
    private readonly IValidator<AdmitEmergencyToIpdRequest> _admitValidator;
    private readonly IValidator<CloseEmergencyCaseRequest> _closeValidator;

    public EmergencyController(
        IEmergencyService emergencyService,
        IHospitalService hospitalService,
        IBranchService branchService,
        IDepartmentService departmentService,
        IDoctorService doctorService,
        IPatientService patientService,
        IWardAndBedService wardAndBedService,
        IValidator<RegisterEmergencyCaseRequest> registerValidator,
        IValidator<RecordTriageRequest> triageValidator,
        IValidator<AdmitEmergencyToIpdRequest> admitValidator,
        IValidator<CloseEmergencyCaseRequest> closeValidator)
    {
        _emergencyService = emergencyService;
        _hospitalService = hospitalService;
        _branchService = branchService;
        _departmentService = departmentService;
        _doctorService = doctorService;
        _patientService = patientService;
        _wardAndBedService = wardAndBedService;
        _registerValidator = registerValidator;
        _triageValidator = triageValidator;
        _admitValidator = admitValidator;
        _closeValidator = closeValidator;
    }

    [HttpGet]
    [HasPermission("Emergency.Case.View")]
    public async Task<IActionResult> Index([FromQuery] EmergencyListQuery query, CancellationToken cancellationToken)
    {
        var result = await _emergencyService.GetEmergencyCasesAsync(query, cancellationToken);
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var selectedHospitalId = query.HospitalId ?? hospitals.FirstOrDefault()?.Id;
        var branches = selectedHospitalId.HasValue
            ? (await _branchService.GetBranchesAsync(new BranchListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 100 }, cancellationToken)).Items
            : [];
        var departments = selectedHospitalId.HasValue
            ? (await _departmentService.GetDepartmentsAsync(new DepartmentListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items
            : [];
        var doctors = (await _doctorService.GetDoctorsAsync(new DoctorListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items;
        var patients = (await _patientService.GetPatientsAsync(new PatientListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items;

        return View(new EmergencyBoardViewModel
        {
            Query = query,
            Result = result,
            Hospitals = hospitals,
            Branches = branches,
            Departments = departments,
            Doctors = doctors,
            Patients = patients,
            Register = new RegisterEmergencyCaseRequest
            {
                HospitalId = selectedHospitalId ?? Guid.Empty,
                BranchId = branches.FirstOrDefault()?.Id ?? Guid.Empty
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Emergency.Case.Register")]
    public async Task<IActionResult> Register(RegisterEmergencyCaseRequest register, CancellationToken cancellationToken)
    {
        var val = await _registerValidator.ValidateAsync(register, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = register.HospitalId });
        }

        try
        {
            var created = await _emergencyService.RegisterEmergencyCaseAsync(register, cancellationToken);
            TempData["Success"] = $"Emergency case {created.EmergencyNumber} registered ({created.TriageCategory}).";
            return RedirectToAction(nameof(Details), new { id = created.Id });
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index), new { hospitalId = register.HospitalId });
        }
    }

    [HttpGet]
    [HasPermission("Emergency.Case.View")]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var c = await _emergencyService.GetEmergencyCaseByIdAsync(id, cancellationToken);
        var departments = (await _departmentService.GetDepartmentsAsync(new DepartmentListQuery { HospitalId = c.HospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items;
        var doctors = (await _doctorService.GetDoctorsAsync(new DoctorListQuery { HospitalId = c.HospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items;
        var patients = (await _patientService.GetPatientsAsync(new PatientListQuery { HospitalId = c.HospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items;
        var availableBeds = await _wardAndBedService.GetBedsAsync(new BedListQuery { HospitalId = c.HospitalId, BranchId = c.BranchId, Status = BedStatus.Available, IsActive = true }, cancellationToken);

        return View(new EmergencyDetailsViewModel
        {
            Case = c,
            Departments = departments,
            Doctors = doctors,
            Patients = patients,
            AvailableBeds = availableBeds,
            Triage = new RecordTriageRequest { TriageLevel = c.TriageCategory },
            Treatment = new UpdateEmergencyTreatmentRequest { AssignedDoctorId = c.AssignedDoctorId, TreatmentNotes = c.TreatmentNotes },
            AdmitToIpd = new AdmitEmergencyToIpdRequest
            {
                DepartmentId = c.DepartmentId ?? departments.FirstOrDefault()?.Id ?? Guid.Empty,
                DoctorId = c.AssignedDoctorId ?? doctors.FirstOrDefault()?.Id ?? Guid.Empty,
                PatientId = c.PatientId,
                AdmittingDiagnosis = c.ChiefComplaint
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Emergency.Triage.Record")]
    public async Task<IActionResult> RecordTriage(Guid id, RecordTriageRequest triage, CancellationToken cancellationToken)
    {
        var val = await _triageValidator.ValidateAsync(triage, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            await _emergencyService.RecordTriageAsync(id, triage, cancellationToken);
            TempData["Success"] = "Triage assessment recorded.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Emergency.Treatment.Manage")]
    public async Task<IActionResult> UpdateTreatment(Guid id, UpdateEmergencyTreatmentRequest treatment, CancellationToken cancellationToken)
    {
        try
        {
            await _emergencyService.UpdateTreatmentAsync(id, treatment, cancellationToken);
            TempData["Success"] = "Emergency treatment updated.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Emergency.Treatment.Manage")]
    public async Task<IActionResult> AdmitToIpd(Guid id, AdmitEmergencyToIpdRequest admitToIpd, CancellationToken cancellationToken)
    {
        var val = await _admitValidator.ValidateAsync(admitToIpd, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            var admission = await _emergencyService.AdmitToIpdAsync(id, admitToIpd, cancellationToken);
            TempData["Success"] = $"Patient admitted to IPD ({admission.AdmissionNumber}).";
            return RedirectToAction(nameof(AdmissionsController.Details), "Admissions", new { id = admission.Id });
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Emergency.Case.Close")]
    public async Task<IActionResult> Close(Guid id, CloseEmergencyCaseRequest close, CancellationToken cancellationToken)
    {
        var val = await _closeValidator.ValidateAsync(close, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            await _emergencyService.CloseEmergencyCaseAsync(id, close, cancellationToken);
            TempData["Success"] = $"Emergency case closed ({close.OutcomeStatus}).";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }
}

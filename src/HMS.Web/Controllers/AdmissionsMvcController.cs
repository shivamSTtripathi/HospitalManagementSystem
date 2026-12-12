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
public sealed class AdmissionsController : Controller
{
    private readonly IIpdAdmissionService _admissionService;
    private readonly IWardAndBedService _wardAndBedService;
    private readonly IHospitalService _hospitalService;
    private readonly IBranchService _branchService;
    private readonly IDepartmentService _departmentService;
    private readonly IDoctorService _doctorService;
    private readonly IPatientService _patientService;
    private readonly IValidator<CreateAdmissionRequest> _createValidator;
    private readonly IValidator<AllocateOrTransferBedRequest> _bedValidator;
    private readonly IValidator<CreateIpdProgressNoteRequest> _noteValidator;
    private readonly IValidator<PlanDischargeRequest> _planValidator;
    private readonly IValidator<FinalizeDischargeRequest> _finalizeValidator;

    public AdmissionsController(
        IIpdAdmissionService admissionService,
        IWardAndBedService wardAndBedService,
        IHospitalService hospitalService,
        IBranchService branchService,
        IDepartmentService departmentService,
        IDoctorService doctorService,
        IPatientService patientService,
        IValidator<CreateAdmissionRequest> createValidator,
        IValidator<AllocateOrTransferBedRequest> bedValidator,
        IValidator<CreateIpdProgressNoteRequest> noteValidator,
        IValidator<PlanDischargeRequest> planValidator,
        IValidator<FinalizeDischargeRequest> finalizeValidator)
    {
        _admissionService = admissionService;
        _wardAndBedService = wardAndBedService;
        _hospitalService = hospitalService;
        _branchService = branchService;
        _departmentService = departmentService;
        _doctorService = doctorService;
        _patientService = patientService;
        _createValidator = createValidator;
        _bedValidator = bedValidator;
        _noteValidator = noteValidator;
        _planValidator = planValidator;
        _finalizeValidator = finalizeValidator;
    }

    [HttpGet]
    [HasPermission("IPD.Admission.View")]
    public async Task<IActionResult> Index([FromQuery] AdmissionListQuery query, CancellationToken cancellationToken)
    {
        var result = await _admissionService.GetAdmissionsAsync(query, cancellationToken);
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var wards = await _wardAndBedService.GetWardsAsync(new WardListQuery { HospitalId = query.HospitalId, IsActive = true }, cancellationToken);
        return View(new AdmissionListViewModel { Query = query, Result = result, Hospitals = hospitals, Wards = wards });
    }

    [HttpGet]
    [HasPermission("IPD.Admission.Create")]
    public async Task<IActionResult> Create(Guid? hospitalId, Guid? patientId, CancellationToken cancellationToken)
    {
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var selectedHospitalId = hospitalId ?? hospitals.FirstOrDefault()?.Id;
        var branches = selectedHospitalId.HasValue
            ? (await _branchService.GetBranchesAsync(new BranchListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 100 }, cancellationToken)).Items
            : [];
        var departments = selectedHospitalId.HasValue
            ? (await _departmentService.GetDepartmentsAsync(new DepartmentListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items
            : [];
        var doctors = (await _doctorService.GetDoctorsAsync(new DoctorListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items;
        var patients = (await _patientService.GetPatientsAsync(new PatientListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items;
        var beds = await _wardAndBedService.GetBedsAsync(new BedListQuery { HospitalId = selectedHospitalId, Status = BedStatus.Available, IsActive = true }, cancellationToken);

        return View(new AdmissionCreateViewModel
        {
            Hospitals = hospitals,
            Branches = branches,
            Departments = departments,
            Doctors = doctors,
            Patients = patients,
            AvailableBeds = beds,
            Input = new CreateAdmissionRequest
            {
                HospitalId = selectedHospitalId ?? Guid.Empty,
                BranchId = branches.FirstOrDefault()?.Id ?? Guid.Empty,
                DepartmentId = departments.FirstOrDefault()?.Id ?? Guid.Empty,
                DoctorId = doctors.FirstOrDefault()?.Id ?? Guid.Empty,
                PatientId = patientId ?? patients.FirstOrDefault()?.Id ?? Guid.Empty
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("IPD.Admission.Create")]
    public async Task<IActionResult> Create(CreateAdmissionRequest input, CancellationToken cancellationToken)
    {
        var val = await _createValidator.ValidateAsync(input, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Create), new { hospitalId = input.HospitalId, patientId = input.PatientId });
        }

        try
        {
            var created = await _admissionService.CreateAdmissionAsync(input, cancellationToken);
            TempData["Success"] = $"Admission {created.AdmissionNumber} created ({created.Status}).";
            return RedirectToAction(nameof(Details), new { id = created.Id });
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Create), new { hospitalId = input.HospitalId, patientId = input.PatientId });
        }
    }

    [HttpGet]
    [HasPermission("IPD.Admission.View")]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var detail = await _admissionService.GetAdmissionByIdAsync(id, cancellationToken);
        var availableBeds = await _wardAndBedService.GetBedsAsync(new BedListQuery
        {
            HospitalId = detail.Admission.HospitalId,
            BranchId = detail.Admission.BranchId,
            Status = BedStatus.Available,
            IsActive = true
        }, cancellationToken);
        var doctors = (await _doctorService.GetDoctorsAsync(new DoctorListQuery { HospitalId = detail.Admission.HospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items;

        return View(new AdmissionDetailsViewModel
        {
            Detail = detail,
            AvailableBeds = availableBeds,
            Doctors = doctors,
            ProgressNote = new CreateIpdProgressNoteRequest { DoctorId = detail.Admission.DoctorId },
            PlanDischarge = new PlanDischargeRequest { FinalDiagnosis = detail.DischargeSummary?.FinalDiagnosis ?? detail.Admission.AdmittingDiagnosis },
            FinalizeDischarge = new FinalizeDischargeRequest
            {
                FinalDiagnosis = detail.DischargeSummary?.FinalDiagnosis ?? detail.Admission.AdmittingDiagnosis,
                TreatmentGiven = detail.DischargeSummary?.TreatmentGiven,
                ConditionAtDischarge = detail.DischargeSummary?.ConditionAtDischarge,
                DischargeMedicationsSummary = detail.DischargeSummary?.DischargeMedicationsSummary,
                FollowUpInstructions = detail.DischargeSummary?.FollowUpInstructions
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("IPD.Admission.Approve")]
    public async Task<IActionResult> Approve(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _admissionService.ApproveAdmissionAsync(id, cancellationToken);
            TempData["Success"] = "Admission approved.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Beds.Bed.Allocate")]
    public async Task<IActionResult> AllocateOrTransferBed(Guid id, AllocateOrTransferBedRequest allocateBed, CancellationToken cancellationToken)
    {
        var val = await _bedValidator.ValidateAsync(allocateBed, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            await _admissionService.AllocateOrTransferBedAsync(id, allocateBed, cancellationToken);
            TempData["Success"] = "Bed allocation/transfer completed.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("ClinicalRecords.Record.Create")]
    public async Task<IActionResult> AddProgressNote(Guid id, CreateIpdProgressNoteRequest progressNote, CancellationToken cancellationToken)
    {
        var val = await _noteValidator.ValidateAsync(progressNote, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            await _admissionService.AddProgressNoteAsync(id, progressNote, cancellationToken);
            TempData["Success"] = "Progress note added.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("IPD.Admission.Discharge")]
    public async Task<IActionResult> PlanDischarge(Guid id, PlanDischargeRequest planDischarge, CancellationToken cancellationToken)
    {
        var val = await _planValidator.ValidateAsync(planDischarge, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            await _admissionService.PlanDischargeAsync(id, planDischarge, cancellationToken);
            TempData["Success"] = "Discharge planned; awaiting departmental clearances.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken, HasPermission("IPD.DischargeClearance.Doctor")]
    public async Task<IActionResult> GrantDoctorClearance(Guid id, CancellationToken cancellationToken) =>
        await GrantClearanceCoreAsync(id, "Doctor", cancellationToken);

    [HttpPost, ValidateAntiForgeryToken, HasPermission("IPD.DischargeClearance.Nursing")]
    public async Task<IActionResult> GrantNursingClearance(Guid id, CancellationToken cancellationToken) =>
        await GrantClearanceCoreAsync(id, "Nursing", cancellationToken);

    [HttpPost, ValidateAntiForgeryToken, HasPermission("IPD.DischargeClearance.Pharmacy")]
    public async Task<IActionResult> GrantPharmacyClearance(Guid id, CancellationToken cancellationToken) =>
        await GrantClearanceCoreAsync(id, "Pharmacy", cancellationToken);

    [HttpPost, ValidateAntiForgeryToken, HasPermission("IPD.DischargeClearance.Billing")]
    public async Task<IActionResult> GrantBillingClearance(Guid id, CancellationToken cancellationToken) =>
        await GrantClearanceCoreAsync(id, "Billing", cancellationToken);

    private async Task<IActionResult> GrantClearanceCoreAsync(Guid id, string clearanceType, CancellationToken cancellationToken)
    {
        try
        {
            await _admissionService.GrantDischargeClearanceAsync(id, clearanceType, cancellationToken);
            TempData["Success"] = $"{clearanceType} clearance granted.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("IPD.Admission.Discharge")]
    public async Task<IActionResult> FinalizeDischarge(Guid id, FinalizeDischargeRequest finalizeDischarge, CancellationToken cancellationToken)
    {
        var val = await _finalizeValidator.ValidateAsync(finalizeDischarge, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            await _admissionService.FinalizeDischargeAsync(id, finalizeDischarge, cancellationToken);
            TempData["Success"] = "Patient discharged and bed released for cleaning.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }
}

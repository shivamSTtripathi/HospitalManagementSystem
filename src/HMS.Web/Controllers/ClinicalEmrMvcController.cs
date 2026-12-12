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
public sealed class ClinicalEmrController : Controller
{
    private readonly IClinicalEmrService _emrService;
    private readonly IHospitalService _hospitalService;
    private readonly IBranchService _branchService;
    private readonly IDepartmentService _departmentService;
    private readonly IDoctorService _doctorService;
    private readonly IPatientService _patientService;
    private readonly IValidator<CreateClinicalRecordRequest> _createValidator;
    private readonly IValidator<UpdateClinicalRecordRequest> _updateValidator;
    private readonly IValidator<AmendClinicalRecordRequest> _amendValidator;
    private readonly IValidator<CreatePatientAllergyRequest> _allergyValidator;

    public ClinicalEmrController(
        IClinicalEmrService emrService,
        IHospitalService hospitalService,
        IBranchService branchService,
        IDepartmentService departmentService,
        IDoctorService doctorService,
        IPatientService patientService,
        IValidator<CreateClinicalRecordRequest> createValidator,
        IValidator<UpdateClinicalRecordRequest> updateValidator,
        IValidator<AmendClinicalRecordRequest> amendValidator,
        IValidator<CreatePatientAllergyRequest> allergyValidator)
    {
        _emrService = emrService;
        _hospitalService = hospitalService;
        _branchService = branchService;
        _departmentService = departmentService;
        _doctorService = doctorService;
        _patientService = patientService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _amendValidator = amendValidator;
        _allergyValidator = allergyValidator;
    }

    [HttpGet]
    [HasPermission("ClinicalRecords.Record.View")]
    public async Task<IActionResult> Index([FromQuery] ClinicalRecordListQuery query, CancellationToken cancellationToken)
    {
        var result = await _emrService.GetClinicalRecordsAsync(query, cancellationToken);
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var defaultHospitalId = query.HospitalId ?? hospitals.FirstOrDefault()?.Id;
        var branches = defaultHospitalId.HasValue
            ? (await _branchService.GetBranchesAsync(new BranchListQuery { HospitalId = defaultHospitalId, IsActive = true, PageSize = 100 }, cancellationToken)).Items
            : [];
        var departments = defaultHospitalId.HasValue
            ? (await _departmentService.GetDepartmentsAsync(new DepartmentListQuery { HospitalId = defaultHospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items
            : [];
        var doctors = (await _doctorService.GetDoctorsAsync(new DoctorListQuery { HospitalId = defaultHospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items;
        var patients = (await _patientService.GetPatientsAsync(new PatientListQuery { HospitalId = defaultHospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items;

        return View(new ClinicalEmrIndexViewModel
        {
            Query = query,
            Result = result,
            Hospitals = hospitals,
            Branches = branches,
            Departments = departments,
            Doctors = doctors,
            Patients = patients,
            Create = new CreateClinicalRecordRequest
            {
                HospitalId = defaultHospitalId ?? Guid.Empty,
                BranchId = branches.FirstOrDefault()?.Id ?? Guid.Empty,
                DepartmentId = departments.FirstOrDefault()?.Id ?? Guid.Empty
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("ClinicalRecords.Record.Create")]
    public async Task<IActionResult> Create(CreateClinicalRecordRequest create, CancellationToken cancellationToken)
    {
        var val = await _createValidator.ValidateAsync(create, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = create.HospitalId });
        }

        try
        {
            var created = await _emrService.CreateClinicalRecordAsync(create, cancellationToken);
            TempData["Success"] = $"EMR record {created.RecordNumber} created as Draft.";
            return RedirectToAction(nameof(Details), new { id = created.Id });
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index), new { hospitalId = create.HospitalId });
        }
    }

    [HttpGet]
    [HasPermission("ClinicalRecords.Record.View")]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var record = await _emrService.GetClinicalRecordByIdAsync(id, cancellationToken);
        var allergies = await _emrService.GetPatientAllergiesAsync(record.PatientId, cancellationToken);

        return View(new ClinicalEmrDetailsViewModel
        {
            Record = record,
            PatientAllergies = allergies,
            UpdateDraft = new UpdateClinicalRecordRequest
            {
                Title = record.Title,
                PresentComplaints = record.PresentComplaints,
                MedicalHistory = record.MedicalHistory,
                SurgicalHistory = record.SurgicalHistory,
                FamilyHistory = record.FamilyHistory,
                ExaminationFindings = record.ExaminationFindings,
                Diagnosis = record.Diagnosis,
                TreatmentPlan = record.TreatmentPlan
            },
            Amend = new AmendClinicalRecordRequest
            {
                Title = record.Title,
                PresentComplaints = record.PresentComplaints,
                MedicalHistory = record.MedicalHistory,
                SurgicalHistory = record.SurgicalHistory,
                FamilyHistory = record.FamilyHistory,
                ExaminationFindings = record.ExaminationFindings,
                Diagnosis = record.Diagnosis,
                TreatmentPlan = record.TreatmentPlan
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("ClinicalRecords.Record.Edit")]
    public async Task<IActionResult> UpdateDraft(Guid id, UpdateClinicalRecordRequest updateDraft, CancellationToken cancellationToken)
    {
        var val = await _updateValidator.ValidateAsync(updateDraft, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            await _emrService.UpdateDraftClinicalRecordAsync(id, updateDraft, cancellationToken);
            TempData["Success"] = "Clinical draft updated.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("ClinicalRecords.Record.Sign")]
    public async Task<IActionResult> Sign(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _emrService.SignClinicalRecordAsync(id, cancellationToken);
            TempData["Success"] = "Clinical record signed and locked.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("ClinicalRecords.Record.Amend")]
    public async Task<IActionResult> Amend(Guid id, AmendClinicalRecordRequest amend, CancellationToken cancellationToken)
    {
        var val = await _amendValidator.ValidateAsync(amend, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            var updated = await _emrService.AmendClinicalRecordAsync(id, amend, cancellationToken);
            TempData["Success"] = $"Audited amendment v{updated.CurrentVersionNumber} recorded.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [HasPermission("ClinicalRecords.Allergy.View")]
    public async Task<IActionResult> Allergies(Guid? patientId, Guid? hospitalId, CancellationToken cancellationToken)
    {
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var selectedHospitalId = hospitalId ?? hospitals.FirstOrDefault()?.Id ?? Guid.Empty;
        var patients = (await _patientService.GetPatientsAsync(new PatientListQuery { HospitalId = selectedHospitalId == Guid.Empty ? null : selectedHospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items;
        var selectedPatient = patientId.HasValue ? patients.FirstOrDefault(p => p.Id == patientId.Value) : patients.FirstOrDefault();

        IReadOnlyList<PatientAllergyDto> allergies = selectedPatient is not null
            ? await _emrService.GetPatientAllergiesAsync(selectedPatient.Id, cancellationToken)
            : [];

        return View(new PatientAllergyIndexViewModel
        {
            PatientId = selectedPatient?.Id ?? Guid.Empty,
            PatientName = selectedPatient?.FullName ?? string.Empty,
            HospitalId = selectedPatient?.HospitalId ?? selectedHospitalId,
            Allergies = allergies,
            Hospitals = hospitals,
            Patients = patients,
            Create = new CreatePatientAllergyRequest
            {
                HospitalId = selectedPatient?.HospitalId ?? selectedHospitalId,
                PatientId = selectedPatient?.Id ?? Guid.Empty
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("ClinicalRecords.Allergy.Manage")]
    public async Task<IActionResult> AddAllergy(CreatePatientAllergyRequest create, CancellationToken cancellationToken)
    {
        var val = await _allergyValidator.ValidateAsync(create, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Allergies), new { patientId = create.PatientId, hospitalId = create.HospitalId });
        }

        try
        {
            await _emrService.AddPatientAllergyAsync(create, cancellationToken);
            TempData["Success"] = $"Allergy to '{create.Allergen}' documented.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Allergies), new { patientId = create.PatientId, hospitalId = create.HospitalId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("ClinicalRecords.Allergy.Manage")]
    public async Task<IActionResult> DeactivateAllergy(Guid id, Guid patientId, CancellationToken cancellationToken)
    {
        try
        {
            await _emrService.DeactivatePatientAllergyAsync(id, cancellationToken);
            TempData["Success"] = "Allergy marked inactive.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Allergies), new { patientId });
    }
}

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
public sealed class PrescriptionsController : Controller
{
    private readonly IPrescriptionService _prescriptionService;
    private readonly IHospitalService _hospitalService;
    private readonly IBranchService _branchService;
    private readonly IDepartmentService _departmentService;
    private readonly IDoctorService _doctorService;
    private readonly IPatientService _patientService;
    private readonly IValidator<CreatePrescriptionRequest> _createValidator;

    public PrescriptionsController(
        IPrescriptionService prescriptionService,
        IHospitalService hospitalService,
        IBranchService branchService,
        IDepartmentService departmentService,
        IDoctorService doctorService,
        IPatientService patientService,
        IValidator<CreatePrescriptionRequest> createValidator)
    {
        _prescriptionService = prescriptionService;
        _hospitalService = hospitalService;
        _branchService = branchService;
        _departmentService = departmentService;
        _doctorService = doctorService;
        _patientService = patientService;
        _createValidator = createValidator;
    }

    [HttpGet]
    [HasPermission("Prescriptions.Prescription.View")]
    public async Task<IActionResult> Index([FromQuery] PrescriptionListQuery query, CancellationToken cancellationToken)
    {
        var result = await _prescriptionService.GetPrescriptionsAsync(query, cancellationToken);
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var doctors = (await _doctorService.GetDoctorsAsync(new DoctorListQuery { HospitalId = query.HospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items;
        return View(new PrescriptionListViewModel { Query = query, Result = result, Hospitals = hospitals, Doctors = doctors });
    }

    [HttpGet]
    [HasPermission("Prescriptions.Prescription.Create")]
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

        return View(new PrescriptionCreateViewModel
        {
            Hospitals = hospitals,
            Branches = branches,
            Departments = departments,
            Doctors = doctors,
            Patients = patients,
            Input = new CreatePrescriptionRequest
            {
                HospitalId = selectedHospitalId ?? Guid.Empty,
                BranchId = branches.FirstOrDefault()?.Id ?? Guid.Empty,
                DepartmentId = departments.FirstOrDefault()?.Id ?? Guid.Empty,
                PatientId = patientId ?? patients.FirstOrDefault()?.Id ?? Guid.Empty,
                DoctorId = doctors.FirstOrDefault()?.Id ?? Guid.Empty,
                Items = [new PrescriptionItemInput()]
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Prescriptions.Prescription.Create")]
    public async Task<IActionResult> Create(CreatePrescriptionRequest input, CancellationToken cancellationToken)
    {
        var val = await _createValidator.ValidateAsync(input, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Create), new { hospitalId = input.HospitalId, patientId = input.PatientId });
        }

        try
        {
            var created = await _prescriptionService.CreatePrescriptionAsync(input, cancellationToken);
            TempData["Success"] = $"Prescription {created.PrescriptionNumber} created.";
            return RedirectToAction(nameof(Details), new { id = created.Id });
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Create), new { hospitalId = input.HospitalId, patientId = input.PatientId });
        }
    }

    [HttpGet]
    [HasPermission("Prescriptions.Prescription.View")]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        return View(await _prescriptionService.GetPrescriptionByIdAsync(id, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Prescriptions.Prescription.Approve")]
    public async Task<IActionResult> Approve(Guid id, bool acknowledgeAllergyWarnings, CancellationToken cancellationToken)
    {
        try
        {
            await _prescriptionService.ApprovePrescriptionAsync(id, new ApprovePrescriptionRequest { AcknowledgeAllergyWarnings = acknowledgeAllergyWarnings }, cancellationToken);
            TempData["Success"] = "Prescription approved.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Prescriptions.Prescription.Create")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _prescriptionService.CancelPrescriptionAsync(id, cancellationToken);
            TempData["Success"] = "Prescription cancelled.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }
}

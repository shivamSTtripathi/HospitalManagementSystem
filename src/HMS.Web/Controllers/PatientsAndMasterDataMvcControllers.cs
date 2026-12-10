using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Enums;
using HMS.Infrastructure.Security;
using HMS.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.Web.Controllers;

[Authorize]
public sealed class PatientsController : Controller
{
    private readonly IPatientService _patientService;
    private readonly IHospitalService _hospitalService;
    private readonly IBranchService _branchService;
    private readonly IMasterDataService _masterDataService;

    public PatientsController(
        IPatientService patientService,
        IHospitalService hospitalService,
        IBranchService branchService,
        IMasterDataService masterDataService)
    {
        _patientService = patientService;
        _hospitalService = hospitalService;
        _branchService = branchService;
        _masterDataService = masterDataService;
    }

    [HttpGet]
    [HasPermission("Patients.Patient.View")]
    public async Task<IActionResult> Index([FromQuery] PatientListQuery query, CancellationToken cancellationToken)
    {
        var result = await _patientService.GetPatientsAsync(query, cancellationToken);
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { PageSize = 100 }, cancellationToken)).Items;
        return View(new PatientListViewModel { Query = query, Result = result, Hospitals = hospitals });
    }

    [HttpGet]
    [HasPermission("Patients.Patient.View")]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        return View(await _patientService.GetPatientByIdAsync(id, cancellationToken));
    }

    [HttpGet]
    [HasPermission("Patients.Patient.Create")]
    public async Task<IActionResult> Register(CancellationToken cancellationToken)
    {
        var model = new PatientRegisterViewModel();
        await PopulateLookupsAsync(model, cancellationToken);
        model.HospitalId = model.Hospitals.FirstOrDefault()?.Id ?? Guid.Empty;
        return View(model);
    }

    [HttpPost]
    [HasPermission("Patients.Patient.Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(PatientRegisterViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await PopulateLookupsAsync(model, cancellationToken);
            return View(model);
        }

        try
        {
            var res = await _patientService.RegisterPatientAsync(new CreatePatientRequest(
                model.HospitalId, model.RegisteredBranchId, model.FullName, model.DateOfBirth, model.AgeYears,
                model.Gender, model.BloodGroup, model.ContactNumber, model.Email, model.PatientType,
                model.RegistrationSource, model.AdministrativeNotes, model.PrivacyConsentAccepted,
                model.AddressLine1, model.AddressLine2, model.City, model.State, model.PinCode, model.Country,
                model.EmergencyContactName, model.EmergencyContactRelationship, model.EmergencyContactNumber,
                model.ConfirmProceedIfDuplicateDetected), cancellationToken);

            TempData["Success"] = $"Patient '{res.Patient.FullName}' registered with MRN {res.Patient.RegistrationNumber}.";
            return RedirectToAction(nameof(Details), new { id = res.Patient.Id });
        }
        catch (ConflictException ex) when (ex.ErrorCode == "POTENTIAL_DUPLICATE_PATIENT")
        {
            model.DetectedDuplicates = await _patientService.CheckDuplicatesAsync(
                model.HospitalId, model.FullName, model.ContactNumber, model.DateOfBirth, model.Gender, cancellationToken);
            ModelState.AddModelError(string.Empty, ex.Message);
            await PopulateLookupsAsync(model, cancellationToken);
            return View(model);
        }
        catch (AppException ex)
        {
            foreach (var err in ex.Errors) ModelState.AddModelError(string.Empty, err);
            await PopulateLookupsAsync(model, cancellationToken);
            return View(model);
        }
    }

    [HttpGet]
    [HasPermission("Patients.Patient.Edit")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var p = await _patientService.GetPatientByIdAsync(id, cancellationToken);
        var addr = p.Addresses.FirstOrDefault(a => a.IsPrimary) ?? p.Addresses.FirstOrDefault();
        var ec = p.EmergencyContacts.FirstOrDefault(c => c.IsEmergencyContact) ?? p.EmergencyContacts.FirstOrDefault();

        var model = new PatientEditViewModel
        {
            Id = p.Id, RegistrationNumber = p.RegistrationNumber, FullName = p.FullName, DateOfBirth = p.DateOfBirth,
            AgeYears = p.AgeYears, Gender = p.Gender, BloodGroup = p.BloodGroup, ContactNumber = p.ContactNumber,
            Email = p.Email, PatientType = p.PatientType, AdministrativeNotes = p.AdministrativeNotes,
            AddressLine1 = addr?.AddressLine1 ?? string.Empty, AddressLine2 = addr?.AddressLine2,
            City = addr?.City ?? string.Empty, State = addr?.State ?? string.Empty,
            PinCode = addr?.PinCode ?? string.Empty, Country = addr?.Country ?? "India",
            EmergencyContactName = ec?.ContactPersonName ?? string.Empty,
            EmergencyContactRelationship = ec?.Relationship ?? string.Empty,
            EmergencyContactNumber = ec?.ContactNumber ?? string.Empty
        };

        model.Genders = (await _masterDataService.GetValuesAsync(new MasterDataQuery { CategoryCode = "GENDER", IsActive = true, PageSize = 50 }, cancellationToken)).Items;
        model.BloodGroups = (await _masterDataService.GetValuesAsync(new MasterDataQuery { CategoryCode = "BLOOD_GROUP", IsActive = true, PageSize = 50 }, cancellationToken)).Items;
        model.PatientTypes = (await _masterDataService.GetValuesAsync(new MasterDataQuery { CategoryCode = "PATIENT_TYPE", IsActive = true, PageSize = 50 }, cancellationToken)).Items;
        return View(model);
    }

    [HttpPost]
    [HasPermission("Patients.Patient.Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(PatientEditViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            await _patientService.UpdatePatientAsync(model.Id, new UpdatePatientRequest(
                model.FullName, model.DateOfBirth, model.AgeYears, model.Gender, model.BloodGroup,
                model.ContactNumber, model.Email, model.PatientType, model.AdministrativeNotes,
                model.AddressLine1, model.AddressLine2, model.City, model.State, model.PinCode, model.Country,
                model.EmergencyContactName, model.EmergencyContactRelationship, model.EmergencyContactNumber), cancellationToken);
            TempData["Success"] = "Patient record updated.";
            return RedirectToAction(nameof(Details), new { id = model.Id });
        }
        catch (AppException ex)
        {
            foreach (var err in ex.Errors) ModelState.AddModelError(string.Empty, err);
            return View(model);
        }
    }

    [HttpPost]
    [HasPermission("Patients.Patient.Manage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(Guid id, bool isActive, CancellationToken cancellationToken)
    {
        await _patientService.SetPatientStatusAsync(id, new EntityStatusUpdateRequest(isActive, "Web management action"), cancellationToken);
        TempData["Success"] = isActive ? "Patient record activated." : "Patient record deactivated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [HasPermission("Patients.Patient.Manage")]
    public async Task<IActionResult> DuplicateReviews([FromQuery] Guid? hospitalId, [FromQuery] PagedRequest query, CancellationToken cancellationToken)
    {
        var reviews = await _patientService.GetDuplicateReviewsAsync(hospitalId, query, cancellationToken);
        return View(reviews);
    }

    [HttpPost]
    [HasPermission("Patients.Patient.Manage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResolveDuplicate(Guid reviewId, DuplicateReviewStatus status, string reviewNotes, CancellationToken cancellationToken)
    {
        await _patientService.ResolveDuplicateReviewAsync(reviewId, new ResolveDuplicateReviewRequest(status, reviewNotes ?? "Reviewed"), cancellationToken);
        TempData["Success"] = "Duplicate review updated.";
        return RedirectToAction(nameof(DuplicateReviews));
    }

    private async Task PopulateLookupsAsync(PatientRegisterViewModel model, CancellationToken ct)
    {
        model.Hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, ct)).Items;
        model.Branches = (await _branchService.GetBranchesAsync(new BranchListQuery { IsActive = true, PageSize = 200 }, ct)).Items;
        model.Genders = (await _masterDataService.GetValuesAsync(new MasterDataQuery { CategoryCode = "GENDER", IsActive = true, PageSize = 50 }, ct)).Items;
        model.BloodGroups = (await _masterDataService.GetValuesAsync(new MasterDataQuery { CategoryCode = "BLOOD_GROUP", IsActive = true, PageSize = 50 }, ct)).Items;
        model.PatientTypes = (await _masterDataService.GetValuesAsync(new MasterDataQuery { CategoryCode = "PATIENT_TYPE", IsActive = true, PageSize = 50 }, ct)).Items;
    }
}

[Authorize]
public sealed class MasterDataController : Controller
{
    private readonly IMasterDataService _masterDataService;

    public MasterDataController(IMasterDataService masterDataService)
    {
        _masterDataService = masterDataService;
    }

    [HttpGet]
    [HasPermission("MasterData.MasterData.View")]
    public async Task<IActionResult> Index([FromQuery] MasterDataQuery query, CancellationToken cancellationToken)
    {
        var categories = await _masterDataService.GetCategoriesAsync(cancellationToken);
        var values = await _masterDataService.GetValuesAsync(query, cancellationToken);
        return View(new MasterDataPageViewModel { Query = query, Categories = categories, Values = values });
    }

    [HttpPost]
    [HasPermission("MasterData.MasterData.Manage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateValue(string categoryCode, string code, string name, string? description, int displayOrder, CancellationToken cancellationToken)
    {
        try
        {
            await _masterDataService.CreateValueAsync(new CreateMasterDataValueRequest(categoryCode, null, code, name, description, displayOrder), cancellationToken);
            TempData["Success"] = $"Added '{name}' to '{categoryCode}'.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { CategoryCode = categoryCode });
    }

    [HttpPost]
    [HasPermission("MasterData.MasterData.Manage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleValueStatus(Guid id, string name, bool isActive, string? categoryCode, CancellationToken cancellationToken)
    {
        try
        {
            await _masterDataService.UpdateValueAsync(id, new UpdateMasterDataValueRequest(name, null, 0, isActive), cancellationToken);
            TempData["Success"] = $"Updated '{name}'.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { CategoryCode = categoryCode });
    }

    [HttpPost]
    [HasPermission("MasterData.MasterData.Manage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteValue(Guid id, string? categoryCode, CancellationToken cancellationToken)
    {
        try
        {
            await _masterDataService.DeleteValueAsync(id, cancellationToken);
            TempData["Success"] = "Master data value deleted.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { CategoryCode = categoryCode });
    }
}

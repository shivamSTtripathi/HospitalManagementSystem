using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Infrastructure.Security;
using HMS.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.Web.Controllers;

[Authorize]
public sealed class DoctorsController : Controller
{
    private readonly IDoctorService _doctorService;
    private readonly IHospitalService _hospitalService;
    private readonly IBranchService _branchService;
    private readonly IDepartmentService _departmentService;
    private readonly IMasterDataService _masterDataService;

    public DoctorsController(
        IDoctorService doctorService,
        IHospitalService hospitalService,
        IBranchService branchService,
        IDepartmentService departmentService,
        IMasterDataService masterDataService)
    {
        _doctorService = doctorService;
        _hospitalService = hospitalService;
        _branchService = branchService;
        _departmentService = departmentService;
        _masterDataService = masterDataService;
    }

    [HttpGet]
    [HasPermission("Doctors.Doctor.View")]
    public async Task<IActionResult> Index([FromQuery] DoctorListQuery query, CancellationToken cancellationToken)
    {
        var result = await _doctorService.GetDoctorsAsync(query, cancellationToken);
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { PageSize = 100 }, cancellationToken)).Items;
        var depts = (await _departmentService.GetDepartmentsAsync(new DepartmentListQuery { PageSize = 200 }, cancellationToken)).Items;
        return View(new DoctorListViewModel { Query = query, Result = result, Hospitals = hospitals, Departments = depts });
    }

    [HttpGet]
    [HasPermission("Doctors.Doctor.View")]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        return View(await _doctorService.GetDoctorByIdAsync(id, cancellationToken));
    }

    [HttpGet]
    [HasPermission("Doctors.Doctor.Create")]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var model = new DoctorFormViewModel();
        await PopulateLookupsAsync(model, cancellationToken);
        model.HospitalId = model.Hospitals.FirstOrDefault()?.Id ?? Guid.Empty;
        return View(model);
    }

    [HttpPost]
    [HasPermission("Doctors.Doctor.Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DoctorFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await PopulateLookupsAsync(model, cancellationToken);
            return View(model);
        }

        try
        {
            var deptInputs = model.SelectedDepartmentIds
                .Select(did => new DoctorDepartmentAssignmentInput(did, model.PrimaryBranchId, did == model.PrimaryDepartmentId))
                .ToList();

            var created = await _doctorService.CreateDoctorAsync(new CreateDoctorRequest(
                model.HospitalId, model.PrimaryBranchId, model.UserId, model.EmployeeCode, model.FullName,
                model.Gender, model.DateOfBirth, model.ContactNumber, model.Email, model.MedicalRegistrationNumber,
                model.Qualification, model.Specialization, model.ExperienceYears, model.ConsultationFee,
                model.DefaultSlotDurationMinutes, model.Bio, deptInputs), cancellationToken);

            TempData["Success"] = $"Doctor '{created.FullName}' ({created.DoctorCode}) registered.";
            return RedirectToAction(nameof(Details), new { id = created.Id });
        }
        catch (AppException ex)
        {
            foreach (var err in ex.Errors) ModelState.AddModelError(string.Empty, err);
            await PopulateLookupsAsync(model, cancellationToken);
            return View(model);
        }
    }

    [HttpGet]
    [HasPermission("Doctors.Doctor.Edit")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var d = await _doctorService.GetDoctorByIdAsync(id, cancellationToken);
        var model = new DoctorFormViewModel
        {
            Id = d.Id, HospitalId = d.HospitalId, PrimaryBranchId = d.PrimaryBranchId, UserId = d.UserId,
            EmployeeCode = d.EmployeeCode, FullName = d.FullName, Gender = d.Gender, DateOfBirth = d.DateOfBirth,
            ContactNumber = d.ContactNumber, Email = d.Email, MedicalRegistrationNumber = d.MedicalRegistrationNumber,
            Qualification = d.Qualification, Specialization = d.Specialization, ExperienceYears = d.ExperienceYears,
            ConsultationFee = d.ConsultationFee, DefaultSlotDurationMinutes = d.DefaultSlotDurationMinutes,
            Bio = d.Bio, EmploymentStatus = d.EmploymentStatus,
            SelectedDepartmentIds = d.Departments.Select(x => x.DepartmentId).ToList(),
            PrimaryDepartmentId = d.Departments.FirstOrDefault(x => x.IsPrimary)?.DepartmentId
        };
        await PopulateLookupsAsync(model, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [HasPermission("Doctors.Doctor.Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(DoctorFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || !model.Id.HasValue)
        {
            await PopulateLookupsAsync(model, cancellationToken);
            return View(model);
        }

        try
        {
            var deptInputs = model.SelectedDepartmentIds
                .Select(did => new DoctorDepartmentAssignmentInput(did, model.PrimaryBranchId, did == model.PrimaryDepartmentId))
                .ToList();

            await _doctorService.UpdateDoctorAsync(model.Id.Value, new UpdateDoctorRequest(
                model.PrimaryBranchId, model.UserId, model.EmployeeCode, model.FullName, model.Gender,
                model.DateOfBirth, model.ContactNumber, model.Email, model.MedicalRegistrationNumber,
                model.Qualification, model.Specialization, model.ExperienceYears, model.ConsultationFee,
                model.DefaultSlotDurationMinutes, model.Bio, model.EmploymentStatus, deptInputs), cancellationToken);

            TempData["Success"] = "Doctor profile updated.";
            return RedirectToAction(nameof(Details), new { id = model.Id.Value });
        }
        catch (AppException ex)
        {
            foreach (var err in ex.Errors) ModelState.AddModelError(string.Empty, err);
            await PopulateLookupsAsync(model, cancellationToken);
            return View(model);
        }
    }

    [HttpPost]
    [HasPermission("Doctors.Doctor.Manage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(Guid id, bool isActive, CancellationToken cancellationToken)
    {
        await _doctorService.SetDoctorStatusAsync(id, new EntityStatusUpdateRequest(isActive), cancellationToken);
        TempData["Success"] = isActive ? "Doctor activated." : "Doctor deactivated.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateLookupsAsync(DoctorFormViewModel model, CancellationToken ct)
    {
        model.Hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, ct)).Items;
        model.Branches = (await _branchService.GetBranchesAsync(new BranchListQuery { IsActive = true, PageSize = 200 }, ct)).Items;
        model.Departments = (await _departmentService.GetDepartmentsAsync(new DepartmentListQuery { IsActive = true, PageSize = 200 }, ct)).Items;
        model.Specializations = (await _masterDataService.GetValuesAsync(new MasterDataQuery { CategoryCode = "DOCTOR_SPECIALIZATION", IsActive = true, PageSize = 100 }, ct)).Items;
    }
}

[Authorize]
public sealed class StaffController : Controller
{
    private readonly IStaffService _staffService;
    private readonly IHospitalService _hospitalService;
    private readonly IBranchService _branchService;
    private readonly IDepartmentService _departmentService;
    private readonly IMasterDataService _masterDataService;

    public StaffController(
        IStaffService staffService,
        IHospitalService hospitalService,
        IBranchService branchService,
        IDepartmentService departmentService,
        IMasterDataService masterDataService)
    {
        _staffService = staffService;
        _hospitalService = hospitalService;
        _branchService = branchService;
        _departmentService = departmentService;
        _masterDataService = masterDataService;
    }

    [HttpGet]
    [HasPermission("Staff.Staff.View")]
    public async Task<IActionResult> Index([FromQuery] StaffListQuery query, CancellationToken cancellationToken)
    {
        var result = await _staffService.GetStaffAsync(query, cancellationToken);
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { PageSize = 100 }, cancellationToken)).Items;
        return View(new StaffListViewModel { Query = query, Result = result, Hospitals = hospitals });
    }

    [HttpGet]
    [HasPermission("Staff.Staff.Create")]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var model = new StaffFormViewModel();
        await PopulateLookupsAsync(model, cancellationToken);
        model.HospitalId = model.Hospitals.FirstOrDefault()?.Id ?? Guid.Empty;
        return View(model);
    }

    [HttpPost]
    [HasPermission("Staff.Staff.Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StaffFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await PopulateLookupsAsync(model, cancellationToken);
            return View(model);
        }

        try
        {
            var created = await _staffService.CreateStaffAsync(new CreateStaffMemberRequest(
                model.HospitalId, model.BranchId, model.DepartmentId, model.UserId, model.EmployeeCode,
                model.FullName, model.ContactNumber, model.Email, model.Designation, model.StaffCategory, model.JoiningDate), cancellationToken);
            TempData["Success"] = $"Staff member '{created.FullName}' ({created.StaffCode}) registered.";
            return RedirectToAction(nameof(Index));
        }
        catch (AppException ex)
        {
            foreach (var err in ex.Errors) ModelState.AddModelError(string.Empty, err);
            await PopulateLookupsAsync(model, cancellationToken);
            return View(model);
        }
    }

    [HttpGet]
    [HasPermission("Staff.Staff.Edit")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var s = await _staffService.GetStaffByIdAsync(id, cancellationToken);
        var model = new StaffFormViewModel
        {
            Id = s.Id, HospitalId = s.HospitalId, BranchId = s.BranchId, DepartmentId = s.DepartmentId,
            UserId = s.UserId, EmployeeCode = s.EmployeeCode, FullName = s.FullName, ContactNumber = s.ContactNumber,
            Email = s.Email, Designation = s.Designation, StaffCategory = s.StaffCategory,
            JoiningDate = s.JoiningDate, EmploymentStatus = s.EmploymentStatus
        };
        await PopulateLookupsAsync(model, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [HasPermission("Staff.Staff.Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(StaffFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || !model.Id.HasValue)
        {
            await PopulateLookupsAsync(model, cancellationToken);
            return View(model);
        }

        try
        {
            await _staffService.UpdateStaffAsync(model.Id.Value, new UpdateStaffMemberRequest(
                model.BranchId, model.DepartmentId, model.UserId, model.EmployeeCode, model.FullName,
                model.ContactNumber, model.Email, model.Designation, model.StaffCategory, model.JoiningDate, model.EmploymentStatus), cancellationToken);
            TempData["Success"] = "Staff profile updated.";
            return RedirectToAction(nameof(Index));
        }
        catch (AppException ex)
        {
            foreach (var err in ex.Errors) ModelState.AddModelError(string.Empty, err);
            await PopulateLookupsAsync(model, cancellationToken);
            return View(model);
        }
    }

    [HttpPost]
    [HasPermission("Staff.Staff.Manage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(Guid id, bool isActive, CancellationToken cancellationToken)
    {
        await _staffService.SetStaffStatusAsync(id, new EntityStatusUpdateRequest(isActive), cancellationToken);
        TempData["Success"] = isActive ? "Staff member activated." : "Staff member deactivated.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateLookupsAsync(StaffFormViewModel model, CancellationToken ct)
    {
        model.Hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, ct)).Items;
        model.Branches = (await _branchService.GetBranchesAsync(new BranchListQuery { IsActive = true, PageSize = 200 }, ct)).Items;
        model.Departments = (await _departmentService.GetDepartmentsAsync(new DepartmentListQuery { IsActive = true, PageSize = 200 }, ct)).Items;
        model.Categories = (await _masterDataService.GetValuesAsync(new MasterDataQuery { CategoryCode = "STAFF_CATEGORY", IsActive = true, PageSize = 100 }, ct)).Items;
        model.Designations = (await _masterDataService.GetValuesAsync(new MasterDataQuery { CategoryCode = "DESIGNATION", IsActive = true, PageSize = 100 }, ct)).Items;
    }
}

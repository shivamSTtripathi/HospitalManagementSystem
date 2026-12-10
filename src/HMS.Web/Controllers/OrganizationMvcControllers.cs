using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Infrastructure.Security;
using HMS.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.Web.Controllers;

[Authorize]
public sealed class HospitalsController : Controller
{
    private readonly IHospitalService _hospitalService;
    private readonly IMasterDataService _masterDataService;

    public HospitalsController(IHospitalService hospitalService, IMasterDataService masterDataService)
    {
        _hospitalService = hospitalService;
        _masterDataService = masterDataService;
    }

    [HttpGet]
    [HasPermission("Hospitals.Hospital.View")]
    public async Task<IActionResult> Index([FromQuery] HospitalListQuery query, CancellationToken cancellationToken)
    {
        var result = await _hospitalService.GetHospitalsAsync(query, cancellationToken);
        return View(new HospitalListViewModel { Query = query, Result = result });
    }

    [HttpGet]
    [HasPermission("Hospitals.Hospital.View")]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        return View(await _hospitalService.GetHospitalByIdAsync(id, cancellationToken));
    }

    [HttpGet]
    [HasPermission("Hospitals.Hospital.Create")]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var types = (await _masterDataService.GetValuesAsync(new MasterDataQuery { CategoryCode = "HOSPITAL_TYPE", IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        return View(new HospitalFormViewModel { HospitalTypes = types });
    }

    [HttpPost]
    [HasPermission("Hospitals.Hospital.Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(HospitalFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            model.HospitalTypes = (await _masterDataService.GetValuesAsync(new MasterDataQuery { CategoryCode = "HOSPITAL_TYPE", IsActive = true, PageSize = 100 }, cancellationToken)).Items;
            return View(model);
        }

        try
        {
            var created = await _hospitalService.CreateHospitalAsync(new CreateHospitalRequest(
                model.Name, model.Code, model.RegistrationNumber, model.LicenseNumber, model.HospitalType,
                model.AddressLine1, model.AddressLine2, model.City, model.State, model.PinCode, model.Country,
                model.ContactNumber, model.Email, model.Website, model.TimeZoneId, model.CurrencyCode), cancellationToken);
            TempData["Success"] = $"Hospital '{created.Name}' registered.";
            return RedirectToAction(nameof(Details), new { id = created.Id });
        }
        catch (AppException ex)
        {
            foreach (var err in ex.Errors) ModelState.AddModelError(string.Empty, err);
            model.HospitalTypes = (await _masterDataService.GetValuesAsync(new MasterDataQuery { CategoryCode = "HOSPITAL_TYPE", IsActive = true, PageSize = 100 }, cancellationToken)).Items;
            return View(model);
        }
    }

    [HttpGet]
    [HasPermission("Hospitals.Hospital.Edit")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var h = await _hospitalService.GetHospitalByIdAsync(id, cancellationToken);
        var types = (await _masterDataService.GetValuesAsync(new MasterDataQuery { CategoryCode = "HOSPITAL_TYPE", IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        return View(new HospitalFormViewModel
        {
            Id = h.Id, Name = h.Name, Code = h.Code, RegistrationNumber = h.RegistrationNumber, LicenseNumber = h.LicenseNumber,
            HospitalType = h.HospitalType, AddressLine1 = h.AddressLine1, AddressLine2 = h.AddressLine2, City = h.City,
            State = h.State, PinCode = h.PinCode, Country = h.Country, ContactNumber = h.ContactNumber, Email = h.Email,
            Website = h.Website, TimeZoneId = h.TimeZoneId, CurrencyCode = h.CurrencyCode, HospitalTypes = types
        });
    }

    [HttpPost]
    [HasPermission("Hospitals.Hospital.Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(HospitalFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || !model.Id.HasValue)
        {
            model.HospitalTypes = (await _masterDataService.GetValuesAsync(new MasterDataQuery { CategoryCode = "HOSPITAL_TYPE", IsActive = true, PageSize = 100 }, cancellationToken)).Items;
            return View(model);
        }

        try
        {
            await _hospitalService.UpdateHospitalAsync(model.Id.Value, new UpdateHospitalRequest(
                model.Name, model.RegistrationNumber, model.LicenseNumber, model.HospitalType,
                model.AddressLine1, model.AddressLine2, model.City, model.State, model.PinCode, model.Country,
                model.ContactNumber, model.Email, model.Website, model.TimeZoneId, model.CurrencyCode), cancellationToken);
            TempData["Success"] = "Hospital updated successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (AppException ex)
        {
            foreach (var err in ex.Errors) ModelState.AddModelError(string.Empty, err);
            model.HospitalTypes = (await _masterDataService.GetValuesAsync(new MasterDataQuery { CategoryCode = "HOSPITAL_TYPE", IsActive = true, PageSize = 100 }, cancellationToken)).Items;
            return View(model);
        }
    }

    [HttpPost]
    [HasPermission("Hospitals.Hospital.Manage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(Guid id, bool isActive, CancellationToken cancellationToken)
    {
        await _hospitalService.SetHospitalStatusAsync(id, new EntityStatusUpdateRequest(isActive, "Web management action"), cancellationToken);
        TempData["Success"] = isActive ? "Hospital activated." : "Hospital deactivated.";
        return RedirectToAction(nameof(Index));
    }
}

[Authorize]
public sealed class BranchesController : Controller
{
    private readonly IBranchService _branchService;
    private readonly IHospitalService _hospitalService;

    public BranchesController(IBranchService branchService, IHospitalService hospitalService)
    {
        _branchService = branchService;
        _hospitalService = hospitalService;
    }

    [HttpGet]
    [HasPermission("Branches.Branch.View")]
    public async Task<IActionResult> Index([FromQuery] BranchListQuery query, CancellationToken cancellationToken)
    {
        var result = await _branchService.GetBranchesAsync(query, cancellationToken);
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { PageSize = 100 }, cancellationToken)).Items;
        return View(new BranchListViewModel { Query = query, Result = result, Hospitals = hospitals });
    }

    [HttpGet]
    [HasPermission("Branches.Branch.Create")]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        return View(new BranchFormViewModel { Hospitals = hospitals, HospitalId = hospitals.FirstOrDefault()?.Id ?? Guid.Empty });
    }

    [HttpPost]
    [HasPermission("Branches.Branch.Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BranchFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            model.Hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
            return View(model);
        }

        try
        {
            await _branchService.CreateBranchAsync(new CreateBranchRequest(
                model.HospitalId, model.Name, model.Code, model.AddressLine1, model.AddressLine2,
                model.City, model.State, model.PinCode, model.Country, model.ContactNumber, model.Email, model.IsMainBranch), cancellationToken);
            TempData["Success"] = $"Branch '{model.Name}' created.";
            return RedirectToAction(nameof(Index));
        }
        catch (AppException ex)
        {
            foreach (var err in ex.Errors) ModelState.AddModelError(string.Empty, err);
            model.Hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
            return View(model);
        }
    }

    [HttpGet]
    [HasPermission("Branches.Branch.Edit")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var b = await _branchService.GetBranchByIdAsync(id, cancellationToken);
        return View(new BranchFormViewModel
        {
            Id = b.Id, HospitalId = b.HospitalId, Name = b.Name, Code = b.Code,
            AddressLine1 = b.AddressLine1, AddressLine2 = b.AddressLine2, City = b.City, State = b.State,
            PinCode = b.PinCode, Country = b.Country, ContactNumber = b.ContactNumber, Email = b.Email, IsMainBranch = b.IsMainBranch
        });
    }

    [HttpPost]
    [HasPermission("Branches.Branch.Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(BranchFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || !model.Id.HasValue) return View(model);
        try
        {
            await _branchService.UpdateBranchAsync(model.Id.Value, new UpdateBranchRequest(
                model.Name, model.AddressLine1, model.AddressLine2, model.City, model.State,
                model.PinCode, model.Country, model.ContactNumber, model.Email, model.IsMainBranch), cancellationToken);
            TempData["Success"] = "Branch updated.";
            return RedirectToAction(nameof(Index));
        }
        catch (AppException ex)
        {
            foreach (var err in ex.Errors) ModelState.AddModelError(string.Empty, err);
            return View(model);
        }
    }

    [HttpPost]
    [HasPermission("Branches.Branch.Manage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(Guid id, bool isActive, CancellationToken cancellationToken)
    {
        await _branchService.SetBranchStatusAsync(id, new EntityStatusUpdateRequest(isActive), cancellationToken);
        TempData["Success"] = isActive ? "Branch activated." : "Branch deactivated.";
        return RedirectToAction(nameof(Index));
    }
}

[Authorize]
public sealed class DepartmentsController : Controller
{
    private readonly IDepartmentService _departmentService;
    private readonly IHospitalService _hospitalService;
    private readonly IBranchService _branchService;
    private readonly IMasterDataService _masterDataService;

    public DepartmentsController(
        IDepartmentService departmentService,
        IHospitalService hospitalService,
        IBranchService branchService,
        IMasterDataService masterDataService)
    {
        _departmentService = departmentService;
        _hospitalService = hospitalService;
        _branchService = branchService;
        _masterDataService = masterDataService;
    }

    [HttpGet]
    [HasPermission("Departments.Department.View")]
    public async Task<IActionResult> Index([FromQuery] DepartmentListQuery query, CancellationToken cancellationToken)
    {
        var result = await _departmentService.GetDepartmentsAsync(query, cancellationToken);
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { PageSize = 100 }, cancellationToken)).Items;
        return View(new DepartmentListViewModel { Query = query, Result = result, Hospitals = hospitals });
    }

    [HttpGet]
    [HasPermission("Departments.Department.Create")]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var model = new DepartmentFormViewModel();
        await PopulateAsync(model, cancellationToken);
        model.HospitalId = model.Hospitals.FirstOrDefault()?.Id ?? Guid.Empty;
        return View(model);
    }

    [HttpPost]
    [HasPermission("Departments.Department.Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DepartmentFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await PopulateAsync(model, cancellationToken);
            return View(model);
        }
        try
        {
            await _departmentService.CreateDepartmentAsync(new CreateDepartmentRequest(
                model.HospitalId, model.BranchId, model.Name, model.Code, model.Category,
                model.Description, model.DepartmentHeadName, model.ContactNumber, model.Email), cancellationToken);
            TempData["Success"] = $"Department '{model.Name}' created.";
            return RedirectToAction(nameof(Index));
        }
        catch (AppException ex)
        {
            foreach (var err in ex.Errors) ModelState.AddModelError(string.Empty, err);
            await PopulateAsync(model, cancellationToken);
            return View(model);
        }
    }

    [HttpGet]
    [HasPermission("Departments.Department.Edit")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var d = await _departmentService.GetDepartmentByIdAsync(id, cancellationToken);
        var model = new DepartmentFormViewModel
        {
            Id = d.Id, HospitalId = d.HospitalId, BranchId = d.BranchId, Name = d.Name, Code = d.Code,
            Category = d.Category, Description = d.Description, DepartmentHeadName = d.DepartmentHeadName,
            ContactNumber = d.ContactNumber, Email = d.Email
        };
        await PopulateAsync(model, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [HasPermission("Departments.Department.Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(DepartmentFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || !model.Id.HasValue)
        {
            await PopulateAsync(model, cancellationToken);
            return View(model);
        }
        try
        {
            await _departmentService.UpdateDepartmentAsync(model.Id.Value, new UpdateDepartmentRequest(
                model.BranchId, model.Name, model.Category, model.Description,
                model.DepartmentHeadName, model.ContactNumber, model.Email), cancellationToken);
            TempData["Success"] = "Department updated.";
            return RedirectToAction(nameof(Index));
        }
        catch (AppException ex)
        {
            foreach (var err in ex.Errors) ModelState.AddModelError(string.Empty, err);
            await PopulateAsync(model, cancellationToken);
            return View(model);
        }
    }

    [HttpPost]
    [HasPermission("Departments.Department.Manage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(Guid id, bool isActive, CancellationToken cancellationToken)
    {
        await _departmentService.SetDepartmentStatusAsync(id, new EntityStatusUpdateRequest(isActive), cancellationToken);
        TempData["Success"] = isActive ? "Department activated." : "Department deactivated.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateAsync(DepartmentFormViewModel model, CancellationToken ct)
    {
        model.Hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, ct)).Items;
        model.Branches = (await _branchService.GetBranchesAsync(new BranchListQuery { IsActive = true, PageSize = 200 }, ct)).Items;
        model.Categories = (await _masterDataService.GetValuesAsync(new MasterDataQuery { CategoryCode = "DEPARTMENT_CATEGORY", IsActive = true, PageSize = 100 }, ct)).Items;
    }
}

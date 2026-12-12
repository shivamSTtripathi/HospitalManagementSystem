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
public sealed class LabController : Controller
{
    private readonly ILabService _labService;
    private readonly IHospitalService _hospitalService;
    private readonly IBranchService _branchService;
    private readonly IDepartmentService _departmentService;
    private readonly IDoctorService _doctorService;
    private readonly IPatientService _patientService;
    private readonly IValidator<CreateLabTestMasterRequest> _testValidator;
    private readonly IValidator<CreateLabTestProfileRequest> _profileValidator;
    private readonly IValidator<CreateLabOrderRequest> _orderValidator;
    private readonly IValidator<RejectLabSampleRequest> _rejectValidator;
    private readonly IValidator<EnterLabResultRequest> _resultValidator;

    public LabController(
        ILabService labService,
        IHospitalService hospitalService,
        IBranchService branchService,
        IDepartmentService departmentService,
        IDoctorService doctorService,
        IPatientService patientService,
        IValidator<CreateLabTestMasterRequest> testValidator,
        IValidator<CreateLabTestProfileRequest> profileValidator,
        IValidator<CreateLabOrderRequest> orderValidator,
        IValidator<RejectLabSampleRequest> rejectValidator,
        IValidator<EnterLabResultRequest> resultValidator)
    {
        _labService = labService;
        _hospitalService = hospitalService;
        _branchService = branchService;
        _departmentService = departmentService;
        _doctorService = doctorService;
        _patientService = patientService;
        _testValidator = testValidator;
        _profileValidator = profileValidator;
        _orderValidator = orderValidator;
        _rejectValidator = rejectValidator;
        _resultValidator = resultValidator;
    }

    [HttpGet]
    [HasPermission("Laboratory.Order.View")]
    public async Task<IActionResult> Index([FromQuery] LabOrderListQuery query, CancellationToken cancellationToken)
    {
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

        var orders = await _labService.GetOrdersAsync(query, cancellationToken);
        var dashboard = await _labService.GetDashboardAsync(query.HospitalId, cancellationToken);
        var alerts = await _labService.GetCriticalAlertsAsync(query.HospitalId, isAcknowledged: false, cancellationToken);
        var tests = await _labService.GetTestsAsync(selectedHospitalId, null, true, cancellationToken);
        var profiles = await _labService.GetProfilesAsync(selectedHospitalId, cancellationToken);

        return View(new LabIndexViewModel
        {
            Query = query,
            Orders = orders,
            Dashboard = dashboard,
            OpenAlerts = alerts,
            Hospitals = hospitals,
            Branches = branches,
            Departments = departments,
            Doctors = doctors,
            Patients = patients,
            Tests = tests,
            Profiles = profiles,
            CreateOrder = new CreateLabOrderRequest
            {
                HospitalId = selectedHospitalId ?? Guid.Empty,
                BranchId = branches.FirstOrDefault()?.Id ?? Guid.Empty,
                DepartmentId = departments.FirstOrDefault()?.Id ?? Guid.Empty
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Laboratory.Order.Create")]
    public async Task<IActionResult> CreateOrder(CreateLabOrderRequest createOrder, CancellationToken cancellationToken)
    {
        var val = await _orderValidator.ValidateAsync(createOrder, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = createOrder.HospitalId });
        }

        try
        {
            var created = await _labService.CreateOrderAsync(createOrder, cancellationToken);
            TempData["Success"] = $"Lab Order {created.OrderNumber} created.";
            return RedirectToAction(nameof(Details), new { id = created.Id });
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index), new { hospitalId = createOrder.HospitalId });
        }
    }

    [HttpGet]
    [HasPermission("Laboratory.Order.View")]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        return View(await _labService.GetOrderByIdAsync(id, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Laboratory.Sample.Collect")]
    public async Task<IActionResult> CollectSamples(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _labService.CollectSamplesAsync(id, null, cancellationToken);
            TempData["Success"] = "Lab samples collected and barcoded.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Laboratory.Sample.Collect")]
    public async Task<IActionResult> RejectSample(Guid orderId, Guid itemId, RejectLabSampleRequest request, CancellationToken cancellationToken)
    {
        var val = await _rejectValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Details), new { id = orderId });
        }

        try
        {
            await _labService.RejectSampleAsync(itemId, request, cancellationToken);
            TempData["Success"] = "Specimen rejected.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id = orderId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Laboratory.Result.Process")]
    public async Task<IActionResult> EnterResult(Guid orderId, Guid itemId, EnterLabResultRequest request, CancellationToken cancellationToken)
    {
        var val = await _resultValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Details), new { id = orderId });
        }

        try
        {
            await _labService.EnterResultAsync(itemId, request, cancellationToken);
            TempData["Success"] = "Lab result saved.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id = orderId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Laboratory.Result.Verify")]
    public async Task<IActionResult> VerifyResult(Guid orderId, Guid itemId, CancellationToken cancellationToken)
    {
        try
        {
            await _labService.VerifyResultAsync(itemId, cancellationToken);
            TempData["Success"] = "Lab result verified.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id = orderId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Laboratory.Result.Approve")]
    public async Task<IActionResult> ApproveResult(Guid orderId, Guid itemId, CancellationToken cancellationToken)
    {
        try
        {
            await _labService.ApproveResultAsync(itemId, cancellationToken);
            TempData["Success"] = "Lab result approved and published.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id = orderId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Laboratory.CriticalAlert.Acknowledge")]
    public async Task<IActionResult> AcknowledgeAlert(Guid alertId, Guid? orderId, string? notes, CancellationToken cancellationToken)
    {
        try
        {
            await _labService.AcknowledgeCriticalAlertAsync(alertId, new AcknowledgeCriticalAlertRequest { Notes = notes }, cancellationToken);
            TempData["Success"] = "Critical lab alert acknowledged.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return orderId.HasValue ? RedirectToAction(nameof(Details), new { id = orderId.Value }) : RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [HasPermission("Laboratory.TestMaster.View")]
    public async Task<IActionResult> Catalog([FromQuery] Guid? hospitalId, CancellationToken cancellationToken)
    {
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var selectedHospitalId = hospitalId ?? hospitals.FirstOrDefault()?.Id;
        var tests = await _labService.GetTestsAsync(selectedHospitalId, null, null, cancellationToken);
        var profiles = await _labService.GetProfilesAsync(selectedHospitalId, cancellationToken);

        return View(new LabCatalogViewModel
        {
            HospitalId = selectedHospitalId,
            Hospitals = hospitals,
            Tests = tests,
            Profiles = profiles,
            CreateTest = new CreateLabTestMasterRequest { HospitalId = selectedHospitalId ?? Guid.Empty },
            CreateProfile = new CreateLabTestProfileRequest { HospitalId = selectedHospitalId ?? Guid.Empty }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Laboratory.TestMaster.Manage")]
    public async Task<IActionResult> CreateTest(CreateLabTestMasterRequest createTest, CancellationToken cancellationToken)
    {
        var val = await _testValidator.ValidateAsync(createTest, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Catalog), new { hospitalId = createTest.HospitalId });
        }

        try
        {
            await _labService.CreateTestAsync(createTest, cancellationToken);
            TempData["Success"] = $"Lab test '{createTest.Name}' added.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Catalog), new { hospitalId = createTest.HospitalId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Laboratory.TestMaster.Manage")]
    public async Task<IActionResult> CreateProfile(CreateLabTestProfileRequest createProfile, CancellationToken cancellationToken)
    {
        var val = await _profileValidator.ValidateAsync(createProfile, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Catalog), new { hospitalId = createProfile.HospitalId });
        }

        try
        {
            await _labService.CreateProfileAsync(createProfile, cancellationToken);
            TempData["Success"] = $"Lab panel '{createProfile.Name}' created.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Catalog), new { hospitalId = createProfile.HospitalId });
    }
}

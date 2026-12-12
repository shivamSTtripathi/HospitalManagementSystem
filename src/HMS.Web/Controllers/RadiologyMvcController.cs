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
public sealed class RadiologyController : Controller
{
    private readonly IRadiologyService _radiologyService;
    private readonly IHospitalService _hospitalService;
    private readonly IBranchService _branchService;
    private readonly IDepartmentService _departmentService;
    private readonly IDoctorService _doctorService;
    private readonly IPatientService _patientService;
    private readonly IValidator<CreateRadiologyServiceRequest> _serviceValidator;
    private readonly IValidator<CreateRadiologyOrderRequest> _orderValidator;
    private readonly IValidator<ScheduleRadiologyOrderRequest> _scheduleValidator;
    private readonly IValidator<UpsertRadiologyReportRequest> _reportValidator;

    public RadiologyController(
        IRadiologyService radiologyService,
        IHospitalService hospitalService,
        IBranchService branchService,
        IDepartmentService departmentService,
        IDoctorService doctorService,
        IPatientService patientService,
        IValidator<CreateRadiologyServiceRequest> serviceValidator,
        IValidator<CreateRadiologyOrderRequest> orderValidator,
        IValidator<ScheduleRadiologyOrderRequest> scheduleValidator,
        IValidator<UpsertRadiologyReportRequest> reportValidator)
    {
        _radiologyService = radiologyService;
        _hospitalService = hospitalService;
        _branchService = branchService;
        _departmentService = departmentService;
        _doctorService = doctorService;
        _patientService = patientService;
        _serviceValidator = serviceValidator;
        _orderValidator = orderValidator;
        _scheduleValidator = scheduleValidator;
        _reportValidator = reportValidator;
    }

    [HttpGet]
    [HasPermission("Radiology.Order.View")]
    public async Task<IActionResult> Index([FromQuery] RadiologyOrderListQuery query, CancellationToken cancellationToken)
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

        var orders = await _radiologyService.GetOrdersAsync(query, cancellationToken);
        var services = await _radiologyService.GetServicesAsync(selectedHospitalId, null, true, cancellationToken);

        return View(new RadiologyIndexViewModel
        {
            Query = query,
            Orders = orders,
            Hospitals = hospitals,
            Branches = branches,
            Departments = departments,
            Doctors = doctors,
            Patients = patients,
            Services = services,
            CreateOrder = new CreateRadiologyOrderRequest
            {
                HospitalId = selectedHospitalId ?? Guid.Empty,
                BranchId = branches.FirstOrDefault()?.Id ?? Guid.Empty,
                DepartmentId = departments.FirstOrDefault()?.Id ?? Guid.Empty
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Radiology.Order.Create")]
    public async Task<IActionResult> CreateOrder(CreateRadiologyOrderRequest createOrder, CancellationToken cancellationToken)
    {
        var val = await _orderValidator.ValidateAsync(createOrder, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = createOrder.HospitalId });
        }

        try
        {
            var created = await _radiologyService.CreateOrderAsync(createOrder, cancellationToken);
            TempData["Success"] = $"Radiology Order {created.OrderNumber} (Accession: {created.AccessionNumber}) created.";
            return RedirectToAction(nameof(Details), new { id = created.Id });
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index), new { hospitalId = createOrder.HospitalId });
        }
    }

    [HttpGet]
    [HasPermission("Radiology.Order.View")]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        return View(await _radiologyService.GetOrderByIdAsync(id, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Radiology.Order.Schedule")]
    public async Task<IActionResult> Schedule(Guid id, ScheduleRadiologyOrderRequest request, CancellationToken cancellationToken)
    {
        var val = await _scheduleValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            await _radiologyService.ScheduleOrderAsync(id, request, cancellationToken);
            TempData["Success"] = "Radiology study scheduled.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Radiology.Order.Schedule")]
    public async Task<IActionResult> AcquireImage(Guid id, AcquireRadiologyStudyRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await _radiologyService.MarkImageAcquiredAsync(id, request, cancellationToken);
            TempData["Success"] = "DICOM study acquisition logged.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Radiology.Report.Create")]
    public async Task<IActionResult> SaveReportDraft(Guid id, UpsertRadiologyReportRequest request, CancellationToken cancellationToken)
    {
        var val = await _reportValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            await _radiologyService.UpsertReportDraftAsync(id, request, cancellationToken);
            TempData["Success"] = "Radiology report draft saved.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Radiology.Report.Verify")]
    public async Task<IActionResult> VerifyReport(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _radiologyService.VerifyReportAsync(id, cancellationToken);
            TempData["Success"] = "Radiology report verified.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Radiology.Report.Approve")]
    public async Task<IActionResult> ApproveReport(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _radiologyService.ApproveReportAsync(id, cancellationToken);
            TempData["Success"] = "Radiology report approved.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [HasPermission("Radiology.Service.View")]
    public async Task<IActionResult> Services([FromQuery] Guid? hospitalId, CancellationToken cancellationToken)
    {
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var selectedHospitalId = hospitalId ?? hospitals.FirstOrDefault()?.Id;
        var services = await _radiologyService.GetServicesAsync(selectedHospitalId, null, null, cancellationToken);

        return View(new RadiologyServicesViewModel
        {
            HospitalId = selectedHospitalId,
            Hospitals = hospitals,
            Services = services,
            CreateService = new CreateRadiologyServiceRequest { HospitalId = selectedHospitalId ?? Guid.Empty }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Radiology.Service.Manage")]
    public async Task<IActionResult> CreateService(CreateRadiologyServiceRequest createService, CancellationToken cancellationToken)
    {
        var val = await _serviceValidator.ValidateAsync(createService, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Services), new { hospitalId = createService.HospitalId });
        }

        try
        {
            await _radiologyService.CreateServiceAsync(createService, cancellationToken);
            TempData["Success"] = $"Radiology service '{createService.Name}' configured.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Services), new { hospitalId = createService.HospitalId });
    }
}

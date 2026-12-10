using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Infrastructure.Security;
using HMS.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.Web.Controllers;

[Authorize]
public sealed class OpdController : Controller
{
    private readonly IOpdService _opdService;
    private readonly IAppointmentService _appointmentService;
    private readonly IHospitalService _hospitalService;
    private readonly IBranchService _branchService;
    private readonly IDepartmentService _departmentService;
    private readonly IDoctorService _doctorService;
    private readonly IPatientService _patientService;

    public OpdController(
        IOpdService opdService,
        IAppointmentService appointmentService,
        IHospitalService hospitalService,
        IBranchService branchService,
        IDepartmentService departmentService,
        IDoctorService doctorService,
        IPatientService patientService)
    {
        _opdService = opdService;
        _appointmentService = appointmentService;
        _hospitalService = hospitalService;
        _branchService = branchService;
        _departmentService = departmentService;
        _doctorService = doctorService;
        _patientService = patientService;
    }

    [HttpGet]
    [HasPermission("OPD.OPDRegistration.View")]
    public async Task<IActionResult> Registrations([FromQuery] OpdRegistrationListQuery query, CancellationToken cancellationToken)
    {
        var result = await _opdService.GetRegistrationsAsync(query, cancellationToken);
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var doctors = (await _doctorService.GetDoctorsAsync(new DoctorListQuery { HospitalId = query.HospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items;
        return View(new OpdRegistrationListViewModel { Query = query, Result = result, Hospitals = hospitals, Doctors = doctors });
    }

    [HttpGet]
    [HasPermission("OPD.OPDRegistration.Create")]
    public async Task<IActionResult> Register(Guid? appointmentId, Guid? hospitalId, CancellationToken cancellationToken)
    {
        var vm = new OpdRegisterFormViewModel();
        if (appointmentId.HasValue)
        {
            var detail = await _appointmentService.GetAppointmentByIdAsync(appointmentId.Value, cancellationToken);
            var a = detail.Appointment;
            vm.HospitalId = a.HospitalId;
            vm.BranchId = a.BranchId;
            vm.DepartmentId = a.DepartmentId;
            vm.DoctorId = a.DoctorId;
            vm.PatientId = a.PatientId;
            vm.AppointmentId = a.Id;
            vm.AppointmentNumber = a.AppointmentNumber;
            vm.IsWalkIn = false;
            vm.ChiefComplaint = a.ReasonForVisit;
        }

        await PopulateRegisterLookupsAsync(vm, hospitalId ?? (vm.HospitalId != Guid.Empty ? vm.HospitalId : null), cancellationToken);
        return View(vm);
    }

    [HttpPost]
    [HasPermission("OPD.OPDRegistration.Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(OpdRegisterFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await PopulateRegisterLookupsAsync(model, model.HospitalId, cancellationToken);
            return View(model);
        }

        try
        {
            var created = await _opdService.CreateRegistrationAsync(new CreateOpdRegistrationRequest
            {
                HospitalId = model.HospitalId,
                BranchId = model.BranchId,
                DepartmentId = model.DepartmentId,
                DoctorId = model.DoctorId,
                PatientId = model.PatientId,
                AppointmentId = model.AppointmentId,
                IsWalkIn = model.IsWalkIn || !model.AppointmentId.HasValue,
                PriorityOrder = model.PriorityOrder,
                ChiefComplaint = model.ChiefComplaint,
                Notes = model.Notes
            }, cancellationToken);

            TempData["Success"] = $"OPD '{created.OpdNumber}' registered. Token #{created.TokenNumber} assigned to waiting queue.";
            return RedirectToAction(nameof(Queue), new { hospitalId = created.HospitalId, branchId = created.BranchId, doctorId = created.DoctorId, queueDate = created.VisitDate });
        }
        catch (AppException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await PopulateRegisterLookupsAsync(model, model.HospitalId, cancellationToken);
            return View(model);
        }
    }

    [HttpGet]
    [HasPermission("OPD.Queue.View")]
    public async Task<IActionResult> Queue([FromQuery] OpdQueueQuery query, CancellationToken cancellationToken)
    {
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        query.HospitalId ??= hospitals.FirstOrDefault()?.Id;
        var branches = query.HospitalId.HasValue
            ? (await _branchService.GetBranchesAsync(new BranchListQuery { HospitalId = query.HospitalId, IsActive = true, PageSize = 100 }, cancellationToken)).Items
            : [];
        var departments = query.HospitalId.HasValue
            ? (await _departmentService.GetDepartmentsAsync(new DepartmentListQuery { HospitalId = query.HospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items
            : [];
        var doctors = query.HospitalId.HasValue
            ? (await _doctorService.GetDoctorsAsync(new DoctorListQuery { HospitalId = query.HospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items
            : [];

        var items = await _opdService.GetQueueAsync(query, cancellationToken);
        return View(new OpdQueueBoardViewModel
        {
            Query = query,
            Items = items,
            Hospitals = hospitals,
            Branches = branches,
            Departments = departments,
            Doctors = doctors
        });
    }

    [HttpPost]
    [HasPermission("OPD.Queue.Manage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CallNext(Guid hospitalId, Guid? branchId, Guid? departmentId, Guid doctorId, DateOnly? queueDate, CancellationToken cancellationToken)
    {
        try
        {
            var called = await _opdService.CallNextPatientAsync(new CallNextQueueRequest
            {
                HospitalId = hospitalId,
                BranchId = branchId,
                DepartmentId = departmentId,
                DoctorId = doctorId,
                QueueDate = queueDate
            }, cancellationToken);

            TempData[called is null ? "Warning" : "Success"] = called is null
                ? "No waiting patients in the selected doctor's queue."
                : $"Called Token #{called.TokenNumber} ({called.PatientName}).";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }

        return RedirectToAction(nameof(Queue), new { hospitalId, branchId, departmentId, doctorId, queueDate });
    }

    [HttpPost]
    [HasPermission("OPD.Queue.Manage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StartConsultation(Guid queueId, Guid? hospitalId, Guid? branchId, Guid? doctorId, DateOnly? queueDate, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _opdService.StartConsultationFromQueueAsync(queueId, null, cancellationToken);
            TempData["Success"] = $"Token #{updated.TokenNumber} moved to InConsultation.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Queue), new { hospitalId, branchId, doctorId, queueDate });
    }

    [HttpPost]
    [HasPermission("OPD.Queue.Manage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Skip(Guid queueId, Guid? hospitalId, Guid? branchId, Guid? doctorId, DateOnly? queueDate, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _opdService.SkipQueueEntryAsync(queueId, new QueueActionRequest { Remarks = "Skipped at queue desk" }, cancellationToken);
            TempData["Warning"] = $"Token #{updated.TokenNumber} marked as Skipped.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Queue), new { hospitalId, branchId, doctorId, queueDate });
    }

    [HttpPost]
    [HasPermission("OPD.Queue.Manage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Requeue(Guid queueId, Guid? hospitalId, Guid? branchId, Guid? doctorId, DateOnly? queueDate, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _opdService.RequeueSkippedEntryAsync(queueId, new QueueActionRequest { Remarks = "Requeued into waiting list" }, cancellationToken);
            TempData["Success"] = $"Token #{updated.TokenNumber} requeued cleanly.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Queue), new { hospitalId, branchId, doctorId, queueDate });
    }

    [HttpPost]
    [HasPermission("OPD.Queue.Manage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelToken(Guid queueId, Guid? hospitalId, Guid? branchId, Guid? doctorId, DateOnly? queueDate, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _opdService.CancelQueueEntryAsync(queueId, new QueueActionRequest { Remarks = "Cancelled at queue board" }, cancellationToken);
            TempData["Warning"] = $"Token #{updated.TokenNumber} cancelled.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Queue), new { hospitalId, branchId, doctorId, queueDate });
    }

    private async Task PopulateRegisterLookupsAsync(OpdRegisterFormViewModel vm, Guid? hospitalId, CancellationToken ct)
    {
        vm.Hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, ct)).Items;
        var selHospital = hospitalId ?? vm.Hospitals.FirstOrDefault()?.Id;
        if (selHospital.HasValue)
        {
            vm.HospitalId = selHospital.Value;
            vm.Branches = (await _branchService.GetBranchesAsync(new BranchListQuery { HospitalId = selHospital, IsActive = true, PageSize = 100 }, ct)).Items;
            vm.Departments = (await _departmentService.GetDepartmentsAsync(new DepartmentListQuery { HospitalId = selHospital, IsActive = true, PageSize = 200 }, ct)).Items;
            vm.Doctors = (await _doctorService.GetDoctorsAsync(new DoctorListQuery { HospitalId = selHospital, IsActive = true, PageSize = 200 }, ct)).Items;
            vm.Patients = (await _patientService.GetPatientsAsync(new PatientListQuery { HospitalId = selHospital, IsActive = true, PageSize = 200 }, ct)).Items;
        }
    }
}

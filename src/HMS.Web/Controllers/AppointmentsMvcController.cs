using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Infrastructure.Security;
using HMS.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.Web.Controllers;

[Authorize]
public sealed class AppointmentsController : Controller
{
    private readonly IAppointmentService _appointmentService;
    private readonly IDoctorAvailabilityService _availabilityService;
    private readonly IHospitalService _hospitalService;
    private readonly IBranchService _branchService;
    private readonly IDepartmentService _departmentService;
    private readonly IDoctorService _doctorService;
    private readonly IPatientService _patientService;
    private readonly IMasterDataService _masterDataService;

    public AppointmentsController(
        IAppointmentService appointmentService,
        IDoctorAvailabilityService availabilityService,
        IHospitalService hospitalService,
        IBranchService branchService,
        IDepartmentService departmentService,
        IDoctorService doctorService,
        IPatientService patientService,
        IMasterDataService masterDataService)
    {
        _appointmentService = appointmentService;
        _availabilityService = availabilityService;
        _hospitalService = hospitalService;
        _branchService = branchService;
        _departmentService = departmentService;
        _doctorService = doctorService;
        _patientService = patientService;
        _masterDataService = masterDataService;
    }

    [HttpGet]
    [HasPermission("Appointments.Appointment.View")]
    public async Task<IActionResult> Index([FromQuery] AppointmentListQuery query, CancellationToken cancellationToken)
    {
        var result = await _appointmentService.GetAppointmentsAsync(query, cancellationToken);
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var branches = query.HospitalId.HasValue
            ? (await _branchService.GetBranchesAsync(new BranchListQuery { HospitalId = query.HospitalId, PageSize = 100 }, cancellationToken)).Items
            : [];
        var departments = query.HospitalId.HasValue
            ? (await _departmentService.GetDepartmentsAsync(new DepartmentListQuery { HospitalId = query.HospitalId, PageSize = 200 }, cancellationToken)).Items
            : [];
        var doctors = (await _doctorService.GetDoctorsAsync(new DoctorListQuery { HospitalId = query.HospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items;

        return View(new AppointmentListViewModel
        {
            Query = query,
            Result = result,
            Hospitals = hospitals,
            Branches = branches,
            Departments = departments,
            Doctors = doctors
        });
    }

    [HttpGet]
    [HasPermission("Appointments.Appointment.View")]
    public async Task<IActionResult> Calendar(Guid? hospitalId, Guid? branchId, Guid? doctorId, DateOnly? weekStart, CancellationToken cancellationToken)
    {
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var selectedHospitalId = hospitalId ?? hospitals.FirstOrDefault()?.Id;
        var doctors = selectedHospitalId.HasValue
            ? (await _doctorService.GetDoctorsAsync(new DoctorListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items
            : [];

        var today = DateOnly.FromDateTime(DateTime.Today);
        var diff = ((int)today.DayOfWeek + 6) % 7;
        var start = weekStart ?? today.AddDays(-diff);
        var end = start.AddDays(6);

        var appts = await _appointmentService.GetAppointmentsAsync(new AppointmentListQuery
        {
            HospitalId = selectedHospitalId,
            BranchId = branchId,
            DoctorId = doctorId,
            FromDate = start,
            ToDate = end,
            PageSize = 200
        }, cancellationToken);

        return View(new AppointmentCalendarViewModel
        {
            HospitalId = selectedHospitalId,
            BranchId = branchId,
            DoctorId = doctorId,
            WeekStartDate = start,
            WeekEndDate = end,
            Appointments = appts.Items,
            Hospitals = hospitals,
            Doctors = doctors
        });
    }

    [HttpGet]
    [HasPermission("Appointments.Appointment.Create")]
    public async Task<IActionResult> Book(Guid? hospitalId, Guid? branchId, Guid? doctorId, Guid? patientId, DateOnly? date, CancellationToken cancellationToken)
    {
        var vm = new AppointmentBookViewModel
        {
            AppointmentDate = date ?? DateOnly.FromDateTime(DateTime.Today.AddDays(1))
        };
        await PopulateBookLookupsAsync(vm, hospitalId, branchId, doctorId, patientId, cancellationToken);
        return View(vm);
    }

    [HttpPost]
    [HasPermission("Appointments.Appointment.Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Book(AppointmentBookViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await PopulateBookLookupsAsync(model, model.HospitalId, model.BranchId, model.DoctorId, model.PatientId, cancellationToken);
            return View(model);
        }

        try
        {
            var created = await _appointmentService.CreateAppointmentAsync(new CreateAppointmentRequest
            {
                HospitalId = model.HospitalId,
                BranchId = model.BranchId,
                DepartmentId = model.DepartmentId,
                DoctorId = model.DoctorId,
                PatientId = model.PatientId,
                AppointmentDate = model.AppointmentDate,
                StartTime = model.StartTime,
                EndTime = model.EndTime,
                AppointmentType = model.AppointmentType,
                ConsultationType = model.ConsultationType,
                BookingSource = "Staff",
                ReasonForVisit = model.ReasonForVisit,
                Notes = model.Notes
            }, cancellationToken);

            TempData["Success"] = $"Appointment '{created.AppointmentNumber}' booked successfully.";
            return RedirectToAction(nameof(Details), new { id = created.Id });
        }
        catch (AppException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await PopulateBookLookupsAsync(model, model.HospitalId, model.BranchId, model.DoctorId, model.PatientId, cancellationToken);
            return View(model);
        }
    }

    [HttpGet]
    [HasPermission("Appointments.Appointment.View")]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        return View(await _appointmentService.GetAppointmentByIdAsync(id, cancellationToken));
    }

    [HttpPost]
    [HasPermission("Appointments.Appointment.Confirm")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(Guid id, string? remarks, CancellationToken cancellationToken)
    {
        try
        {
            await _appointmentService.ConfirmAppointmentAsync(id, new AppointmentActionRequest { Remarks = remarks }, cancellationToken);
            TempData["Success"] = "Appointment confirmed.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [HasPermission("Appointments.Appointment.Confirm")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkArrived(Guid id, string? remarks, CancellationToken cancellationToken)
    {
        try
        {
            await _appointmentService.MarkArrivedAsync(id, new AppointmentActionRequest { Remarks = remarks }, cancellationToken);
            TempData["Success"] = "Patient checked in (Arrived).";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [HasPermission("Appointments.Appointment.Confirm")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkNoShow(Guid id, string? remarks, CancellationToken cancellationToken)
    {
        try
        {
            await _appointmentService.MarkNoShowAsync(id, new AppointmentActionRequest { Remarks = remarks }, cancellationToken);
            TempData["Warning"] = "Appointment marked as No-Show.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [HasPermission("Appointments.Appointment.Cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(Guid id, string cancellationReason, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(cancellationReason) || cancellationReason.Trim().Length < 3)
        {
            TempData["Error"] = "A valid cancellation reason (at least 3 characters) is required.";
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            await _appointmentService.CancelAppointmentAsync(id, new CancelAppointmentRequest { CancellationReason = cancellationReason }, cancellationToken);
            TempData["Success"] = "Appointment cancelled and logged.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [HasPermission("Appointments.Appointment.Reschedule")]
    public async Task<IActionResult> Reschedule(Guid id, DateOnly? newDate, CancellationToken cancellationToken)
    {
        var detail = await _appointmentService.GetAppointmentByIdAsync(id, cancellationToken);
        var appt = detail.Appointment;
        var targetDate = newDate ?? appt.AppointmentDate.AddDays(1);
        var slots = await _availabilityService.GetAvailableSlotsAsync(new AvailableSlotsQuery
        {
            HospitalId = appt.HospitalId,
            BranchId = appt.BranchId,
            DoctorId = appt.DoctorId,
            Date = targetDate
        }, cancellationToken);

        return View(new AppointmentRescheduleViewModel
        {
            Existing = appt,
            NewAppointmentDate = targetDate,
            NewStartTime = slots.FirstOrDefault(s => s.IsAvailable)?.StartTime ?? appt.StartTime,
            NewEndTime = slots.FirstOrDefault(s => s.IsAvailable)?.EndTime ?? appt.EndTime,
            BranchId = appt.BranchId,
            DepartmentId = appt.DepartmentId,
            InitialSlots = slots
        });
    }

    [HttpPost]
    [HasPermission("Appointments.Appointment.Reschedule")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reschedule(Guid id, AppointmentRescheduleViewModel model, CancellationToken cancellationToken)
    {
        var detail = await _appointmentService.GetAppointmentByIdAsync(id, cancellationToken);
        model.Existing = detail.Appointment;

        if (!ModelState.IsValid)
        {
            model.InitialSlots = await _availabilityService.GetAvailableSlotsAsync(new AvailableSlotsQuery
            {
                HospitalId = detail.Appointment.HospitalId,
                BranchId = model.BranchId ?? detail.Appointment.BranchId,
                DoctorId = detail.Appointment.DoctorId,
                Date = model.NewAppointmentDate
            }, cancellationToken);
            return View(model);
        }

        try
        {
            var created = await _appointmentService.RescheduleAppointmentAsync(id, new RescheduleAppointmentRequest
            {
                NewAppointmentDate = model.NewAppointmentDate,
                NewStartTime = model.NewStartTime,
                NewEndTime = model.NewEndTime,
                BranchId = model.BranchId,
                DepartmentId = model.DepartmentId,
                Reason = model.Reason,
                Notes = model.Notes
            }, cancellationToken);

            TempData["Success"] = $"Appointment rescheduled to '{created.AppointmentNumber}'.";
            return RedirectToAction(nameof(Details), new { id = created.Id });
        }
        catch (AppException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            model.InitialSlots = await _availabilityService.GetAvailableSlotsAsync(new AvailableSlotsQuery
            {
                HospitalId = detail.Appointment.HospitalId,
                BranchId = model.BranchId ?? detail.Appointment.BranchId,
                DoctorId = detail.Appointment.DoctorId,
                Date = model.NewAppointmentDate
            }, cancellationToken);
            return View(model);
        }
    }

    // Dynamic Cascading AJAX Lookups for Booking UI
    [HttpGet]
    [HasPermission("Appointments.Appointment.Create")]
    public async Task<IActionResult> LookupBookingContext(Guid hospitalId, CancellationToken cancellationToken)
    {
        var branches = (await _branchService.GetBranchesAsync(new BranchListQuery { HospitalId = hospitalId, IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var departments = (await _departmentService.GetDepartmentsAsync(new DepartmentListQuery { HospitalId = hospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items;
        var doctors = (await _doctorService.GetDoctorsAsync(new DoctorListQuery { HospitalId = hospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items;
        var patients = (await _patientService.GetPatientsAsync(new PatientListQuery { HospitalId = hospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items;

        return Json(new { branches, departments, doctors, patients });
    }

    [HttpGet]
    [HasPermission("Appointments.Appointment.View")]
    public async Task<IActionResult> LookupSlots(Guid hospitalId, Guid branchId, Guid doctorId, DateOnly date, CancellationToken cancellationToken)
    {
        var slots = await _availabilityService.GetAvailableSlotsAsync(new AvailableSlotsQuery
        {
            HospitalId = hospitalId,
            BranchId = branchId,
            DoctorId = doctorId,
            Date = date
        }, cancellationToken);

        return Json(slots);
    }

    private async Task PopulateBookLookupsAsync(
        AppointmentBookViewModel vm,
        Guid? hospitalId,
        Guid? branchId,
        Guid? doctorId,
        Guid? patientId,
        CancellationToken ct)
    {
        vm.Hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, ct)).Items;
        var selHospital = hospitalId ?? (vm.HospitalId != Guid.Empty ? vm.HospitalId : vm.Hospitals.FirstOrDefault()?.Id);
        if (selHospital.HasValue)
        {
            vm.HospitalId = selHospital.Value;
            vm.Branches = (await _branchService.GetBranchesAsync(new BranchListQuery { HospitalId = selHospital, IsActive = true, PageSize = 100 }, ct)).Items;
            vm.Departments = (await _departmentService.GetDepartmentsAsync(new DepartmentListQuery { HospitalId = selHospital, IsActive = true, PageSize = 200 }, ct)).Items;
            vm.Doctors = (await _doctorService.GetDoctorsAsync(new DoctorListQuery { HospitalId = selHospital, IsActive = true, PageSize = 200 }, ct)).Items;
            vm.Patients = (await _patientService.GetPatientsAsync(new PatientListQuery { HospitalId = selHospital, IsActive = true, PageSize = 200 }, ct)).Items;
        }

        vm.BranchId = branchId ?? (vm.BranchId != Guid.Empty ? vm.BranchId : vm.Branches.FirstOrDefault()?.Id ?? Guid.Empty);
        if (vm.DepartmentId == Guid.Empty)
            vm.DepartmentId = vm.Departments.FirstOrDefault()?.Id ?? Guid.Empty;
        vm.DoctorId = doctorId ?? (vm.DoctorId != Guid.Empty ? vm.DoctorId : vm.Doctors.FirstOrDefault()?.Id ?? Guid.Empty);
        if (patientId.HasValue)
            vm.PatientId = patientId.Value;

        vm.AppointmentTypes = (await _masterDataService.GetValuesAsync(new MasterDataQuery { CategoryCode = "APPOINTMENT_TYPE", IsActive = true, PageSize = 50 }, ct)).Items;
        vm.ConsultationTypes = (await _masterDataService.GetValuesAsync(new MasterDataQuery { CategoryCode = "CONSULTATION_TYPE", IsActive = true, PageSize = 50 }, ct)).Items;

        if (vm.HospitalId != Guid.Empty && vm.BranchId != Guid.Empty && vm.DoctorId != Guid.Empty)
        {
            vm.InitialSlots = await _availabilityService.GetAvailableSlotsAsync(new AvailableSlotsQuery
            {
                HospitalId = vm.HospitalId,
                BranchId = vm.BranchId,
                DoctorId = vm.DoctorId,
                Date = vm.AppointmentDate
            }, ct);
        }
    }
}

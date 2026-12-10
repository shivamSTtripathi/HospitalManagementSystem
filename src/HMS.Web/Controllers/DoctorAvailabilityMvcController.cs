using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Infrastructure.Security;
using HMS.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.Web.Controllers;

[Authorize]
public sealed class DoctorAvailabilityController : Controller
{
    private readonly IDoctorAvailabilityService _availabilityService;
    private readonly IHospitalService _hospitalService;
    private readonly IBranchService _branchService;
    private readonly IDoctorService _doctorService;

    public DoctorAvailabilityController(
        IDoctorAvailabilityService availabilityService,
        IHospitalService hospitalService,
        IBranchService branchService,
        IDoctorService doctorService)
    {
        _availabilityService = availabilityService;
        _hospitalService = hospitalService;
        _branchService = branchService;
        _doctorService = doctorService;
    }

    [HttpGet]
    [HasPermission("Doctors.Availability.View")]
    public async Task<IActionResult> Index([FromQuery] DoctorAvailabilityQuery query, CancellationToken cancellationToken)
    {
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var selectedHospitalId = query.HospitalId ?? hospitals.FirstOrDefault()?.Id;
        var branches = selectedHospitalId.HasValue
            ? (await _branchService.GetBranchesAsync(new BranchListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 100 }, cancellationToken)).Items
            : [];
        var doctors = selectedHospitalId.HasValue
            ? (await _doctorService.GetDoctorsAsync(new DoctorListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items
            : [];

        var availabilities = await _availabilityService.GetAvailabilitiesAsync(query, cancellationToken);
        IReadOnlyList<DoctorUnavailablePeriodDto> unavailable = [];
        var selectedDoctorId = query.DoctorId ?? doctors.FirstOrDefault()?.Id;
        if (selectedHospitalId.HasValue && selectedDoctorId.HasValue)
        {
            unavailable = await _availabilityService.GetUnavailablePeriodsAsync(selectedHospitalId.Value, selectedDoctorId.Value, null, null, cancellationToken);
        }

        var vm = new DoctorAvailabilityIndexViewModel
        {
            Query = query,
            Availabilities = availabilities,
            UnavailablePeriods = unavailable,
            Hospitals = hospitals,
            Branches = branches,
            Doctors = doctors,
            CreateSchedule = new CreateDoctorAvailabilityInput
            {
                HospitalId = selectedHospitalId ?? Guid.Empty,
                BranchId = query.BranchId ?? branches.FirstOrDefault()?.Id ?? Guid.Empty,
                DoctorId = selectedDoctorId ?? Guid.Empty
            },
            CreateUnavailable = new CreateDoctorUnavailableInput
            {
                HospitalId = selectedHospitalId ?? Guid.Empty,
                BranchId = query.BranchId,
                DoctorId = selectedDoctorId ?? Guid.Empty
            }
        };

        return View(vm);
    }

    [HttpPost]
    [HasPermission("Doctors.Availability.Manage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateSchedule(CreateDoctorAvailabilityInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { input.HospitalId, input.BranchId, input.DoctorId });
        }

        try
        {
            await _availabilityService.CreateAvailabilityAsync(new CreateDoctorAvailabilityRequest
            {
                HospitalId = input.HospitalId,
                BranchId = input.BranchId,
                DoctorId = input.DoctorId,
                DayOfWeek = input.DayOfWeek,
                StartTime = input.StartTime,
                EndTime = input.EndTime,
                BreakStartTime = input.BreakStartTime,
                BreakEndTime = input.BreakEndTime,
                SlotDurationMinutes = input.SlotDurationMinutes
            }, cancellationToken);

            TempData["Success"] = $"Added {input.DayOfWeek} availability schedule cleanly.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), new { input.HospitalId, input.BranchId, input.DoctorId });
    }

    [HttpPost]
    [HasPermission("Doctors.Availability.Manage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSchedule(Guid id, Guid? hospitalId, Guid? branchId, Guid? doctorId, CancellationToken cancellationToken)
    {
        try
        {
            await _availabilityService.DeleteAvailabilityAsync(id, cancellationToken);
            TempData["Success"] = "Availability slot window removed.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), new { hospitalId, branchId, doctorId });
    }

    [HttpPost]
    [HasPermission("Doctors.Availability.Manage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateUnavailable(CreateDoctorUnavailableInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { input.HospitalId, input.BranchId, input.DoctorId });
        }

        try
        {
            await _availabilityService.CreateUnavailablePeriodAsync(new CreateDoctorUnavailablePeriodRequest
            {
                HospitalId = input.HospitalId,
                BranchId = input.BranchId,
                DoctorId = input.DoctorId,
                StartDateTimeLocal = input.StartDateTimeLocal,
                EndDateTimeLocal = input.EndDateTimeLocal,
                PeriodType = input.PeriodType,
                Reason = input.Reason
            }, cancellationToken);

            TempData["Success"] = "Recorded doctor unavailable / leave period.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), new { input.HospitalId, input.BranchId, input.DoctorId });
    }

    [HttpPost]
    [HasPermission("Doctors.Availability.Manage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUnavailable(Guid id, Guid? hospitalId, Guid? branchId, Guid? doctorId, CancellationToken cancellationToken)
    {
        try
        {
            await _availabilityService.DeleteUnavailablePeriodAsync(id, cancellationToken);
            TempData["Success"] = "Removed unavailable period.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), new { hospitalId, branchId, doctorId });
    }
}

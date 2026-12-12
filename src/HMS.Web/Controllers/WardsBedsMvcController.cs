using FluentValidation;
using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Enums;
using HMS.Infrastructure.Security;
using HMS.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.Web.Controllers;

[Authorize]
public sealed class WardsController : Controller
{
    private readonly IWardAndBedService _wardAndBedService;
    private readonly IHospitalService _hospitalService;
    private readonly IBranchService _branchService;
    private readonly IDepartmentService _departmentService;
    private readonly IValidator<CreateWardRequest> _wardValidator;
    private readonly IValidator<CreateRoomRequest> _roomValidator;
    private readonly IValidator<CreateBedRequest> _bedValidator;

    public WardsController(
        IWardAndBedService wardAndBedService,
        IHospitalService hospitalService,
        IBranchService branchService,
        IDepartmentService departmentService,
        IValidator<CreateWardRequest> wardValidator,
        IValidator<CreateRoomRequest> roomValidator,
        IValidator<CreateBedRequest> bedValidator)
    {
        _wardAndBedService = wardAndBedService;
        _hospitalService = hospitalService;
        _branchService = branchService;
        _departmentService = departmentService;
        _wardValidator = wardValidator;
        _roomValidator = roomValidator;
        _bedValidator = bedValidator;
    }

    [HttpGet]
    [HasPermission("Wards.Ward.View")]
    public async Task<IActionResult> Index([FromQuery] WardListQuery query, [FromQuery] Guid? wardId, [FromQuery] BedStatus? bedStatus, CancellationToken cancellationToken)
    {
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var selectedHospitalId = query.HospitalId ?? hospitals.FirstOrDefault()?.Id;
        var branches = selectedHospitalId.HasValue
            ? (await _branchService.GetBranchesAsync(new BranchListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 100 }, cancellationToken)).Items
            : [];
        var departments = selectedHospitalId.HasValue
            ? (await _departmentService.GetDepartmentsAsync(new DepartmentListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items
            : [];

        var wards = await _wardAndBedService.GetWardsAsync(query, cancellationToken);
        var rooms = selectedHospitalId.HasValue
            ? await _wardAndBedService.GetRoomsAsync(selectedHospitalId.Value, wardId, cancellationToken)
            : [];
        var bedQuery = new BedListQuery { HospitalId = query.HospitalId, BranchId = query.BranchId, WardId = wardId, Status = bedStatus };
        var beds = await _wardAndBedService.GetBedsAsync(bedQuery, cancellationToken);

        return View(new WardsAndBedsViewModel
        {
            Query = query,
            BedQuery = bedQuery,
            Wards = wards,
            Rooms = rooms,
            Beds = beds,
            Hospitals = hospitals,
            Branches = branches,
            Departments = departments,
            CreateWard = new CreateWardRequest
            {
                HospitalId = selectedHospitalId ?? Guid.Empty,
                BranchId = branches.FirstOrDefault()?.Id ?? Guid.Empty
            },
            CreateRoom = new CreateRoomRequest
            {
                HospitalId = selectedHospitalId ?? Guid.Empty,
                BranchId = branches.FirstOrDefault()?.Id ?? Guid.Empty,
                WardId = wards.FirstOrDefault()?.Id ?? Guid.Empty
            },
            CreateBed = new CreateBedRequest
            {
                HospitalId = selectedHospitalId ?? Guid.Empty,
                BranchId = branches.FirstOrDefault()?.Id ?? Guid.Empty,
                WardId = wards.FirstOrDefault()?.Id ?? Guid.Empty
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Wards.Ward.Manage")]
    public async Task<IActionResult> CreateWard(CreateWardRequest createWard, CancellationToken cancellationToken)
    {
        var val = await _wardValidator.ValidateAsync(createWard, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = createWard.HospitalId });
        }

        try
        {
            await _wardAndBedService.CreateWardAsync(createWard, cancellationToken);
            TempData["Success"] = $"Ward '{createWard.Name}' created.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), new { hospitalId = createWard.HospitalId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Wards.Ward.Manage")]
    public async Task<IActionResult> CreateRoom(CreateRoomRequest createRoom, CancellationToken cancellationToken)
    {
        var val = await _roomValidator.ValidateAsync(createRoom, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = createRoom.HospitalId });
        }

        try
        {
            await _wardAndBedService.CreateRoomAsync(createRoom, cancellationToken);
            TempData["Success"] = $"Room '{createRoom.RoomNumber}' added.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), new { hospitalId = createRoom.HospitalId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Beds.Bed.Manage")]
    public async Task<IActionResult> CreateBed(CreateBedRequest createBed, CancellationToken cancellationToken)
    {
        var val = await _bedValidator.ValidateAsync(createBed, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = createBed.HospitalId });
        }

        try
        {
            await _wardAndBedService.CreateBedAsync(createBed, cancellationToken);
            TempData["Success"] = $"Bed '{createBed.BedNumber}' created.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), new { hospitalId = createBed.HospitalId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Beds.Bed.Manage")]
    public async Task<IActionResult> UpdateBedStatus(Guid bedId, BedStatus status, Guid? hospitalId, CancellationToken cancellationToken)
    {
        try
        {
            await _wardAndBedService.UpdateBedStatusAsync(bedId, new UpdateBedStatusRequest { Status = status }, cancellationToken);
            TempData["Success"] = $"Bed status updated to {status}.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), new { hospitalId });
    }
}

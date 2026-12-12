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
public sealed class FacilityOperationsController : Controller
{
    private readonly IFacilityOperationsService _facilityService;
    private readonly IHospitalService _hospitalService;
    private readonly IBranchService _branchService;
    private readonly IPatientService _patientService;
    private readonly IValidator<DispatchAmbulanceRequest> _dispatchValidator;
    private readonly IValidator<CreateMaintenanceTicketRequest> _ticketValidator;
    private readonly IValidator<CreateBiomedicalWasteLogRequest> _wasteValidator;

    public FacilityOperationsController(
        IFacilityOperationsService facilityService,
        IHospitalService hospitalService,
        IBranchService branchService,
        IPatientService patientService,
        IValidator<DispatchAmbulanceRequest> dispatchValidator,
        IValidator<CreateMaintenanceTicketRequest> ticketValidator,
        IValidator<CreateBiomedicalWasteLogRequest> wasteValidator)
    {
        _facilityService = facilityService;
        _hospitalService = hospitalService;
        _branchService = branchService;
        _patientService = patientService;
        _dispatchValidator = dispatchValidator;
        _ticketValidator = ticketValidator;
        _wasteValidator = wasteValidator;
    }

    [HttpGet]
    [HasPermission("Ambulance.Vehicle.View")]
    public async Task<IActionResult> Index(Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken)
    {
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var selectedHospitalId = hospitalId ?? hospitals.FirstOrDefault()?.Id;
        var branches = selectedHospitalId.HasValue
            ? (await _branchService.GetBranchesAsync(new BranchListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 100 }, cancellationToken)).Items
            : [];
        var selectedBranchId = branchId ?? branches.FirstOrDefault()?.Id;

        return View(new FacilityOperationsIndexViewModel
        {
            HospitalId = selectedHospitalId,
            BranchId = selectedBranchId,
            Hospitals = hospitals,
            Branches = branches,
            Patients = (await _patientService.GetPatientsAsync(new PatientListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items,
            Vehicles = await _facilityService.GetVehiclesAsync(selectedHospitalId, selectedBranchId, cancellationToken),
            Trips = await _facilityService.GetTripsAsync(selectedHospitalId, cancellationToken),
            Equipment = await _facilityService.GetEquipmentAsync(selectedHospitalId, selectedBranchId, cancellationToken),
            Tickets = await _facilityService.GetTicketsAsync(selectedHospitalId, cancellationToken),
            WasteLogs = await _facilityService.GetWasteLogsAsync(selectedHospitalId, cancellationToken)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Ambulance.Trip.Dispatch")]
    public async Task<IActionResult> CreateVehicle(CreateAmbulanceVehicleRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _facilityService.CreateVehicleAsync(request, cancellationToken);
            TempData["Success"] = $"Ambulance {created.VehicleNumber} registered.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId = request.BranchId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Ambulance.Trip.Dispatch")]
    public async Task<IActionResult> DispatchAmbulance(DispatchAmbulanceRequest request, CancellationToken cancellationToken)
    {
        var val = await _dispatchValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId = request.BranchId });
        }

        try
        {
            var trip = await _facilityService.DispatchAmbulanceAsync(request, cancellationToken);
            TempData["Success"] = $"Ambulance {trip.VehicleNumber} dispatched ({trip.TripNumber}).";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId = request.BranchId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Ambulance.Trip.Dispatch")]
    public async Task<IActionResult> CompleteTrip(Guid id, CompleteAmbulanceTripRequest request, Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken)
    {
        try
        {
            await _facilityService.CompleteTripAsync(id, request, cancellationToken);
            TempData["Success"] = "Ambulance trip completed and odometer updated.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { hospitalId, branchId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Facility.Maintenance.Manage")]
    public async Task<IActionResult> CreateEquipment(CreateFacilityEquipmentRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var eq = await _facilityService.CreateEquipmentAsync(request, cancellationToken);
            TempData["Success"] = $"Equipment {eq.AssetCode} ({eq.Name}) registered.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId = request.BranchId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Facility.Maintenance.Manage")]
    public async Task<IActionResult> CreateTicket(CreateMaintenanceTicketRequest request, CancellationToken cancellationToken)
    {
        var val = await _ticketValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId = request.BranchId });
        }

        try
        {
            var t = await _facilityService.CreateTicketAsync(request, cancellationToken);
            TempData["Success"] = $"Maintenance ticket {t.TicketNumber} logged.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId = request.BranchId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Facility.Maintenance.Manage")]
    public async Task<IActionResult> ResolveTicket(Guid id, ResolveMaintenanceTicketRequest request, Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken)
    {
        try
        {
            await _facilityService.ResolveTicketAsync(id, request, cancellationToken);
            TempData["Success"] = "Maintenance ticket resolved.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { hospitalId, branchId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Facility.Waste.Record")]
    public async Task<IActionResult> RecordWasteLog(CreateBiomedicalWasteLogRequest request, CancellationToken cancellationToken)
    {
        var val = await _wasteValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId = request.BranchId });
        }

        try
        {
            var w = await _facilityService.RecordWasteLogAsync(request, cancellationToken);
            TempData["Success"] = $"Biomedical waste manifest {w.ManifestNumber} logged.";
        }
        catch (AppException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId = request.BranchId });
    }
}

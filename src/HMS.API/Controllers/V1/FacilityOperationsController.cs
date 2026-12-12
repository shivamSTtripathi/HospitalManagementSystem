using Asp.Versioning;
using FluentValidation;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.API.Controllers.V1;

[ApiVersion("1.0")]
[Authorize]
public sealed class FacilityOperationsController : BaseApiController
{
    private readonly IFacilityOperationsService _facilityService;
    private readonly IValidator<DispatchAmbulanceRequest> _dispatchValidator;
    private readonly IValidator<CreateMaintenanceTicketRequest> _ticketValidator;
    private readonly IValidator<CreateBiomedicalWasteLogRequest> _wasteValidator;

    public FacilityOperationsController(
        IFacilityOperationsService facilityService,
        IValidator<DispatchAmbulanceRequest> dispatchValidator,
        IValidator<CreateMaintenanceTicketRequest> ticketValidator,
        IValidator<CreateBiomedicalWasteLogRequest> wasteValidator)
    {
        _facilityService = facilityService;
        _dispatchValidator = dispatchValidator;
        _ticketValidator = ticketValidator;
        _wasteValidator = wasteValidator;
    }

    [HttpGet("ambulances")]
    [HasPermission("Ambulance.Vehicle.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AmbulanceVehicleDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AmbulanceVehicleDto>>>> GetVehicles(
        [FromQuery] Guid? hospitalId,
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _facilityService.GetVehiclesAsync(hospitalId, branchId, cancellationToken), "Ambulance fleet retrieved.");
    }

    [HttpPost("ambulances")]
    [HasPermission("Ambulance.Trip.Dispatch")]
    [ProducesResponseType(typeof(ApiResponse<AmbulanceVehicleDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<AmbulanceVehicleDto>>> CreateVehicle(
        [FromBody] CreateAmbulanceVehicleRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _facilityService.CreateVehicleAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetVehicles), new { hospitalId = created.HospitalId, branchId = created.BranchId }, created, "Ambulance registered.");
    }

    [HttpGet("ambulance-trips")]
    [HasPermission("Ambulance.Vehicle.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AmbulanceTripDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AmbulanceTripDto>>>> GetTrips(
        [FromQuery] Guid? hospitalId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _facilityService.GetTripsAsync(hospitalId, cancellationToken), "Ambulance trips retrieved.");
    }

    [HttpPost("ambulance-trips/dispatch")]
    [HasPermission("Ambulance.Trip.Dispatch")]
    [ProducesResponseType(typeof(ApiResponse<AmbulanceTripDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<AmbulanceTripDto>>> DispatchTrip(
        [FromBody] DispatchAmbulanceRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_dispatchValidator, request, cancellationToken);
        var created = await _facilityService.DispatchAmbulanceAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetTrips), new { hospitalId = request.HospitalId }, created, "Ambulance dispatched.");
    }

    [HttpPost("ambulance-trips/{id:guid}/complete")]
    [HasPermission("Ambulance.Trip.Dispatch")]
    [ProducesResponseType(typeof(ApiResponse<AmbulanceTripDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AmbulanceTripDto>>> CompleteTrip(
        Guid id,
        [FromBody] CompleteAmbulanceTripRequest request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _facilityService.CompleteTripAsync(id, request, cancellationToken), "Ambulance trip completed.");
    }

    [HttpGet("equipment")]
    [HasPermission("Facility.Maintenance.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<FacilityEquipmentDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<FacilityEquipmentDto>>>> GetEquipment(
        [FromQuery] Guid? hospitalId,
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _facilityService.GetEquipmentAsync(hospitalId, branchId, cancellationToken), "Equipment assets retrieved.");
    }

    [HttpPost("equipment")]
    [HasPermission("Facility.Maintenance.Manage")]
    [ProducesResponseType(typeof(ApiResponse<FacilityEquipmentDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<FacilityEquipmentDto>>> CreateEquipment(
        [FromBody] CreateFacilityEquipmentRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _facilityService.CreateEquipmentAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetEquipment), new { hospitalId = request.HospitalId, branchId = request.BranchId }, created, "Equipment registered.");
    }

    [HttpGet("tickets")]
    [HasPermission("Facility.Maintenance.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MaintenanceTicketDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<MaintenanceTicketDto>>>> GetTickets(
        [FromQuery] Guid? hospitalId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _facilityService.GetTicketsAsync(hospitalId, cancellationToken), "Maintenance tickets retrieved.");
    }

    [HttpPost("tickets")]
    [HasPermission("Facility.Maintenance.Manage")]
    [ProducesResponseType(typeof(ApiResponse<MaintenanceTicketDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<MaintenanceTicketDto>>> CreateTicket(
        [FromBody] CreateMaintenanceTicketRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_ticketValidator, request, cancellationToken);
        var created = await _facilityService.CreateTicketAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetTickets), new { hospitalId = request.HospitalId }, created, "Maintenance ticket created.");
    }

    [HttpPost("tickets/{id:guid}/resolve")]
    [HasPermission("Facility.Maintenance.Manage")]
    [ProducesResponseType(typeof(ApiResponse<MaintenanceTicketDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<MaintenanceTicketDto>>> ResolveTicket(
        Guid id,
        [FromBody] ResolveMaintenanceTicketRequest request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _facilityService.ResolveTicketAsync(id, request, cancellationToken), "Maintenance ticket resolved.");
    }

    [HttpGet("waste-logs")]
    [HasPermission("Facility.Maintenance.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<BiomedicalWasteLogDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<BiomedicalWasteLogDto>>>> GetWasteLogs(
        [FromQuery] Guid? hospitalId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _facilityService.GetWasteLogsAsync(hospitalId, cancellationToken), "Biomedical waste logs retrieved.");
    }

    [HttpPost("waste-logs")]
    [HasPermission("Facility.Waste.Record")]
    [ProducesResponseType(typeof(ApiResponse<BiomedicalWasteLogDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<BiomedicalWasteLogDto>>> RecordWasteLog(
        [FromBody] CreateBiomedicalWasteLogRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_wasteValidator, request, cancellationToken);
        var created = await _facilityService.RecordWasteLogAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetWasteLogs), new { hospitalId = request.HospitalId }, created, "Biomedical waste manifest recorded.");
    }
}

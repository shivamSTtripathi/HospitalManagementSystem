using Asp.Versioning;
using FluentValidation;
using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.API.Controllers.V1;

[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/doctor-availability")]
public sealed class DoctorAvailabilityController : BaseApiController
{
    private readonly IDoctorAvailabilityService _availabilityService;
    private readonly IValidator<CreateDoctorAvailabilityRequest> _createValidator;
    private readonly IValidator<UpdateDoctorAvailabilityRequest> _updateValidator;
    private readonly IValidator<CreateDoctorUnavailablePeriodRequest> _unavailableValidator;

    public DoctorAvailabilityController(
        IDoctorAvailabilityService availabilityService,
        IValidator<CreateDoctorAvailabilityRequest> createValidator,
        IValidator<UpdateDoctorAvailabilityRequest> updateValidator,
        IValidator<CreateDoctorUnavailablePeriodRequest> unavailableValidator)
    {
        _availabilityService = availabilityService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _unavailableValidator = unavailableValidator;
    }

    [HttpGet]
    [HasPermission("Doctors.Availability.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<DoctorAvailabilityDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<DoctorAvailabilityDto>>>> GetAvailabilities(
        [FromQuery] DoctorAvailabilityQuery query,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _availabilityService.GetAvailabilitiesAsync(query, cancellationToken), "Doctor availability retrieved.");
    }

    [HttpPost]
    [HasPermission("Doctors.Availability.Manage")]
    [ProducesResponseType(typeof(ApiResponse<DoctorAvailabilityDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<DoctorAvailabilityDto>>> CreateAvailability(
        [FromBody] CreateDoctorAvailabilityRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        var created = await _availabilityService.CreateAvailabilityAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetAvailabilities), new { doctorId = created.DoctorId, hospitalId = created.HospitalId }, created, "Doctor availability created.");
    }

    [HttpPut("{id:guid}")]
    [HasPermission("Doctors.Availability.Manage")]
    [ProducesResponseType(typeof(ApiResponse<DoctorAvailabilityDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<DoctorAvailabilityDto>>> UpdateAvailability(
        Guid id,
        [FromBody] UpdateDoctorAvailabilityRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _updateValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        return SuccessResponse(await _availabilityService.UpdateAvailabilityAsync(id, request, cancellationToken), "Doctor availability updated.");
    }

    [HttpDelete("{id:guid}")]
    [HasPermission("Doctors.Availability.Manage")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object>>> DeleteAvailability(Guid id, CancellationToken cancellationToken)
    {
        await _availabilityService.DeleteAvailabilityAsync(id, cancellationToken);
        return SuccessResponse<object>(new { deleted = true }, "Doctor availability deleted.");
    }

    [HttpGet("unavailable")]
    [HasPermission("Doctors.Availability.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<DoctorUnavailablePeriodDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<DoctorUnavailablePeriodDto>>>> GetUnavailablePeriods(
        [FromQuery] Guid hospitalId,
        [FromQuery] Guid doctorId,
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(
            await _availabilityService.GetUnavailablePeriodsAsync(hospitalId, doctorId, fromDate, toDate, cancellationToken),
            "Doctor unavailable periods retrieved.");
    }

    [HttpPost("unavailable")]
    [HasPermission("Doctors.Availability.Manage")]
    [ProducesResponseType(typeof(ApiResponse<DoctorUnavailablePeriodDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<DoctorUnavailablePeriodDto>>> CreateUnavailablePeriod(
        [FromBody] CreateDoctorUnavailablePeriodRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _unavailableValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        var created = await _availabilityService.CreateUnavailablePeriodAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetUnavailablePeriods), new { hospitalId = created.HospitalId, doctorId = created.DoctorId }, created, "Doctor unavailable period recorded.");
    }

    [HttpDelete("unavailable/{id:guid}")]
    [HasPermission("Doctors.Availability.Manage")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object>>> DeleteUnavailablePeriod(Guid id, CancellationToken cancellationToken)
    {
        await _availabilityService.DeleteUnavailablePeriodAsync(id, cancellationToken);
        return SuccessResponse<object>(new { deleted = true }, "Doctor unavailable period removed.");
    }

    [HttpGet("slots")]
    [HasPermission("Doctors.Availability.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<DoctorSlotDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<DoctorSlotDto>>>> GetAvailableSlots(
        [FromQuery] AvailableSlotsQuery query,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _availabilityService.GetAvailableSlotsAsync(query, cancellationToken), "Doctor appointment slots calculated.");
    }
}

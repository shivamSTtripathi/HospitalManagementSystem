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
public sealed class OperationTheatreController : BaseApiController
{
    private readonly IOperationTheatreService _otService;
    private readonly IValidator<CreateOperatingTheatreRequest> _otValidator;
    private readonly IValidator<ScheduleSurgeryRequest> _surgeryValidator;

    public OperationTheatreController(
        IOperationTheatreService otService,
        IValidator<CreateOperatingTheatreRequest> otValidator,
        IValidator<ScheduleSurgeryRequest> surgeryValidator)
    {
        _otService = otService;
        _otValidator = otValidator;
        _surgeryValidator = surgeryValidator;
    }

    [HttpGet("theatres")]
    [HasPermission("OT.Schedule.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<OperatingTheatreDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<OperatingTheatreDto>>>> GetTheatres(
        [FromQuery] Guid? hospitalId,
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _otService.GetTheatresAsync(hospitalId, branchId, cancellationToken), "Operating theatres retrieved.");
    }

    [HttpPost("theatres")]
    [HasPermission("OT.Schedule.Manage")]
    [ProducesResponseType(typeof(ApiResponse<OperatingTheatreDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<OperatingTheatreDto>>> CreateTheatre(
        [FromBody] CreateOperatingTheatreRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_otValidator, request, cancellationToken);
        var created = await _otService.CreateTheatreAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetTheatres), new { hospitalId = created.HospitalId, branchId = created.BranchId }, created, "Operating theatre created.");
    }

    [HttpGet("surgeries")]
    [HasPermission("OT.Schedule.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<SurgeryScheduleDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SurgeryScheduleDto>>>> GetSurgeries(
        [FromQuery] Guid? hospitalId,
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _otService.GetSurgeriesAsync(hospitalId, branchId, cancellationToken), "Surgery schedules retrieved.");
    }

    [HttpPost("surgeries")]
    [HasPermission("OT.Schedule.Manage")]
    [ProducesResponseType(typeof(ApiResponse<SurgeryScheduleDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<SurgeryScheduleDto>>> ScheduleSurgery(
        [FromBody] ScheduleSurgeryRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_surgeryValidator, request, cancellationToken);
        var created = await _otService.ScheduleSurgeryAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetSurgeries), new { hospitalId = created.HospitalId, branchId = created.BranchId }, created, "Surgery scheduled.");
    }

    [HttpPost("surgeries/{id:guid}/pre-op")]
    [HasPermission("OT.Record.Manage")]
    [ProducesResponseType(typeof(ApiResponse<SurgeryScheduleDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<SurgeryScheduleDto>>> CompletePreOpChecklist(
        Guid id,
        [FromBody] CompletePreOpChecklistRequest request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _otService.CompletePreOpChecklistAsync(id, request, cancellationToken), "Pre-op safety checklist recorded.");
    }

    [HttpPost("surgeries/{id:guid}/start")]
    [HasPermission("OT.Record.Manage")]
    [ProducesResponseType(typeof(ApiResponse<SurgeryScheduleDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<SurgeryScheduleDto>>> StartSurgery(Guid id, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _otService.StartSurgeryAsync(id, cancellationToken), "Surgery started.");
    }

    [HttpPost("surgeries/{id:guid}/complete")]
    [HasPermission("OT.Record.Manage")]
    [ProducesResponseType(typeof(ApiResponse<SurgeryScheduleDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<SurgeryScheduleDto>>> CompleteSurgery(
        Guid id,
        [FromBody] CompleteSurgeryRequest request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _otService.CompleteSurgeryAsync(id, request, cancellationToken), "Surgery completed and documented.");
    }
}

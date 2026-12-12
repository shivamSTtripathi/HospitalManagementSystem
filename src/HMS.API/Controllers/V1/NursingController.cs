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
public sealed class NursingController : BaseApiController
{
    private readonly INursingService _nursingService;
    private readonly IValidator<AssignNurseRequest> _assignValidator;
    private readonly IValidator<RecordNursingVitalsRequest> _vitalsValidator;
    private readonly IValidator<CreateNursingNoteRequest> _noteValidator;
    private readonly IValidator<ScheduleMarRequest> _marValidator;

    public NursingController(
        INursingService nursingService,
        IValidator<AssignNurseRequest> assignValidator,
        IValidator<RecordNursingVitalsRequest> vitalsValidator,
        IValidator<CreateNursingNoteRequest> noteValidator,
        IValidator<ScheduleMarRequest> marValidator)
    {
        _nursingService = nursingService;
        _assignValidator = assignValidator;
        _vitalsValidator = vitalsValidator;
        _noteValidator = noteValidator;
        _marValidator = marValidator;
    }

    [HttpGet("admissions/{admissionId:guid}/assignments")]
    [HasPermission("Nursing.Care.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<NursingAssignmentDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<NursingAssignmentDto>>>> GetAssignments(Guid admissionId, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _nursingService.GetNursingAssignmentsAsync(admissionId, cancellationToken), "Nursing assignments retrieved.");
    }

    [HttpPost("admissions/{admissionId:guid}/assignments")]
    [HasPermission("Nursing.Assignment.Manage")]
    [ProducesResponseType(typeof(ApiResponse<NursingAssignmentDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<NursingAssignmentDto>>> AssignNurse(
        Guid admissionId,
        [FromBody] AssignNurseRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_assignValidator, request, cancellationToken);
        var created = await _nursingService.AssignNurseAsync(admissionId, request, cancellationToken);
        return CreatedResponse(nameof(GetAssignments), new { admissionId }, created, "Nurse assigned to inpatient admission.");
    }

    [HttpGet("admissions/{admissionId:guid}/vitals")]
    [HasPermission("Nursing.Care.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<NursingVitalRecordDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<NursingVitalRecordDto>>>> GetVitals(Guid admissionId, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _nursingService.GetVitalsAsync(admissionId, cancellationToken), "Nursing vitals retrieved.");
    }

    [HttpPost("admissions/{admissionId:guid}/vitals")]
    [HasPermission("Nursing.Care.Record")]
    [ProducesResponseType(typeof(ApiResponse<NursingVitalRecordDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<NursingVitalRecordDto>>> RecordVitals(
        Guid admissionId,
        [FromBody] RecordNursingVitalsRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_vitalsValidator, request, cancellationToken);
        var created = await _nursingService.RecordVitalsAsync(admissionId, request, cancellationToken);
        return CreatedResponse(nameof(GetVitals), new { admissionId }, created, "Nursing vitals recorded.");
    }

    [HttpGet("admissions/{admissionId:guid}/notes")]
    [HasPermission("Nursing.Care.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<NursingNoteDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<NursingNoteDto>>>> GetNotes(Guid admissionId, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _nursingService.GetNursingNotesAsync(admissionId, cancellationToken), "Nursing notes retrieved.");
    }

    [HttpPost("admissions/{admissionId:guid}/notes")]
    [HasPermission("Nursing.Care.Record")]
    [ProducesResponseType(typeof(ApiResponse<NursingNoteDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<NursingNoteDto>>> AddNote(
        Guid admissionId,
        [FromBody] CreateNursingNoteRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_noteValidator, request, cancellationToken);
        var created = await _nursingService.AddNursingNoteAsync(admissionId, request, cancellationToken);
        return CreatedResponse(nameof(GetNotes), new { admissionId }, created, "Nursing note recorded.");
    }

    [HttpGet("admissions/{admissionId:guid}/mar")]
    [HasPermission("Nursing.Care.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MarRecordDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<MarRecordDto>>>> GetMarRecords(Guid admissionId, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _nursingService.GetMarRecordsAsync(admissionId, cancellationToken), "MAR schedule retrieved.");
    }

    [HttpPost("admissions/{admissionId:guid}/mar")]
    [HasPermission("Nursing.MAR.Administer")]
    [ProducesResponseType(typeof(ApiResponse<MarRecordDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<MarRecordDto>>> ScheduleMar(
        Guid admissionId,
        [FromBody] ScheduleMarRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_marValidator, request, cancellationToken);
        var created = await _nursingService.ScheduleMarAsync(admissionId, request, cancellationToken);
        return CreatedResponse(nameof(GetMarRecords), new { admissionId }, created, "MAR dose scheduled.");
    }

    [HttpPost("mar/{marId:guid}/execute")]
    [HasPermission("Nursing.MAR.Administer")]
    [ProducesResponseType(typeof(ApiResponse<MarRecordDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<MarRecordDto>>> ExecuteMar(
        Guid marId,
        [FromBody] ExecuteMarRequest request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _nursingService.ExecuteMarAsync(marId, request, cancellationToken), "MAR administration recorded.");
    }
}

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
public sealed class TelemedicineController : BaseApiController
{
    private readonly ITelemedicineAndPortalService _service;
    private readonly IValidator<ScheduleTelemedicineSessionRequest> _validator;

    public TelemedicineController(
        ITelemedicineAndPortalService service,
        IValidator<ScheduleTelemedicineSessionRequest> validator)
    {
        _service = service;
        _validator = validator;
    }

    [HttpGet("sessions")]
    [HasPermission("Telemedicine.Session.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<TelemedicineSessionDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TelemedicineSessionDto>>>> GetSessions(
        [FromQuery] Guid? hospitalId,
        [FromQuery] Guid? doctorId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _service.GetSessionsAsync(hospitalId, doctorId, cancellationToken), "Telemedicine sessions retrieved.");
    }

    [HttpPost("sessions")]
    [HasPermission("Telemedicine.Session.Manage")]
    [ProducesResponseType(typeof(ApiResponse<TelemedicineSessionDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<TelemedicineSessionDto>>> ScheduleSession(
        [FromBody] ScheduleTelemedicineSessionRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_validator, request, cancellationToken);
        var created = await _service.ScheduleSessionAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetSessions), new { hospitalId = created.HospitalId }, created, "Telemedicine video session scheduled.");
    }

    [HttpPost("sessions/{id:guid}/start")]
    [HasPermission("Telemedicine.Session.Manage")]
    [ProducesResponseType(typeof(ApiResponse<TelemedicineSessionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<TelemedicineSessionDto>>> StartSession(Guid id, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _service.StartSessionAsync(id, cancellationToken), "Telemedicine video session started.");
    }

    [HttpPost("sessions/{id:guid}/complete")]
    [HasPermission("Telemedicine.Session.Manage")]
    [ProducesResponseType(typeof(ApiResponse<TelemedicineSessionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<TelemedicineSessionDto>>> CompleteSession(
        Guid id,
        [FromBody] CompleteTelemedicineSessionRequest request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _service.CompleteSessionAsync(id, request, cancellationToken), "Telemedicine session completed.");
    }
}

[ApiVersion("1.0")]
[Authorize]
public sealed class PatientPortalController : BaseApiController
{
    private readonly ITelemedicineAndPortalService _service;
    private readonly IValidator<SubmitPatientFeedbackRequest> _feedbackValidator;

    public PatientPortalController(
        ITelemedicineAndPortalService service,
        IValidator<SubmitPatientFeedbackRequest> feedbackValidator)
    {
        _service = service;
        _feedbackValidator = feedbackValidator;
    }

    [HttpGet("summary")]
    [HasPermission("Telemedicine.Portal.Access")]
    [ProducesResponseType(typeof(ApiResponse<PatientPortalSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PatientPortalSummaryDto>>> GetOwnSummary(CancellationToken cancellationToken)
    {
        return SuccessResponse(await _service.GetOwnPortalSummaryAsync(cancellationToken), "Patient portal summary retrieved.");
    }

    [HttpPost("feedback")]
    [HasPermission("Telemedicine.Portal.Access")]
    [ProducesResponseType(typeof(ApiResponse<PatientFeedbackDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<PatientFeedbackDto>>> SubmitFeedback(
        [FromBody] SubmitPatientFeedbackRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_feedbackValidator, request, cancellationToken);
        var created = await _service.SubmitOwnFeedbackAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetOwnSummary), new { }, created, "Feedback submitted.");
    }

    [HttpPost("telemedicine/{sessionId:guid}/consent")]
    [HasPermission("Telemedicine.Portal.Access")]
    [ProducesResponseType(typeof(ApiResponse<TelemedicineSessionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<TelemedicineSessionDto>>> ConsentSession(Guid sessionId, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _service.RecordOwnSessionConsentAsync(sessionId, cancellationToken), "Telemedicine consent recorded.");
    }
}

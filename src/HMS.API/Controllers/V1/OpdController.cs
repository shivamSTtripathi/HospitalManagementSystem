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
public sealed class OpdController : BaseApiController
{
    private readonly IOpdService _opdService;
    private readonly IValidator<CreateOpdRegistrationRequest> _createValidator;

    public OpdController(IOpdService opdService, IValidator<CreateOpdRegistrationRequest> createValidator)
    {
        _opdService = opdService;
        _createValidator = createValidator;
    }

    [HttpGet("registrations")]
    [HasPermission("OPD.OPDRegistration.View")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<OpdRegistrationDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<OpdRegistrationDto>>>> GetRegistrations(
        [FromQuery] OpdRegistrationListQuery query,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _opdService.GetRegistrationsAsync(query, cancellationToken), "OPD registrations retrieved.");
    }

    [HttpGet("registrations/{id:guid}")]
    [HasPermission("OPD.OPDRegistration.View")]
    [ProducesResponseType(typeof(ApiResponse<OpdRegistrationDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<OpdRegistrationDto>>> GetRegistrationById(Guid id, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _opdService.GetRegistrationByIdAsync(id, cancellationToken), "OPD registration retrieved.");
    }

    [HttpPost("registrations")]
    [HasPermission("OPD.OPDRegistration.Create")]
    [ProducesResponseType(typeof(ApiResponse<OpdRegistrationDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<OpdRegistrationDto>>> CreateRegistration(
        [FromBody] CreateOpdRegistrationRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        var created = await _opdService.CreateRegistrationAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetRegistrationById), new { id = created.Id }, created, "OPD visit registered and queue token assigned.");
    }

    [HttpGet("queue")]
    [HasPermission("OPD.Queue.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<OpdQueueItemDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<OpdQueueItemDto>>>> GetQueue(
        [FromQuery] OpdQueueQuery query,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _opdService.GetQueueAsync(query, cancellationToken), "OPD queue retrieved.");
    }

    [HttpGet("queue/{queueId:guid}/history")]
    [HasPermission("OPD.Queue.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<OpdQueueHistoryDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<OpdQueueHistoryDto>>>> GetQueueHistory(
        Guid queueId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _opdService.GetQueueHistoryAsync(queueId, cancellationToken), "OPD queue history retrieved.");
    }

    [HttpPost("queue/call-next")]
    [HasPermission("OPD.Queue.Manage")]
    [ProducesResponseType(typeof(ApiResponse<OpdQueueItemDto?>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<OpdQueueItemDto?>>> CallNextPatient(
        [FromBody] CallNextQueueRequest request,
        CancellationToken cancellationToken)
    {
        var called = await _opdService.CallNextPatientAsync(request, cancellationToken);
        return SuccessResponse(called, called is null ? "No waiting patients in queue." : $"Token #{called.TokenNumber} called.");
    }

    [HttpPost("queue/{queueId:guid}/start-consultation")]
    [HasPermission("OPD.Queue.Manage")]
    [ProducesResponseType(typeof(ApiResponse<OpdQueueItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<OpdQueueItemDto>>> StartConsultation(
        Guid queueId,
        [FromBody] QueueActionRequest? request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _opdService.StartConsultationFromQueueAsync(queueId, request, cancellationToken), "Consultation started.");
    }

    [HttpPost("queue/{queueId:guid}/skip")]
    [HasPermission("OPD.Queue.Manage")]
    [ProducesResponseType(typeof(ApiResponse<OpdQueueItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<OpdQueueItemDto>>> SkipQueueEntry(
        Guid queueId,
        [FromBody] QueueActionRequest? request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _opdService.SkipQueueEntryAsync(queueId, request, cancellationToken), "Patient marked as skipped.");
    }

    [HttpPost("queue/{queueId:guid}/requeue")]
    [HasPermission("OPD.Queue.Manage")]
    [ProducesResponseType(typeof(ApiResponse<OpdQueueItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<OpdQueueItemDto>>> RequeueSkippedEntry(
        Guid queueId,
        [FromBody] QueueActionRequest? request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _opdService.RequeueSkippedEntryAsync(queueId, request, cancellationToken), "Skipped patient requeued.");
    }

    [HttpPost("queue/{queueId:guid}/cancel")]
    [HasPermission("OPD.Queue.Manage")]
    [ProducesResponseType(typeof(ApiResponse<OpdQueueItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<OpdQueueItemDto>>> CancelQueueEntry(
        Guid queueId,
        [FromBody] QueueActionRequest? request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _opdService.CancelQueueEntryAsync(queueId, request, cancellationToken), "Queue entry cancelled.");
    }
}

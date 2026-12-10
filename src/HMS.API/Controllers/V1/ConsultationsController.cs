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
public sealed class ConsultationsController : BaseApiController
{
    private readonly IConsultationService _consultationService;
    private readonly IValidator<CreateConsultationRequest> _createValidator;
    private readonly IValidator<UpdateConsultationRequest> _updateValidator;
    private readonly IValidator<CompleteConsultationRequest> _completeValidator;

    public ConsultationsController(
        IConsultationService consultationService,
        IValidator<CreateConsultationRequest> createValidator,
        IValidator<UpdateConsultationRequest> updateValidator,
        IValidator<CompleteConsultationRequest> completeValidator)
    {
        _consultationService = consultationService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _completeValidator = completeValidator;
    }

    [HttpGet]
    [HasPermission("OPD.Consultation.View")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ConsultationDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<ConsultationDto>>>> GetConsultations(
        [FromQuery] ConsultationListQuery query,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _consultationService.GetConsultationsAsync(query, cancellationToken), "Consultations retrieved.");
    }

    [HttpGet("{id:guid}")]
    [HasPermission("OPD.Consultation.View")]
    [ProducesResponseType(typeof(ApiResponse<ConsultationDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ConsultationDto>>> GetConsultationById(Guid id, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _consultationService.GetConsultationByIdAsync(id, cancellationToken), "Consultation retrieved.");
    }

    [HttpGet("patient/{patientId:guid}/history")]
    [HasPermission("OPD.Consultation.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ConsultationDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ConsultationDto>>>> GetPatientHistory(Guid patientId, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _consultationService.GetPatientConsultationHistoryAsync(patientId, cancellationToken), "Patient consultation history retrieved.");
    }

    [HttpPost]
    [HasPermission("OPD.Consultation.Create")]
    [ProducesResponseType(typeof(ApiResponse<ConsultationDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<ConsultationDto>>> CreateOrOpenConsultation(
        [FromBody] CreateConsultationRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        var created = await _consultationService.CreateOrOpenConsultationAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetConsultationById), new { id = created.Id }, created, "Consultation opened cleanly.");
    }

    [HttpPut("{id:guid}")]
    [HasPermission("OPD.Consultation.Edit")]
    [ProducesResponseType(typeof(ApiResponse<ConsultationDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ConsultationDto>>> UpdateConsultation(
        Guid id,
        [FromBody] UpdateConsultationRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _updateValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        return SuccessResponse(await _consultationService.UpdateConsultationAsync(id, request, cancellationToken), "Consultation saved.");
    }

    [HttpPost("{id:guid}/complete")]
    [HasPermission("OPD.Consultation.Complete")]
    [ProducesResponseType(typeof(ApiResponse<ConsultationDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ConsultationDto>>> CompleteConsultation(
        Guid id,
        [FromBody] CompleteConsultationRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _completeValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        return SuccessResponse(await _consultationService.CompleteConsultationAsync(id, request, cancellationToken), "Consultation completed and locked.");
    }
}

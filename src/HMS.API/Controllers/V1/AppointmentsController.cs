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
public sealed class AppointmentsController : BaseApiController
{
    private readonly IAppointmentService _appointmentService;
    private readonly IValidator<CreateAppointmentRequest> _createValidator;
    private readonly IValidator<UpdateAppointmentRequest> _updateValidator;
    private readonly IValidator<RescheduleAppointmentRequest> _rescheduleValidator;
    private readonly IValidator<CancelAppointmentRequest> _cancelValidator;

    public AppointmentsController(
        IAppointmentService appointmentService,
        IValidator<CreateAppointmentRequest> createValidator,
        IValidator<UpdateAppointmentRequest> updateValidator,
        IValidator<RescheduleAppointmentRequest> rescheduleValidator,
        IValidator<CancelAppointmentRequest> cancelValidator)
    {
        _appointmentService = appointmentService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _rescheduleValidator = rescheduleValidator;
        _cancelValidator = cancelValidator;
    }

    [HttpGet]
    [HasPermission("Appointments.Appointment.View")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AppointmentDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<AppointmentDto>>>> GetAppointments(
        [FromQuery] AppointmentListQuery query,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _appointmentService.GetAppointmentsAsync(query, cancellationToken), "Appointments retrieved.");
    }

    [HttpGet("{id:guid}")]
    [HasPermission("Appointments.Appointment.View")]
    [ProducesResponseType(typeof(ApiResponse<AppointmentDetailDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AppointmentDetailDto>>> GetAppointmentById(Guid id, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _appointmentService.GetAppointmentByIdAsync(id, cancellationToken), "Appointment details retrieved.");
    }

    [HttpPost]
    [HasPermission("Appointments.Appointment.Create")]
    [ProducesResponseType(typeof(ApiResponse<AppointmentDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<AppointmentDto>>> CreateAppointment(
        [FromBody] CreateAppointmentRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        var created = await _appointmentService.CreateAppointmentAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetAppointmentById), new { id = created.Id }, created, "Appointment scheduled successfully.");
    }

    [HttpPut("{id:guid}")]
    [HasPermission("Appointments.Appointment.Edit")]
    [ProducesResponseType(typeof(ApiResponse<AppointmentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AppointmentDto>>> UpdateAppointment(
        Guid id,
        [FromBody] UpdateAppointmentRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _updateValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        return SuccessResponse(await _appointmentService.UpdateAppointmentAsync(id, request, cancellationToken), "Appointment updated.");
    }

    [HttpPost("{id:guid}/confirm")]
    [HasPermission("Appointments.Appointment.Confirm")]
    [ProducesResponseType(typeof(ApiResponse<AppointmentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AppointmentDto>>> ConfirmAppointment(
        Guid id,
        [FromBody] AppointmentActionRequest? request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _appointmentService.ConfirmAppointmentAsync(id, request, cancellationToken), "Appointment confirmed.");
    }

    [HttpPost("{id:guid}/arrive")]
    [HasPermission("Appointments.Appointment.Confirm")]
    [ProducesResponseType(typeof(ApiResponse<AppointmentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AppointmentDto>>> MarkArrived(
        Guid id,
        [FromBody] AppointmentActionRequest? request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _appointmentService.MarkArrivedAsync(id, request, cancellationToken), "Patient marked as arrived.");
    }

    [HttpPost("{id:guid}/no-show")]
    [HasPermission("Appointments.Appointment.Confirm")]
    [ProducesResponseType(typeof(ApiResponse<AppointmentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AppointmentDto>>> MarkNoShow(
        Guid id,
        [FromBody] AppointmentActionRequest? request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _appointmentService.MarkNoShowAsync(id, request, cancellationToken), "Appointment marked as No-Show.");
    }

    [HttpPost("{id:guid}/cancel")]
    [HasPermission("Appointments.Appointment.Cancel")]
    [ProducesResponseType(typeof(ApiResponse<AppointmentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AppointmentDto>>> CancelAppointment(
        Guid id,
        [FromBody] CancelAppointmentRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _cancelValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        return SuccessResponse(await _appointmentService.CancelAppointmentAsync(id, request, cancellationToken), "Appointment cancelled.");
    }

    [HttpPost("{id:guid}/reschedule")]
    [HasPermission("Appointments.Appointment.Reschedule")]
    [ProducesResponseType(typeof(ApiResponse<AppointmentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AppointmentDto>>> RescheduleAppointment(
        Guid id,
        [FromBody] RescheduleAppointmentRequest request,
        CancellationToken cancellationToken)
    {
        var val = await _rescheduleValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
            throw new ValidationAppException(val.Errors.Select(e => e.ErrorMessage));

        return SuccessResponse(await _appointmentService.RescheduleAppointmentAsync(id, request, cancellationToken), "Appointment rescheduled cleanly with full history.");
    }
}

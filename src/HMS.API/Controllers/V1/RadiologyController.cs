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
public sealed class RadiologyController : BaseApiController
{
    private readonly IRadiologyService _radiologyService;
    private readonly IValidator<CreateRadiologyServiceRequest> _serviceValidator;
    private readonly IValidator<CreateRadiologyOrderRequest> _orderValidator;
    private readonly IValidator<ScheduleRadiologyOrderRequest> _scheduleValidator;
    private readonly IValidator<UpsertRadiologyReportRequest> _reportValidator;

    public RadiologyController(
        IRadiologyService radiologyService,
        IValidator<CreateRadiologyServiceRequest> serviceValidator,
        IValidator<CreateRadiologyOrderRequest> orderValidator,
        IValidator<ScheduleRadiologyOrderRequest> scheduleValidator,
        IValidator<UpsertRadiologyReportRequest> reportValidator)
    {
        _radiologyService = radiologyService;
        _serviceValidator = serviceValidator;
        _orderValidator = orderValidator;
        _scheduleValidator = scheduleValidator;
        _reportValidator = reportValidator;
    }

    [HttpGet("services")]
    [HasPermission("Radiology.Service.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<RadiologyServiceMasterDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<RadiologyServiceMasterDto>>>> GetServices(
        [FromQuery] Guid? hospitalId,
        [FromQuery] string? modality,
        [FromQuery] bool? isActive,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _radiologyService.GetServicesAsync(hospitalId, modality, isActive, cancellationToken), "Radiology services retrieved.");
    }

    [HttpPost("services")]
    [HasPermission("Radiology.Service.Manage")]
    [ProducesResponseType(typeof(ApiResponse<RadiologyServiceMasterDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<RadiologyServiceMasterDto>>> CreateService(
        [FromBody] CreateRadiologyServiceRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_serviceValidator, request, cancellationToken);
        var created = await _radiologyService.CreateServiceAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetServices), new { hospitalId = created.HospitalId }, created, "Radiology service configured.");
    }

    [HttpGet("orders")]
    [HasPermission("Radiology.Order.View")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<RadiologyOrderDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<RadiologyOrderDto>>>> GetOrders(
        [FromQuery] RadiologyOrderListQuery query,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _radiologyService.GetOrdersAsync(query, cancellationToken), "Radiology orders retrieved.");
    }

    [HttpGet("orders/{id:guid}")]
    [HasPermission("Radiology.Order.View")]
    [ProducesResponseType(typeof(ApiResponse<RadiologyOrderDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<RadiologyOrderDto>>> GetOrderById(Guid id, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _radiologyService.GetOrderByIdAsync(id, cancellationToken), "Radiology order retrieved.");
    }

    [HttpPost("orders")]
    [HasPermission("Radiology.Order.Create")]
    [ProducesResponseType(typeof(ApiResponse<RadiologyOrderDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<RadiologyOrderDto>>> CreateOrder(
        [FromBody] CreateRadiologyOrderRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_orderValidator, request, cancellationToken);
        var created = await _radiologyService.CreateOrderAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetOrderById), new { id = created.Id }, created, "Radiology order created.");
    }

    [HttpPost("orders/{orderId:guid}/schedule")]
    [HasPermission("Radiology.Order.Schedule")]
    [ProducesResponseType(typeof(ApiResponse<RadiologyOrderDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<RadiologyOrderDto>>> ScheduleOrder(
        Guid orderId,
        [FromBody] ScheduleRadiologyOrderRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_scheduleValidator, request, cancellationToken);
        return SuccessResponse(await _radiologyService.ScheduleOrderAsync(orderId, request, cancellationToken), "Radiology study scheduled.");
    }

    [HttpPost("orders/{orderId:guid}/acquire-image")]
    [HasPermission("Radiology.Order.Schedule")]
    [ProducesResponseType(typeof(ApiResponse<RadiologyOrderDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<RadiologyOrderDto>>> MarkImageAcquired(
        Guid orderId,
        [FromBody] AcquireRadiologyStudyRequest? request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _radiologyService.MarkImageAcquiredAsync(orderId, request, cancellationToken), "DICOM study acquisition recorded.");
    }

    [HttpPut("orders/{orderId:guid}/report")]
    [HasPermission("Radiology.Report.Create")]
    [ProducesResponseType(typeof(ApiResponse<RadiologyReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<RadiologyReportDto>>> UpsertReportDraft(
        Guid orderId,
        [FromBody] UpsertRadiologyReportRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_reportValidator, request, cancellationToken);
        return SuccessResponse(await _radiologyService.UpsertReportDraftAsync(orderId, request, cancellationToken), "Radiology report draft saved.");
    }

    [HttpPost("orders/{orderId:guid}/report/verify")]
    [HasPermission("Radiology.Report.Verify")]
    [ProducesResponseType(typeof(ApiResponse<RadiologyReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<RadiologyReportDto>>> VerifyReport(Guid orderId, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _radiologyService.VerifyReportAsync(orderId, cancellationToken), "Radiology report verified.");
    }

    [HttpPost("orders/{orderId:guid}/report/approve")]
    [HasPermission("Radiology.Report.Approve")]
    [ProducesResponseType(typeof(ApiResponse<RadiologyReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<RadiologyReportDto>>> ApproveReport(Guid orderId, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _radiologyService.ApproveReportAsync(orderId, cancellationToken), "Radiology report approved.");
    }
}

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
public sealed class LabController : BaseApiController
{
    private readonly ILabService _labService;
    private readonly IValidator<CreateLabTestMasterRequest> _testValidator;
    private readonly IValidator<CreateLabTestProfileRequest> _profileValidator;
    private readonly IValidator<CreateLabOrderRequest> _orderValidator;
    private readonly IValidator<RejectLabSampleRequest> _rejectValidator;
    private readonly IValidator<EnterLabResultRequest> _resultValidator;

    public LabController(
        ILabService labService,
        IValidator<CreateLabTestMasterRequest> testValidator,
        IValidator<CreateLabTestProfileRequest> profileValidator,
        IValidator<CreateLabOrderRequest> orderValidator,
        IValidator<RejectLabSampleRequest> rejectValidator,
        IValidator<EnterLabResultRequest> resultValidator)
    {
        _labService = labService;
        _testValidator = testValidator;
        _profileValidator = profileValidator;
        _orderValidator = orderValidator;
        _rejectValidator = rejectValidator;
        _resultValidator = resultValidator;
    }

    [HttpGet("tests")]
    [HasPermission("Laboratory.TestMaster.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<LabTestMasterDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<LabTestMasterDto>>>> GetTests(
        [FromQuery] Guid? hospitalId,
        [FromQuery] string? category,
        [FromQuery] bool? isActive,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _labService.GetTestsAsync(hospitalId, category, isActive, cancellationToken), "Lab tests retrieved.");
    }

    [HttpPost("tests")]
    [HasPermission("Laboratory.TestMaster.Manage")]
    [ProducesResponseType(typeof(ApiResponse<LabTestMasterDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<LabTestMasterDto>>> CreateTest(
        [FromBody] CreateLabTestMasterRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_testValidator, request, cancellationToken);
        var created = await _labService.CreateTestAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetTests), new { hospitalId = created.HospitalId }, created, "Lab test configured.");
    }

    [HttpGet("profiles")]
    [HasPermission("Laboratory.TestMaster.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<LabTestProfileDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<LabTestProfileDto>>>> GetProfiles(
        [FromQuery] Guid? hospitalId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _labService.GetProfilesAsync(hospitalId, cancellationToken), "Lab profiles retrieved.");
    }

    [HttpPost("profiles")]
    [HasPermission("Laboratory.TestMaster.Manage")]
    [ProducesResponseType(typeof(ApiResponse<LabTestProfileDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<LabTestProfileDto>>> CreateProfile(
        [FromBody] CreateLabTestProfileRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_profileValidator, request, cancellationToken);
        var created = await _labService.CreateProfileAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetProfiles), new { hospitalId = created.HospitalId }, created, "Lab test profile created.");
    }

    [HttpGet("dashboard")]
    [HasPermission("Laboratory.Order.View")]
    [ProducesResponseType(typeof(ApiResponse<LabDashboardDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<LabDashboardDto>>> GetDashboard(
        [FromQuery] Guid? hospitalId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _labService.GetDashboardAsync(hospitalId, cancellationToken), "Lab dashboard metrics retrieved.");
    }

    [HttpGet("orders")]
    [HasPermission("Laboratory.Order.View")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<LabOrderDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<LabOrderDto>>>> GetOrders(
        [FromQuery] LabOrderListQuery query,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _labService.GetOrdersAsync(query, cancellationToken), "Lab orders retrieved.");
    }

    [HttpGet("orders/{id:guid}")]
    [HasPermission("Laboratory.Order.View")]
    [ProducesResponseType(typeof(ApiResponse<LabOrderDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<LabOrderDto>>> GetOrderById(Guid id, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _labService.GetOrderByIdAsync(id, cancellationToken), "Lab order retrieved.");
    }

    [HttpPost("orders")]
    [HasPermission("Laboratory.Order.Create")]
    [ProducesResponseType(typeof(ApiResponse<LabOrderDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<LabOrderDto>>> CreateOrder(
        [FromBody] CreateLabOrderRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_orderValidator, request, cancellationToken);
        var created = await _labService.CreateOrderAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetOrderById), new { id = created.Id }, created, "Lab order created.");
    }

    [HttpPost("orders/{orderId:guid}/collect-samples")]
    [HasPermission("Laboratory.Sample.Collect")]
    [ProducesResponseType(typeof(ApiResponse<LabOrderDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<LabOrderDto>>> CollectSamples(
        Guid orderId,
        [FromBody] CollectLabSampleRequest? request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _labService.CollectSamplesAsync(orderId, request, cancellationToken), "Lab specimens collected and barcoded.");
    }

    [HttpPost("items/{orderItemId:guid}/reject-sample")]
    [HasPermission("Laboratory.Sample.Collect")]
    [ProducesResponseType(typeof(ApiResponse<LabOrderItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<LabOrderItemDto>>> RejectSample(
        Guid orderItemId,
        [FromBody] RejectLabSampleRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_rejectValidator, request, cancellationToken);
        return SuccessResponse(await _labService.RejectSampleAsync(orderItemId, request, cancellationToken), "Lab specimen rejected.");
    }

    [HttpPost("items/{orderItemId:guid}/enter-result")]
    [HasPermission("Laboratory.Result.Process")]
    [ProducesResponseType(typeof(ApiResponse<LabOrderItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<LabOrderItemDto>>> EnterResult(
        Guid orderItemId,
        [FromBody] EnterLabResultRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_resultValidator, request, cancellationToken);
        return SuccessResponse(await _labService.EnterResultAsync(orderItemId, request, cancellationToken), "Lab test result recorded.");
    }

    [HttpPost("items/{orderItemId:guid}/verify")]
    [HasPermission("Laboratory.Result.Verify")]
    [ProducesResponseType(typeof(ApiResponse<LabOrderItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<LabOrderItemDto>>> VerifyResult(Guid orderItemId, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _labService.VerifyResultAsync(orderItemId, cancellationToken), "Lab test result verified.");
    }

    [HttpPost("items/{orderItemId:guid}/approve")]
    [HasPermission("Laboratory.Result.Approve")]
    [ProducesResponseType(typeof(ApiResponse<LabOrderItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<LabOrderItemDto>>> ApproveResult(Guid orderItemId, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _labService.ApproveResultAsync(orderItemId, cancellationToken), "Lab test report approved and published.");
    }

    [HttpGet("critical-alerts")]
    [HasPermission("Laboratory.Order.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<LabCriticalAlertDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<LabCriticalAlertDto>>>> GetCriticalAlerts(
        [FromQuery] Guid? hospitalId,
        [FromQuery] bool? isAcknowledged,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _labService.GetCriticalAlertsAsync(hospitalId, isAcknowledged, cancellationToken), "Critical lab alerts retrieved.");
    }

    [HttpPost("critical-alerts/{alertId:guid}/acknowledge")]
    [HasPermission("Laboratory.CriticalAlert.Acknowledge")]
    [ProducesResponseType(typeof(ApiResponse<LabCriticalAlertDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<LabCriticalAlertDto>>> AcknowledgeCriticalAlert(
        Guid alertId,
        [FromBody] AcknowledgeCriticalAlertRequest? request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _labService.AcknowledgeCriticalAlertAsync(alertId, request, cancellationToken), "Critical lab alert acknowledged.");
    }

    [HttpGet("patients/{patientId:guid}/history")]
    [HasPermission("Laboratory.Order.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<LabPatientHistoryPointDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<LabPatientHistoryPointDto>>>> GetPatientHistory(
        Guid patientId,
        [FromQuery] Guid? testMasterId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _labService.GetPatientHistoryAsync(patientId, testMasterId, cancellationToken), "Patient historical lab results retrieved.");
    }
}

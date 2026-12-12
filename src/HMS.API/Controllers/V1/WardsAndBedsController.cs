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
[Route("api/v{version:apiVersion}/wards-beds")]
public sealed class WardsAndBedsController : BaseApiController
{
    private readonly IWardAndBedService _wardAndBedService;
    private readonly IValidator<CreateWardRequest> _createWardValidator;
    private readonly IValidator<CreateRoomRequest> _createRoomValidator;
    private readonly IValidator<CreateBedRequest> _createBedValidator;

    public WardsAndBedsController(
        IWardAndBedService wardAndBedService,
        IValidator<CreateWardRequest> createWardValidator,
        IValidator<CreateRoomRequest> createRoomValidator,
        IValidator<CreateBedRequest> createBedValidator)
    {
        _wardAndBedService = wardAndBedService;
        _createWardValidator = createWardValidator;
        _createRoomValidator = createRoomValidator;
        _createBedValidator = createBedValidator;
    }

    [HttpGet("wards")]
    [HasPermission("Wards.Ward.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<WardDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<WardDto>>>> GetWards([FromQuery] WardListQuery query, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _wardAndBedService.GetWardsAsync(query, cancellationToken), "Wards retrieved.");
    }

    [HttpPost("wards")]
    [HasPermission("Wards.Ward.Manage")]
    [ProducesResponseType(typeof(ApiResponse<WardDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<WardDto>>> CreateWard([FromBody] CreateWardRequest request, CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_createWardValidator, request, cancellationToken);
        var created = await _wardAndBedService.CreateWardAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetWards), new { hospitalId = created.HospitalId }, created, "Ward created.");
    }

    [HttpGet("rooms")]
    [HasPermission("Wards.Ward.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<RoomDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<RoomDto>>>> GetRooms(
        [FromQuery] Guid hospitalId,
        [FromQuery] Guid? wardId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _wardAndBedService.GetRoomsAsync(hospitalId, wardId, cancellationToken), "Rooms retrieved.");
    }

    [HttpPost("rooms")]
    [HasPermission("Wards.Ward.Manage")]
    [ProducesResponseType(typeof(ApiResponse<RoomDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<RoomDto>>> CreateRoom([FromBody] CreateRoomRequest request, CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_createRoomValidator, request, cancellationToken);
        var created = await _wardAndBedService.CreateRoomAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetRooms), new { hospitalId = created.HospitalId, wardId = created.WardId }, created, "Room created.");
    }

    [HttpGet("beds")]
    [HasPermission("Beds.Bed.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<BedDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<BedDto>>>> GetBeds([FromQuery] BedListQuery query, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _wardAndBedService.GetBedsAsync(query, cancellationToken), "Beds retrieved.");
    }

    [HttpPost("beds")]
    [HasPermission("Beds.Bed.Manage")]
    [ProducesResponseType(typeof(ApiResponse<BedDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<BedDto>>> CreateBed([FromBody] CreateBedRequest request, CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_createBedValidator, request, cancellationToken);
        var created = await _wardAndBedService.CreateBedAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetBeds), new { hospitalId = created.HospitalId, wardId = created.WardId }, created, "Bed created.");
    }

    [HttpPut("beds/{bedId:guid}/status")]
    [HasPermission("Beds.Bed.Manage")]
    [ProducesResponseType(typeof(ApiResponse<BedDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<BedDto>>> UpdateBedStatus(
        Guid bedId,
        [FromBody] UpdateBedStatusRequest request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _wardAndBedService.UpdateBedStatusAsync(bedId, request, cancellationToken), "Bed status updated.");
    }
}

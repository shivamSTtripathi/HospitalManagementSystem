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
public sealed class BloodBankController : BaseApiController
{
    private readonly IBloodBankService _bloodBankService;
    private readonly IValidator<CreateBloodDonorRequest> _donorValidator;
    private readonly IValidator<CollectBloodBagRequest> _bagValidator;
    private readonly IValidator<IssueBloodBagRequest> _issueValidator;

    public BloodBankController(
        IBloodBankService bloodBankService,
        IValidator<CreateBloodDonorRequest> donorValidator,
        IValidator<CollectBloodBagRequest> bagValidator,
        IValidator<IssueBloodBagRequest> issueValidator)
    {
        _bloodBankService = bloodBankService;
        _donorValidator = donorValidator;
        _bagValidator = bagValidator;
        _issueValidator = issueValidator;
    }

    [HttpGet("donors")]
    [HasPermission("BloodBank.Inventory.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<BloodDonorDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<BloodDonorDto>>>> GetDonors(
        [FromQuery] Guid? hospitalId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _bloodBankService.GetDonorsAsync(hospitalId, cancellationToken), "Blood donors retrieved.");
    }

    [HttpPost("donors")]
    [HasPermission("BloodBank.Donor.Manage")]
    [ProducesResponseType(typeof(ApiResponse<BloodDonorDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<BloodDonorDto>>> RegisterDonor(
        [FromBody] CreateBloodDonorRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_donorValidator, request, cancellationToken);
        var created = await _bloodBankService.RegisterDonorAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetDonors), new { hospitalId = created.HospitalId }, created, "Blood donor registered.");
    }

    [HttpGet("bags")]
    [HasPermission("BloodBank.Inventory.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<BloodBagDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<BloodBagDto>>>> GetBags(
        [FromQuery] Guid? hospitalId,
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _bloodBankService.GetBagsAsync(hospitalId, branchId, cancellationToken), "Blood bags retrieved.");
    }

    [HttpPost("bags")]
    [HasPermission("BloodBank.Donor.Manage")]
    [ProducesResponseType(typeof(ApiResponse<BloodBagDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<BloodBagDto>>> CollectBag(
        [FromBody] CollectBloodBagRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_bagValidator, request, cancellationToken);
        var created = await _bloodBankService.CollectBagAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetBags), new { hospitalId = created.HospitalId, branchId = created.BranchId }, created, "Blood bag collected into quarantine.");
    }

    [HttpPost("bags/{id:guid}/screen")]
    [HasPermission("BloodBank.Donor.Manage")]
    [ProducesResponseType(typeof(ApiResponse<BloodBagDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<BloodBagDto>>> ScreenBag(
        Guid id,
        [FromBody] ScreenBloodBagRequest request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _bloodBankService.ScreenBagAsync(id, request, cancellationToken), "Blood bag screening status updated.");
    }

    [HttpGet("transfusions")]
    [HasPermission("BloodBank.Inventory.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<BloodTransfusionDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<BloodTransfusionDto>>>> GetTransfusions(
        [FromQuery] Guid? hospitalId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _bloodBankService.GetTransfusionsAsync(hospitalId, cancellationToken), "Blood transfusions retrieved.");
    }

    [HttpPost("transfusions/issue")]
    [HasPermission("BloodBank.Bag.Issue")]
    [ProducesResponseType(typeof(ApiResponse<BloodTransfusionDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<BloodTransfusionDto>>> IssueBag(
        [FromBody] IssueBloodBagRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_issueValidator, request, cancellationToken);
        var created = await _bloodBankService.IssueBagAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetTransfusions), new { hospitalId = request.HospitalId }, created, "Blood bag issued for transfusion.");
    }
}

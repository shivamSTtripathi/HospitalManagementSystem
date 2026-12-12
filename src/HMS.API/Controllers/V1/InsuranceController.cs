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
public sealed class InsuranceController : BaseApiController
{
    private readonly IInsuranceService _insuranceService;
    private readonly IValidator<CreateInsuranceProviderRequest> _providerValidator;
    private readonly IValidator<CreatePatientInsurancePolicyRequest> _policyValidator;
    private readonly IValidator<CreateInsuranceClaimRequest> _claimValidator;

    public InsuranceController(
        IInsuranceService insuranceService,
        IValidator<CreateInsuranceProviderRequest> providerValidator,
        IValidator<CreatePatientInsurancePolicyRequest> policyValidator,
        IValidator<CreateInsuranceClaimRequest> claimValidator)
    {
        _insuranceService = insuranceService;
        _providerValidator = providerValidator;
        _policyValidator = policyValidator;
        _claimValidator = claimValidator;
    }

    [HttpGet("providers")]
    [HasPermission("Insurance.Claim.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<InsuranceProviderDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<InsuranceProviderDto>>>> GetProviders(
        [FromQuery] Guid? hospitalId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _insuranceService.GetProvidersAsync(hospitalId, cancellationToken), "Insurance providers retrieved.");
    }

    [HttpPost("providers")]
    [HasPermission("Insurance.Provider.Manage")]
    [ProducesResponseType(typeof(ApiResponse<InsuranceProviderDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<InsuranceProviderDto>>> CreateProvider(
        [FromBody] CreateInsuranceProviderRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_providerValidator, request, cancellationToken);
        var created = await _insuranceService.CreateProviderAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetProviders), new { hospitalId = created.HospitalId }, created, "Insurance provider registered.");
    }

    [HttpGet("policies")]
    [HasPermission("Insurance.Claim.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PatientInsurancePolicyDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PatientInsurancePolicyDto>>>> GetPolicies(
        [FromQuery] Guid? hospitalId,
        [FromQuery] Guid? patientId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _insuranceService.GetPatientPoliciesAsync(hospitalId, patientId, cancellationToken), "Patient policies retrieved.");
    }

    [HttpPost("policies")]
    [HasPermission("Insurance.Provider.Manage")]
    [ProducesResponseType(typeof(ApiResponse<PatientInsurancePolicyDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<PatientInsurancePolicyDto>>> CreatePolicy(
        [FromBody] CreatePatientInsurancePolicyRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_policyValidator, request, cancellationToken);
        var created = await _insuranceService.CreatePatientPolicyAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetPolicies), new { hospitalId = created.HospitalId, patientId = created.PatientId }, created, "Patient insurance policy enrolled.");
    }

    [HttpPost("policies/{policyId:guid}/verify")]
    [HasPermission("Insurance.Provider.Manage")]
    [ProducesResponseType(typeof(ApiResponse<PatientInsurancePolicyDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PatientInsurancePolicyDto>>> VerifyPolicy(Guid policyId, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _insuranceService.VerifyPatientPolicyAsync(policyId, cancellationToken), "Patient insurance policy verified.");
    }

    [HttpGet("claims")]
    [HasPermission("Insurance.Claim.View")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<InsuranceClaimDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<InsuranceClaimDto>>>> GetClaims(
        [FromQuery] InsuranceClaimListQuery query,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _insuranceService.GetClaimsAsync(query, cancellationToken), "Insurance claims retrieved.");
    }

    [HttpGet("claims/{id:guid}")]
    [HasPermission("Insurance.Claim.View")]
    [ProducesResponseType(typeof(ApiResponse<InsuranceClaimDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<InsuranceClaimDto>>> GetClaimById(Guid id, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _insuranceService.GetClaimByIdAsync(id, cancellationToken), "Insurance claim retrieved.");
    }

    [HttpPost("claims")]
    [HasPermission("Insurance.Claim.Create")]
    [ProducesResponseType(typeof(ApiResponse<InsuranceClaimDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<InsuranceClaimDto>>> CreateClaimOrPreAuth(
        [FromBody] CreateInsuranceClaimRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_claimValidator, request, cancellationToken);
        var created = await _insuranceService.CreateClaimOrPreAuthAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetClaimById), new { id = created.Id }, created, "Insurance claim/pre-authorization initiated.");
    }

    [HttpPost("claims/{id:guid}/pre-auth/approve")]
    [HasPermission("Insurance.Claim.Approve")]
    [ProducesResponseType(typeof(ApiResponse<InsuranceClaimDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<InsuranceClaimDto>>> ApprovePreAuth(
        Guid id,
        [FromBody] ApprovePreAuthRequest request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _insuranceService.ApprovePreAuthAsync(id, request, cancellationToken), "Pre-authorization approved.");
    }

    [HttpPost("claims/{id:guid}/submit")]
    [HasPermission("Insurance.Claim.Create")]
    [ProducesResponseType(typeof(ApiResponse<InsuranceClaimDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<InsuranceClaimDto>>> SubmitClaim(Guid id, CancellationToken cancellationToken)
    {
        return SuccessResponse(await _insuranceService.SubmitClaimAsync(id, cancellationToken), "Claim submitted to payer.");
    }

    [HttpPost("claims/{id:guid}/query")]
    [HasPermission("Insurance.Claim.Reject")]
    [ProducesResponseType(typeof(ApiResponse<InsuranceClaimDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<InsuranceClaimDto>>> RaiseQuery(
        Guid id,
        [FromBody] RaiseClaimQueryRequest request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _insuranceService.RaiseQueryAsync(id, request, cancellationToken), "Query raised on claim.");
    }

    [HttpPost("claims/{id:guid}/approve")]
    [HasPermission("Insurance.Claim.Approve")]
    [ProducesResponseType(typeof(ApiResponse<InsuranceClaimDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<InsuranceClaimDto>>> ApproveClaim(
        Guid id,
        [FromBody] ApproveInsuranceClaimRequest request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _insuranceService.ApproveClaimAsync(id, request, cancellationToken), "Insurance claim approved.");
    }

    [HttpPost("claims/{id:guid}/reject")]
    [HasPermission("Insurance.Claim.Reject")]
    [ProducesResponseType(typeof(ApiResponse<InsuranceClaimDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<InsuranceClaimDto>>> RejectClaim(
        Guid id,
        [FromBody] RejectInsuranceClaimRequest request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _insuranceService.RejectClaimAsync(id, request, cancellationToken), "Insurance claim rejected.");
    }

    [HttpPost("claims/{id:guid}/settle")]
    [HasPermission("Insurance.Claim.Approve")]
    [ProducesResponseType(typeof(ApiResponse<InsuranceClaimDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<InsuranceClaimDto>>> SettleClaim(
        Guid id,
        [FromBody] SettleInsuranceClaimRequest request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _insuranceService.SettleClaimAsync(id, request, cancellationToken), "Insurance claim settled and posted to general ledger.");
    }
}

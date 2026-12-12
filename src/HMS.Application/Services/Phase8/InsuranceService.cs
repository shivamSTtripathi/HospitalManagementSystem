using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.Billing;
using HMS.Domain.Entities.Insurance;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase8;

public sealed class InsuranceService : IInsuranceService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly INumberSequenceService _sequenceService;
    private readonly ITransactionExecutor _txExecutor;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTime;

    public InsuranceService(
        IApplicationDbContext dbContext,
        ICurrentUserService currentUser,
        ITenantScopeService tenantScope,
        INumberSequenceService sequenceService,
        ITransactionExecutor txExecutor,
        IAuditService auditService,
        IDateTimeProvider dateTime)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _tenantScope = tenantScope;
        _sequenceService = sequenceService;
        _txExecutor = txExecutor;
        _auditService = auditService;
        _dateTime = dateTime;
    }

    public async Task<IReadOnlyList<InsuranceProviderDto>> GetProvidersAsync(Guid? hospitalId, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.InsuranceProviders.AsNoTracking().AsQueryable();
        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(p => allowed.Contains(p.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListInsuranceProviders", cancellationToken);
            q = q.Where(p => p.HospitalId == hospitalId.Value);
        }

        return await q.OrderBy(p => p.Name)
            .Select(p => new InsuranceProviderDto
            {
                Id = p.Id,
                HospitalId = p.HospitalId,
                Code = p.Code,
                Name = p.Name,
                ProviderType = p.ProviderType,
                ContactPerson = p.ContactPerson,
                Phone = p.Phone,
                Email = p.Email,
                PolicyTerms = p.PolicyTerms,
                IsActive = p.IsActive
            }).ToListAsync(cancellationToken);
    }

    public async Task<InsuranceProviderDto> CreateProviderAsync(CreateInsuranceProviderRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateInsuranceProvider", cancellationToken);
        var code = request.Code.Trim().ToUpperInvariant();

        if (await _dbContext.InsuranceProviders.AnyAsync(p => p.HospitalId == request.HospitalId && p.Code == code, cancellationToken))
            throw new ConflictException($"Insurance provider '{code}' already exists in this hospital.", "DUPLICATE_INSURANCE_PROVIDER");

        var entity = new InsuranceProvider
        {
            HospitalId = request.HospitalId,
            Code = code,
            Name = request.Name.Trim(),
            ProviderType = request.ProviderType.Trim(),
            ContactPerson = request.ContactPerson?.Trim(),
            Phone = request.Phone?.Trim(),
            Email = request.Email?.Trim(),
            PolicyTerms = request.PolicyTerms?.Trim(),
            IsActive = true
        };

        _dbContext.InsuranceProviders.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "INSURANCE", "INSURANCE_PROVIDER_CREATED", "InsuranceProvider", entity.Id.ToString(),
            $"Registered insurance provider {entity.Code} ({entity.Name})",
            AuditActionStatus.Success, hospitalId: request.HospitalId, cancellationToken: cancellationToken);

        return new InsuranceProviderDto
        {
            Id = entity.Id,
            HospitalId = entity.HospitalId,
            Code = entity.Code,
            Name = entity.Name,
            ProviderType = entity.ProviderType,
            ContactPerson = entity.ContactPerson,
            Phone = entity.Phone,
            Email = entity.Email,
            PolicyTerms = entity.PolicyTerms,
            IsActive = entity.IsActive
        };
    }

    public async Task<IReadOnlyList<PatientInsurancePolicyDto>> GetPatientPoliciesAsync(
        Guid? hospitalId,
        Guid? patientId,
        CancellationToken cancellationToken = default)
    {
        var q = _dbContext.PatientInsurancePolicies.AsNoTracking()
            .Include(p => p.Patient)
            .Include(p => p.InsuranceProvider)
            .AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(p => allowed.Contains(p.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListPatientInsurancePolicies", cancellationToken);
            q = q.Where(p => p.HospitalId == hospitalId.Value);
        }

        if (patientId.HasValue) q = q.Where(p => p.PatientId == patientId.Value);

        var rows = await q.OrderByDescending(p => p.ValidTo).ToListAsync(cancellationToken);
        return rows.Select(MapPolicyDto).ToList();
    }

    public async Task<PatientInsurancePolicyDto> CreatePatientPolicyAsync(
        CreatePatientInsurancePolicyRequest request,
        CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreatePatientInsurancePolicy", cancellationToken);

        var patientOk = await _dbContext.Patients.AnyAsync(p => p.Id == request.PatientId && p.HospitalId == request.HospitalId && p.IsActive, cancellationToken);
        if (!patientOk) throw new ValidationAppException(["Patient not found or inactive."]);

        var providerOk = await _dbContext.InsuranceProviders.AnyAsync(p => p.Id == request.InsuranceProviderId && p.HospitalId == request.HospitalId && p.IsActive, cancellationToken);
        if (!providerOk) throw new ValidationAppException(["Insurance provider not found or inactive."]);

        var policyNo = request.PolicyNumber.Trim().ToUpperInvariant();
        if (await _dbContext.PatientInsurancePolicies.AnyAsync(p => p.HospitalId == request.HospitalId && p.PatientId == request.PatientId && p.PolicyNumber == policyNo, cancellationToken))
            throw new ConflictException($"Policy number '{policyNo}' is already registered for this patient.", "DUPLICATE_POLICY_NUMBER");

        var policy = new PatientInsurancePolicy
        {
            HospitalId = request.HospitalId,
            PatientId = request.PatientId,
            InsuranceProviderId = request.InsuranceProviderId,
            PolicyNumber = policyNo,
            GroupNumber = request.GroupNumber?.Trim(),
            MemberId = request.MemberId?.Trim(),
            CoverageLimit = request.CoverageLimit,
            CopayPercentage = request.CopayPercentage,
            ValidFrom = request.ValidFrom,
            ValidTo = request.ValidTo,
            IsVerified = false,
            IsActive = true
        };

        _dbContext.PatientInsurancePolicies.Add(policy);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return (await GetPatientPoliciesAsync(request.HospitalId, request.PatientId, cancellationToken)).First(p => p.Id == policy.Id);
    }

    public async Task<PatientInsurancePolicyDto> VerifyPatientPolicyAsync(Guid policyId, CancellationToken cancellationToken = default)
    {
        var policy = await _dbContext.PatientInsurancePolicies.FirstOrDefaultAsync(p => p.Id == policyId, cancellationToken)
            ?? throw new NotFoundException("PatientInsurancePolicy", policyId);

        await _tenantScope.EnsureHospitalAccessAsync(policy.HospitalId, "VerifyPatientInsurancePolicy", cancellationToken);

        var today = DateOnly.FromDateTime(_dateTime.UtcNow);
        if (policy.ValidTo < today)
            throw new ConflictException($"Policy '{policy.PolicyNumber}' expired on {policy.ValidTo:yyyy-MM-dd}.", "INSURANCE_POLICY_EXPIRED");

        policy.IsVerified = true;
        policy.VerifiedAtUtc = _dateTime.UtcNow;
        policy.VerifiedBy = _currentUser.UserName ?? _currentUser.UserId;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "INSURANCE", "INSURANCE_POLICY_VERIFIED", "PatientInsurancePolicy", policy.Id.ToString(),
            $"Verified policy {policy.PolicyNumber}",
            AuditActionStatus.Success, hospitalId: policy.HospitalId, cancellationToken: cancellationToken);

        return (await GetPatientPoliciesAsync(policy.HospitalId, policy.PatientId, cancellationToken)).First(p => p.Id == policy.Id);
    }

    public async Task<PagedResult<InsuranceClaimDto>> GetClaimsAsync(InsuranceClaimListQuery query, CancellationToken cancellationToken = default)
    {
        var q = BaseClaimQuery();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(c => allowed.Contains(c.HospitalId));
        }

        if (query.HospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(query.HospitalId.Value, "ListInsuranceClaims", cancellationToken);
            q = q.Where(c => c.HospitalId == query.HospitalId.Value);
        }
        if (query.BranchId.HasValue) q = q.Where(c => c.BranchId == query.BranchId.Value);
        if (query.PatientId.HasValue) q = q.Where(c => c.PatientId == query.PatientId.Value);
        if (query.Status.HasValue) q = q.Where(c => c.Status == query.Status.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(c => c.ClaimNumber.Contains(s) || c.Patient.FullName.Contains(s) || c.PatientInsurancePolicy.PolicyNumber.Contains(s));
        }

        var total = await q.CountAsync(cancellationToken);
        var rows = await q
            .OrderByDescending(c => c.SubmittedAtUtc)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<InsuranceClaimDto>
        {
            Items = rows.Select(MapClaimDto).ToList(),
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<InsuranceClaimDto> GetClaimByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var claim = await BaseClaimQuery().FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new NotFoundException("InsuranceClaim", id);

        await _tenantScope.EnsureHospitalAccessAsync(claim.HospitalId, "ViewInsuranceClaim", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(claim.HospitalId, claim.BranchId, "ViewInsuranceClaim", cancellationToken);
        return MapClaimDto(claim);
    }

    public async Task<InsuranceClaimDto> CreateClaimOrPreAuthAsync(CreateInsuranceClaimRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateInsuranceClaim", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "CreateInsuranceClaim", cancellationToken);

        var now = _dateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);

        var claimId = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var hospital = await _dbContext.Hospitals.AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == request.HospitalId && h.IsActive, ct)
                ?? throw new ValidationAppException(["Hospital not found or inactive."]);

            var branchOk = await _dbContext.HospitalBranches.AnyAsync(b => b.Id == request.BranchId && b.HospitalId == request.HospitalId && b.IsActive, ct);
            if (!branchOk) throw new ValidationAppException(["Branch not found or inactive."]);

            var policy = await _dbContext.PatientInsurancePolicies.AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == request.PatientInsurancePolicyId && p.HospitalId == request.HospitalId && p.PatientId == request.PatientId && p.IsActive, ct)
                ?? throw new ValidationAppException(["Patient insurance policy not found for this patient."]);

            if (!policy.IsVerified)
                throw new ConflictException($"Insurance policy '{policy.PolicyNumber}' must be verified before initiating pre-auth or claims.", "POLICY_NOT_VERIFIED");

            if (policy.ValidTo < today)
                throw new ConflictException($"Insurance policy '{policy.PolicyNumber}' expired on {policy.ValidTo:yyyy-MM-dd}.", "INSURANCE_POLICY_EXPIRED");

            if (request.RequestedAmount > policy.CoverageLimit)
                throw new ConflictException($"Requested amount ({request.RequestedAmount:N2}) exceeds policy coverage limit ({policy.CoverageLimit:N2}).", "EXCEEDS_COVERAGE_LIMIT");

            if (request.InvoiceId.HasValue)
            {
                var invOk = await _dbContext.Invoices.AnyAsync(i => i.Id == request.InvoiceId.Value && i.HospitalId == request.HospitalId && i.PatientId == request.PatientId, ct);
                if (!invOk) throw new ValidationAppException(["Linked invoice not found for this patient."]);
            }

            var dateScope = now.ToString("yyyyMMdd");
            var claimNumber = await _sequenceService.NextFormattedNumberAsync(
                request.HospitalId, "INS_CLAIM_NO", $"{hospital.Code}-CLM-{dateScope}", dateScope, padWidth: 5, ct);

            var claim = new InsuranceClaim
            {
                HospitalId = request.HospitalId,
                BranchId = request.BranchId,
                ClaimNumber = claimNumber,
                PatientId = request.PatientId,
                PatientInsurancePolicyId = request.PatientInsurancePolicyId,
                InvoiceId = request.InvoiceId,
                AdmissionId = request.AdmissionId,
                Status = request.DirectClaimWithoutPreAuth ? InsuranceClaimStatus.ClaimSubmitted : InsuranceClaimStatus.PreAuthRequested,
                RequestedAmount = Math.Round(request.RequestedAmount, 2),
                SubmittedAtUtc = now,
                Notes = request.Notes?.Trim()
            };

            _dbContext.InsuranceClaims.Add(claim);
            await _dbContext.SaveChangesAsync(ct);
            return claim.Id;
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "INSURANCE", "INSURANCE_CLAIM_CREATED", "InsuranceClaim", claimId.ToString(),
            $"Created insurance {(request.DirectClaimWithoutPreAuth ? "claim" : "pre-authorization")} for {request.RequestedAmount:N2}",
            AuditActionStatus.Success, hospitalId: request.HospitalId, branchId: request.BranchId, cancellationToken: cancellationToken);

        return await GetClaimByIdAsync(claimId, cancellationToken);
    }

    public async Task<InsuranceClaimDto> ApprovePreAuthAsync(Guid claimId, ApprovePreAuthRequest request, CancellationToken cancellationToken = default)
    {
        var claim = await _dbContext.InsuranceClaims.FirstOrDefaultAsync(c => c.Id == claimId, cancellationToken)
            ?? throw new NotFoundException("InsuranceClaim", claimId);

        await _tenantScope.EnsureHospitalAccessAsync(claim.HospitalId, "ApprovePreAuth", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(claim.HospitalId, claim.BranchId, "ApprovePreAuth", cancellationToken);

        if (claim.Status != InsuranceClaimStatus.PreAuthRequested)
            throw new ConflictException($"Claim '{claim.ClaimNumber}' is not in PreAuthRequested status (current: {claim.Status}).");

        if (request.ApprovedAmount <= 0m || request.ApprovedAmount > claim.RequestedAmount)
            throw new ValidationAppException([$"Approved pre-auth amount must be between 0.01 and {claim.RequestedAmount:N2}."]);

        claim.Status = InsuranceClaimStatus.PreAuthApproved;
        claim.PreAuthCode = request.PreAuthCode.Trim().ToUpperInvariant();
        claim.ApprovedAmount = Math.Round(request.ApprovedAmount, 2);
        claim.ApprovedAtUtc = _dateTime.UtcNow;
        claim.ApprovedBy = _currentUser.UserName ?? _currentUser.UserId;
        if (!string.IsNullOrWhiteSpace(request.Notes)) claim.Notes = request.Notes.Trim();

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "INSURANCE", "INSURANCE_PREAUTH_APPROVED", "InsuranceClaim", claim.Id.ToString(),
            $"Approved pre-auth {claim.ClaimNumber} (Code: {claim.PreAuthCode}, Amount: {claim.ApprovedAmount:N2})",
            AuditActionStatus.Success, hospitalId: claim.HospitalId, branchId: claim.BranchId, cancellationToken: cancellationToken);

        return await GetClaimByIdAsync(claimId, cancellationToken);
    }

    public async Task<InsuranceClaimDto> SubmitClaimAsync(Guid claimId, CancellationToken cancellationToken = default)
    {
        var claim = await _dbContext.InsuranceClaims.FirstOrDefaultAsync(c => c.Id == claimId, cancellationToken)
            ?? throw new NotFoundException("InsuranceClaim", claimId);

        await _tenantScope.EnsureHospitalAccessAsync(claim.HospitalId, "SubmitInsuranceClaim", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(claim.HospitalId, claim.BranchId, "SubmitInsuranceClaim", cancellationToken);

        if (claim.Status is not InsuranceClaimStatus.PreAuthApproved and not InsuranceClaimStatus.QueryRaised)
            throw new ConflictException($"Claim '{claim.ClaimNumber}' cannot be submitted from status {claim.Status}.");

        claim.Status = InsuranceClaimStatus.ClaimSubmitted;
        claim.SubmittedAtUtc = _dateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetClaimByIdAsync(claimId, cancellationToken);
    }

    public async Task<InsuranceClaimDto> RaiseQueryAsync(Guid claimId, RaiseClaimQueryRequest request, CancellationToken cancellationToken = default)
    {
        var claim = await _dbContext.InsuranceClaims.FirstOrDefaultAsync(c => c.Id == claimId, cancellationToken)
            ?? throw new NotFoundException("InsuranceClaim", claimId);

        await _tenantScope.EnsureHospitalAccessAsync(claim.HospitalId, "RaiseClaimQuery", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(claim.HospitalId, claim.BranchId, "RaiseClaimQuery", cancellationToken);

        if (claim.Status != InsuranceClaimStatus.ClaimSubmitted)
            throw new ConflictException($"Queries can only be raised on ClaimSubmitted records (current: {claim.Status}).");

        claim.Status = InsuranceClaimStatus.QueryRaised;
        claim.QueryNotes = request.QueryNotes.Trim();
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetClaimByIdAsync(claimId, cancellationToken);
    }

    public async Task<InsuranceClaimDto> ApproveClaimAsync(Guid claimId, ApproveInsuranceClaimRequest request, CancellationToken cancellationToken = default)
    {
        var claim = await _dbContext.InsuranceClaims.FirstOrDefaultAsync(c => c.Id == claimId, cancellationToken)
            ?? throw new NotFoundException("InsuranceClaim", claimId);

        await _tenantScope.EnsureHospitalAccessAsync(claim.HospitalId, "ApproveInsuranceClaim", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(claim.HospitalId, claim.BranchId, "ApproveInsuranceClaim", cancellationToken);

        if (claim.Status is not InsuranceClaimStatus.ClaimSubmitted and not InsuranceClaimStatus.PreAuthApproved and not InsuranceClaimStatus.QueryRaised)
            throw new ConflictException($"Claim '{claim.ClaimNumber}' cannot be approved from status {claim.Status}.");

        if (request.ApprovedAmount <= 0m || request.ApprovedAmount > claim.RequestedAmount)
            throw new ValidationAppException([$"Approved claim amount must be between 0.01 and {claim.RequestedAmount:N2}."]);

        claim.Status = InsuranceClaimStatus.Approved;
        claim.ApprovedAmount = Math.Round(request.ApprovedAmount, 2);
        claim.ApprovedAtUtc = _dateTime.UtcNow;
        claim.ApprovedBy = _currentUser.UserName ?? _currentUser.UserId;
        if (!string.IsNullOrWhiteSpace(request.Notes)) claim.Notes = request.Notes.Trim();

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "INSURANCE", "INSURANCE_CLAIM_APPROVED", "InsuranceClaim", claim.Id.ToString(),
            $"Approved claim {claim.ClaimNumber} for {claim.ApprovedAmount:N2}",
            AuditActionStatus.Success, hospitalId: claim.HospitalId, branchId: claim.BranchId, cancellationToken: cancellationToken);

        return await GetClaimByIdAsync(claimId, cancellationToken);
    }

    public async Task<InsuranceClaimDto> RejectClaimAsync(Guid claimId, RejectInsuranceClaimRequest request, CancellationToken cancellationToken = default)
    {
        var claim = await _dbContext.InsuranceClaims.FirstOrDefaultAsync(c => c.Id == claimId, cancellationToken)
            ?? throw new NotFoundException("InsuranceClaim", claimId);

        await _tenantScope.EnsureHospitalAccessAsync(claim.HospitalId, "RejectInsuranceClaim", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(claim.HospitalId, claim.BranchId, "RejectInsuranceClaim", cancellationToken);

        if (claim.Status is InsuranceClaimStatus.Settled or InsuranceClaimStatus.Rejected)
            throw new ConflictException($"Claim '{claim.ClaimNumber}' is already finalized ({claim.Status}).");

        claim.Status = claim.Status == InsuranceClaimStatus.PreAuthRequested
            ? InsuranceClaimStatus.PreAuthRejected
            : InsuranceClaimStatus.Rejected;
        claim.DenialReason = request.DenialReason.Trim();
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "INSURANCE", "INSURANCE_CLAIM_REJECTED", "InsuranceClaim", claim.Id.ToString(),
            $"Rejected claim {claim.ClaimNumber}: {claim.DenialReason}",
            AuditActionStatus.Success, hospitalId: claim.HospitalId, branchId: claim.BranchId, cancellationToken: cancellationToken);

        return await GetClaimByIdAsync(claimId, cancellationToken);
    }

    public async Task<InsuranceClaimDto> SettleClaimAsync(Guid claimId, SettleInsuranceClaimRequest request, CancellationToken cancellationToken = default)
    {
        var preview = await _dbContext.InsuranceClaims.AsNoTracking().FirstOrDefaultAsync(c => c.Id == claimId, cancellationToken)
            ?? throw new NotFoundException("InsuranceClaim", claimId);

        await _tenantScope.EnsureHospitalAccessAsync(preview.HospitalId, "SettleInsuranceClaim", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(preview.HospitalId, preview.BranchId, "SettleInsuranceClaim", cancellationToken);

        var now = _dateTime.UtcNow;
        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
        var amt = Math.Round(request.SettledAmount, 2);

        await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var claim = await _dbContext.InsuranceClaims
                .Include(c => c.Hospital)
                .FirstOrDefaultAsync(c => c.Id == claimId, ct)
                ?? throw new NotFoundException("InsuranceClaim", claimId);

            if (claim.Status != InsuranceClaimStatus.Approved)
                throw new ConflictException($"Claim '{claim.ClaimNumber}' must be Approved before settlement (current: {claim.Status}).", "CLAIM_NOT_APPROVED");

            if (amt <= 0m || amt > claim.ApprovedAmount)
                throw new ConflictException($"Settled amount ({amt:N2}) cannot exceed approved amount ({claim.ApprovedAmount:N2}).");

            claim.Status = InsuranceClaimStatus.Settled;
            claim.SettledAmount = amt;
            claim.SettledAtUtc = now;
            if (!string.IsNullOrWhiteSpace(request.Notes)) claim.Notes = request.Notes.Trim();

            var creditAccount = "4000";
            var ledgerRef = claim.ClaimNumber;

            if (claim.InvoiceId.HasValue)
            {
                var invoice = await _dbContext.Invoices.FirstOrDefaultAsync(i => i.Id == claim.InvoiceId.Value, ct);
                if (invoice != null && invoice.Status != InvoiceStatus.Cancelled)
                {
                    var applyAmt = Math.Min(amt, invoice.BalanceDue);
                    if (applyAmt > 0m)
                    {
                        var dateScope = now.ToString("yyyyMMdd");
                        var recNo = await _sequenceService.NextFormattedNumberAsync(
                            claim.HospitalId, "BILL_RECEIPT_NO", $"{claim.Hospital.Code}-RCP-{dateScope}", dateScope, padWidth: 5, ct);

                        _dbContext.PaymentTransactions.Add(new PaymentTransaction
                        {
                            HospitalId = claim.HospitalId,
                            BranchId = claim.BranchId,
                            InvoiceId = invoice.Id,
                            PatientId = claim.PatientId,
                            ReceiptNumber = recNo,
                            TransactionType = PaymentTransactionType.Payment,
                            PaymentMethod = PaymentMethod.Insurance,
                            Amount = applyAmt,
                            TransactionDateUtc = now,
                            ReferenceNumber = request.ReferenceNumber?.Trim() ?? claim.ClaimNumber,
                            Notes = $"Insurance settlement for {claim.ClaimNumber}",
                            ProcessedBy = actor,
                            ApprovedBy = actor
                        });

                        invoice.PaidAmount += applyAmt;
                        invoice.BalanceDue = Math.Max(0m, invoice.TotalAmount - invoice.PaidAmount);
                        invoice.Status = invoice.BalanceDue == 0m ? InvoiceStatus.Paid : InvoiceStatus.PartiallyPaid;
                        creditAccount = "1100";
                        ledgerRef = recNo;
                    }
                }
            }

            await AccountingLedgerHelper.PostBalancedEntryAsync(
                _dbContext, _sequenceService,
                claim.HospitalId, claim.BranchId,
                "InsuranceSettlement", claim.Id, ledgerRef,
                $"Insurance claim {claim.ClaimNumber} settlement ({amt:N2})",
                [
                    ("1010", amt, 0m, $"TPA Settlement Bank Receipt - {claim.ClaimNumber}"),
                    (creditAccount, 0m, amt, $"Clear AR/Revenue - {claim.ClaimNumber}")
                ],
                now, actor, ct);

            await _dbContext.SaveChangesAsync(ct);
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "INSURANCE", "INSURANCE_CLAIM_SETTLED", "InsuranceClaim", preview.Id.ToString(),
            $"Settled claim {preview.ClaimNumber} for {amt:N2}",
            AuditActionStatus.Success, hospitalId: preview.HospitalId, branchId: preview.BranchId, cancellationToken: cancellationToken);

        return await GetClaimByIdAsync(claimId, cancellationToken);
    }

    private IQueryable<InsuranceClaim> BaseClaimQuery() => _dbContext.InsuranceClaims.AsNoTracking()
        .Include(c => c.Branch)
        .Include(c => c.Patient)
        .Include(c => c.PatientInsurancePolicy).ThenInclude(p => p.InsuranceProvider)
        .Include(c => c.Invoice);

    private static PatientInsurancePolicyDto MapPolicyDto(PatientInsurancePolicy p) => new()
    {
        Id = p.Id,
        HospitalId = p.HospitalId,
        PatientId = p.PatientId,
        PatientName = p.Patient.FullName,
        InsuranceProviderId = p.InsuranceProviderId,
        ProviderName = p.InsuranceProvider.Name,
        PolicyNumber = p.PolicyNumber,
        GroupNumber = p.GroupNumber,
        MemberId = p.MemberId,
        CoverageLimit = p.CoverageLimit,
        CopayPercentage = p.CopayPercentage,
        ValidFrom = p.ValidFrom,
        ValidTo = p.ValidTo,
        IsVerified = p.IsVerified,
        VerifiedAtUtc = p.VerifiedAtUtc,
        VerifiedBy = p.VerifiedBy,
        IsActive = p.IsActive
    };

    private static InsuranceClaimDto MapClaimDto(InsuranceClaim c) => new()
    {
        Id = c.Id,
        HospitalId = c.HospitalId,
        BranchId = c.BranchId,
        BranchName = c.Branch.Name,
        ClaimNumber = c.ClaimNumber,
        PatientId = c.PatientId,
        PatientName = c.Patient.FullName,
        PatientInsurancePolicyId = c.PatientInsurancePolicyId,
        PolicyNumber = c.PatientInsurancePolicy.PolicyNumber,
        ProviderName = c.PatientInsurancePolicy.InsuranceProvider.Name,
        InvoiceId = c.InvoiceId,
        InvoiceNumber = c.Invoice?.InvoiceNumber,
        AdmissionId = c.AdmissionId,
        Status = c.Status,
        RequestedAmount = c.RequestedAmount,
        ApprovedAmount = c.ApprovedAmount,
        SettledAmount = c.SettledAmount,
        PreAuthCode = c.PreAuthCode,
        QueryNotes = c.QueryNotes,
        DenialReason = c.DenialReason,
        SubmittedAtUtc = c.SubmittedAtUtc,
        ApprovedAtUtc = c.ApprovedAtUtc,
        ApprovedBy = c.ApprovedBy,
        SettledAtUtc = c.SettledAtUtc,
        Notes = c.Notes
    };
}

using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.BloodBank;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase9;

public sealed class BloodBankService : IBloodBankService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly INumberSequenceService _sequenceService;
    private readonly ITransactionExecutor _txExecutor;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTime;

    public BloodBankService(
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

    public async Task<IReadOnlyList<BloodDonorDto>> GetDonorsAsync(Guid? hospitalId, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.BloodDonors.AsNoTracking().AsQueryable();
        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(d => allowed.Contains(d.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListBloodDonors", cancellationToken);
            q = q.Where(d => d.HospitalId == hospitalId.Value);
        }

        return await q.OrderBy(d => d.FullName)
            .Select(d => new BloodDonorDto
            {
                Id = d.Id,
                HospitalId = d.HospitalId,
                DonorNumber = d.DonorNumber,
                FullName = d.FullName,
                BloodGroup = d.BloodGroup,
                Phone = d.Phone,
                LastDonationDate = d.LastDonationDate,
                IsEligible = d.IsEligible
            }).ToListAsync(cancellationToken);
    }

    public async Task<BloodDonorDto> RegisterDonorAsync(CreateBloodDonorRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "RegisterBloodDonor", cancellationToken);

        var id = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var hospital = await _dbContext.Hospitals.AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == request.HospitalId && h.IsActive, ct)
                ?? throw new ValidationAppException(["Hospital not found or inactive."]);

            var dateScope = _dateTime.UtcNow.ToString("yyyyMMdd");
            var donorNo = await _sequenceService.NextFormattedNumberAsync(
                request.HospitalId, "BB_DONOR_NO", $"{hospital.Code}-DNR-{dateScope}", dateScope, padWidth: 5, ct);

            var donor = new BloodDonor
            {
                HospitalId = request.HospitalId,
                DonorNumber = donorNo,
                FullName = request.FullName.Trim(),
                BloodGroup = request.BloodGroup.Trim().ToUpperInvariant(),
                DateOfBirth = request.DateOfBirth,
                Gender = request.Gender.Trim(),
                Phone = request.Phone.Trim(),
                Email = request.Email?.Trim(),
                IsEligible = request.IsEligible,
                IsActive = true
            };

            _dbContext.BloodDonors.Add(donor);
            await _dbContext.SaveChangesAsync(ct);
            return donor.Id;
        }, cancellationToken);

        return (await GetDonorsAsync(request.HospitalId, cancellationToken)).First(d => d.Id == id);
    }

    public async Task<IReadOnlyList<BloodBagDto>> GetBagsAsync(Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.BloodBagInventories.AsNoTracking().AsQueryable();
        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(b => allowed.Contains(b.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListBloodBags", cancellationToken);
            q = q.Where(b => b.HospitalId == hospitalId.Value);
        }
        if (branchId.HasValue) q = q.Where(b => b.BranchId == branchId.Value);

        return await q.OrderBy(b => b.ExpiryDate)
            .Select(b => new BloodBagDto
            {
                Id = b.Id,
                HospitalId = b.HospitalId,
                BranchId = b.BranchId,
                BagNumber = b.BagNumber,
                BloodGroup = b.BloodGroup,
                ComponentType = b.ComponentType,
                VolumeMl = b.VolumeMl,
                ExpiryDate = b.ExpiryDate,
                ScreeningStatus = b.ScreeningStatus,
                Status = b.Status
            }).ToListAsync(cancellationToken);
    }

    public async Task<BloodBagDto> CollectBagAsync(CollectBloodBagRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CollectBloodBag", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "CollectBloodBag", cancellationToken);

        var today = DateOnly.FromDateTime(_dateTime.UtcNow);
        if (request.ExpiryDate < today)
            throw new ValidationAppException(["Blood bag expiry date cannot be in the past."]);

        var bagNo = request.BagNumber.Trim().ToUpperInvariant();
        if (await _dbContext.BloodBagInventories.AnyAsync(b => b.HospitalId == request.HospitalId && b.BagNumber == bagNo, cancellationToken))
            throw new ConflictException($"Blood bag '{bagNo}' is already registered.", "DUPLICATE_BLOOD_BAG");

        var bag = new BloodBagInventory
        {
            HospitalId = request.HospitalId,
            BranchId = request.BranchId,
            BloodDonorId = request.BloodDonorId,
            BagNumber = bagNo,
            BloodGroup = request.BloodGroup.Trim().ToUpperInvariant(),
            ComponentType = request.ComponentType.Trim(),
            VolumeMl = request.VolumeMl,
            CollectedAtUtc = _dateTime.UtcNow,
            ExpiryDate = request.ExpiryDate,
            ScreeningStatus = BloodScreeningStatus.Pending,
            Status = BloodBagStatus.Quarantined
        };

        if (request.BloodDonorId.HasValue)
        {
            var donor = await _dbContext.BloodDonors.FirstOrDefaultAsync(d => d.Id == request.BloodDonorId.Value && d.HospitalId == request.HospitalId, cancellationToken);
            if (donor != null)
            {
                if (!donor.IsEligible) throw new ConflictException("Selected donor is marked ineligible for donation.");
                donor.LastDonationDate = today;
            }
        }

        _dbContext.BloodBagInventories.Add(bag);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "BLOOD_BANK", "BLOOD_BAG_COLLECTED", "BloodBagInventory", bag.Id.ToString(),
            $"Collected blood bag {bag.BagNumber} ({bag.BloodGroup} {bag.ComponentType}) in Quarantined state",
            AuditActionStatus.Success, hospitalId: request.HospitalId, branchId: request.BranchId, cancellationToken: cancellationToken);

        return (await GetBagsAsync(request.HospitalId, request.BranchId, cancellationToken)).First(b => b.Id == bag.Id);
    }

    public async Task<BloodBagDto> ScreenBagAsync(Guid bagId, ScreenBloodBagRequest request, CancellationToken cancellationToken = default)
    {
        var bag = await _dbContext.BloodBagInventories.FirstOrDefaultAsync(b => b.Id == bagId, cancellationToken)
            ?? throw new NotFoundException("BloodBagInventory", bagId);

        await _tenantScope.EnsureHospitalAccessAsync(bag.HospitalId, "ScreenBloodBag", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(bag.HospitalId, bag.BranchId, "ScreenBloodBag", cancellationToken);

        bag.ScreeningStatus = request.ScreeningStatus;
        bag.Status = request.ScreeningStatus switch
        {
            BloodScreeningStatus.SafeCleared => BloodBagStatus.Available,
            BloodScreeningStatus.ReactiveQuarantined => BloodBagStatus.Discarded,
            _ => BloodBagStatus.Quarantined
        };

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "BLOOD_BANK", "BLOOD_BAG_SCREENED", "BloodBagInventory", bag.Id.ToString(),
            $"Screened bag {bag.BagNumber} -> {bag.ScreeningStatus} (Status: {bag.Status})",
            AuditActionStatus.Success, hospitalId: bag.HospitalId, branchId: bag.BranchId, cancellationToken: cancellationToken);

        return (await GetBagsAsync(bag.HospitalId, bag.BranchId, cancellationToken)).First(b => b.Id == bag.Id);
    }

    public async Task<IReadOnlyList<BloodTransfusionDto>> GetTransfusionsAsync(Guid? hospitalId, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.BloodTransfusionRecords.AsNoTracking()
            .Include(t => t.BloodBagInventory)
            .Include(t => t.Patient)
            .AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(t => allowed.Contains(t.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListBloodTransfusions", cancellationToken);
            q = q.Where(t => t.HospitalId == hospitalId.Value);
        }

        var rows = await q.OrderByDescending(t => t.IssuedAtUtc).ToListAsync(cancellationToken);
        return rows.Select(t => new BloodTransfusionDto
        {
            Id = t.Id,
            IssueNumber = t.IssueNumber,
            BloodBagInventoryId = t.BloodBagInventoryId,
            BagNumber = t.BloodBagInventory.BagNumber,
            BloodGroup = t.BloodBagInventory.BloodGroup,
            PatientId = t.PatientId,
            PatientName = t.Patient.FullName,
            CrossMatchStatus = t.CrossMatchStatus,
            IssuedAtUtc = t.IssuedAtUtc
        }).ToList();
    }

    public async Task<BloodTransfusionDto> IssueBagAsync(IssueBloodBagRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "IssueBloodBag", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "IssueBloodBag", cancellationToken);

        if (!string.Equals(request.CrossMatchStatus.Trim(), "Compatible", StringComparison.OrdinalIgnoreCase))
            throw new ConflictException("Blood bag issue blocked: Cross-match must be verified Compatible before transfusion issue.", "CROSSMATCH_INCOMPATIBLE");

        var id = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var hospital = await _dbContext.Hospitals.AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == request.HospitalId && h.IsActive, ct)
                ?? throw new ValidationAppException(["Hospital not found or inactive."]);

            var bag = await _dbContext.BloodBagInventories
                .FirstOrDefaultAsync(b => b.Id == request.BloodBagInventoryId && b.HospitalId == request.HospitalId && b.BranchId == request.BranchId, ct)
                ?? throw new NotFoundException("BloodBagInventory", request.BloodBagInventoryId);

            if (bag.ScreeningStatus != BloodScreeningStatus.SafeCleared || bag.Status != BloodBagStatus.Available)
                throw new ConflictException($"Blood bag '{bag.BagNumber}' cannot be issued unless screened SafeCleared and Available (current: {bag.ScreeningStatus}/{bag.Status}).", "BLOOD_BAG_NOT_SAFE");

            var today = DateOnly.FromDateTime(_dateTime.UtcNow);
            if (bag.ExpiryDate < today)
                throw new ConflictException($"Blood bag '{bag.BagNumber}' expired on {bag.ExpiryDate:yyyy-MM-dd} and cannot be issued.", "BLOOD_BAG_EXPIRED");

            var dateScope = _dateTime.UtcNow.ToString("yyyyMMdd");
            var issueNo = await _sequenceService.NextFormattedNumberAsync(
                request.HospitalId, "BB_ISSUE_NO", $"{hospital.Code}-TRN-{dateScope}", dateScope, padWidth: 5, ct);

            bag.Status = BloodBagStatus.Issued;

            var rec = new BloodTransfusionRecord
            {
                HospitalId = request.HospitalId,
                BranchId = request.BranchId,
                BloodBagInventoryId = bag.Id,
                PatientId = request.PatientId,
                AdmissionId = request.AdmissionId,
                IssueNumber = issueNo,
                CrossMatchStatus = "Compatible",
                CrossMatchVerifiedBy = _currentUser.UserName ?? _currentUser.UserId,
                IssuedAtUtc = _dateTime.UtcNow,
                TransfusionReactionNotes = request.Notes?.Trim()
            };

            _dbContext.BloodTransfusionRecords.Add(rec);
            await _dbContext.SaveChangesAsync(ct);
            return rec.Id;
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "BLOOD_BANK", "BLOOD_BAG_ISSUED", "BloodTransfusionRecord", id.ToString(),
            $"Issued compatible blood bag {request.BloodBagInventoryId} to patient {request.PatientId}",
            AuditActionStatus.Success, hospitalId: request.HospitalId, branchId: request.BranchId, cancellationToken: cancellationToken);

        return (await GetTransfusionsAsync(request.HospitalId, cancellationToken)).First(t => t.Id == id);
    }
}

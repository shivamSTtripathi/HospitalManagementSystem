using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.Inpatient;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase5;

public sealed class IpdAdmissionService : IIpdAdmissionService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly INumberSequenceService _sequenceService;
    private readonly ITransactionExecutor _txExecutor;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTime;

    public IpdAdmissionService(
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

    public async Task<PagedResult<AdmissionDto>> GetAdmissionsAsync(
        AdmissionListQuery query,
        CancellationToken cancellationToken = default)
    {
        var q = BaseAdmissionQuery();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(a => allowedHospitals.Contains(a.HospitalId));

            if (_currentUser.AssignedBranchIds.Count > 0)
            {
                var allowedBranches = _currentUser.AssignedBranchIds;
                q = q.Where(a => allowedBranches.Contains(a.BranchId));
            }

            if (_currentUser.AssignedDepartmentIds.Count > 0)
            {
                var allowedDepts = _currentUser.AssignedDepartmentIds;
                q = q.Where(a => allowedDepts.Contains(a.DepartmentId));
            }
        }

        if (query.HospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(query.HospitalId.Value, "ListAdmissions", cancellationToken);
            q = q.Where(a => a.HospitalId == query.HospitalId.Value);
        }

        if (query.BranchId.HasValue) q = q.Where(a => a.BranchId == query.BranchId.Value);
        if (query.DepartmentId.HasValue) q = q.Where(a => a.DepartmentId == query.DepartmentId.Value);
        if (query.DoctorId.HasValue) q = q.Where(a => a.DoctorId == query.DoctorId.Value);
        if (query.PatientId.HasValue) q = q.Where(a => a.PatientId == query.PatientId.Value);
        if (query.WardId.HasValue) q = q.Where(a => a.CurrentWardId == query.WardId.Value);
        if (query.Status.HasValue) q = q.Where(a => a.Status == query.Status.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(a =>
                a.AdmissionNumber.Contains(s) ||
                a.Patient.FullName.Contains(s) ||
                a.Patient.RegistrationNumber.Contains(s) ||
                a.AdmittingDiagnosis.Contains(s));
        }

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(a => a.AdmissionDateUtc)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<AdmissionDto>
        {
            Items = items.Select(MapAdmissionDto).ToList(),
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<AdmissionDetailDto> GetAdmissionByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var a = await _dbContext.Admissions.AsNoTracking()
            .Include(x => x.Hospital)
            .Include(x => x.Branch)
            .Include(x => x.Department)
            .Include(x => x.Doctor)
            .Include(x => x.Patient)
            .Include(x => x.CurrentWard)
            .Include(x => x.CurrentBed)
            .Include(x => x.DischargeSummary)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException("Admission", id);

        await EnsureScopeAsync(a.HospitalId, a.BranchId, a.DepartmentId, "ViewAdmission", cancellationToken);

        var bedAssignments = await _dbContext.BedAssignments
            .AsNoTracking()
            .Include(ba => ba.Ward)
            .Include(ba => ba.Bed)
            .Where(ba => ba.AdmissionId == id)
            .OrderByDescending(ba => ba.AssignedAtUtc)
            .Select(ba => new BedAssignmentDto
            {
                Id = ba.Id,
                WardId = ba.WardId,
                WardName = ba.Ward.Name,
                BedId = ba.BedId,
                BedNumber = ba.Bed.BedNumber,
                AssignedAtUtc = ba.AssignedAtUtc,
                ReleasedAtUtc = ba.ReleasedAtUtc,
                TransferReason = ba.TransferReason,
                AssignedBy = ba.AssignedBy,
                IsCurrent = ba.IsCurrent
            })
            .ToListAsync(cancellationToken);

        var progressNotes = await _dbContext.IpdProgressNotes
            .AsNoTracking()
            .Include(pn => pn.Doctor)
            .Where(pn => pn.AdmissionId == id)
            .OrderByDescending(n => n.NoteDateUtc)
            .Select(n => new IpdProgressNoteDto
            {
                Id = n.Id,
                AdmissionId = n.AdmissionId,
                DoctorId = n.DoctorId,
                DoctorName = n.Doctor != null ? n.Doctor.FullName : null,
                NoteDateUtc = n.NoteDateUtc,
                NoteType = n.NoteType,
                ClinicalSummary = n.ClinicalSummary,
                Assessment = n.Assessment,
                Plan = n.Plan,
                RecordedBy = n.RecordedBy
            })
            .ToListAsync(cancellationToken);

        return new AdmissionDetailDto
        {
            Admission = MapAdmissionDto(a),
            BedAssignments = bedAssignments,
            ProgressNotes = progressNotes,
            DischargeSummary = a.DischargeSummary is null ? null : MapDischargeSummary(a.DischargeSummary)
        };
    }

    public async Task<AdmissionDto> CreateAdmissionAsync(
        CreateAdmissionRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureScopeAsync(request.HospitalId, request.BranchId, request.DepartmentId, "CreateAdmission", cancellationToken);

        var createdId = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var hospital = await _dbContext.Hospitals.AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == request.HospitalId && h.IsActive, ct)
                ?? throw new NotFoundException("Hospital", request.HospitalId);

            var branch = await _dbContext.HospitalBranches.AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == request.BranchId && b.HospitalId == request.HospitalId && b.IsActive, ct)
                ?? throw new ValidationAppException(["Invalid or inactive hospital branch."]);

            var dept = await _dbContext.Departments.AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == request.DepartmentId && d.HospitalId == request.HospitalId && d.IsActive, ct)
                ?? throw new ValidationAppException(["Invalid or inactive department."]);

            var patient = await _dbContext.Patients.AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == request.PatientId && p.HospitalId == request.HospitalId && p.IsActive, ct)
                ?? throw new NotFoundException("Patient", request.PatientId);

            var doctor = await _dbContext.Doctors.AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == request.DoctorId && d.HospitalId == request.HospitalId && d.IsActive, ct)
                ?? throw new NotFoundException("Doctor", request.DoctorId);

            var activeAdmissionExists = await _dbContext.Admissions.AnyAsync(a =>
                a.HospitalId == request.HospitalId &&
                a.PatientId == request.PatientId &&
                a.Status != AdmissionStatus.Discharged &&
                a.Status != AdmissionStatus.Cancelled,
                ct);

            if (activeAdmissionExists)
            {
                throw new ConflictException("Patient already has an open/active IPD admission in this hospital.", "DUPLICATE_ACTIVE_ADMISSION");
            }

            var now = _dateTime.UtcNow;
            var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
            var dateScope = now.ToString("yyyyMMdd");
            var admNumber = await _sequenceService.NextFormattedNumberAsync(
                hospital.Id, "ADMISSION_NO", $"{hospital.Code}-IPD-{dateScope}", dateScope, padWidth: 5, ct);

            var admission = new Admission
            {
                HospitalId = hospital.Id,
                BranchId = branch.Id,
                DepartmentId = dept.Id,
                DoctorId = doctor.Id,
                PatientId = patient.Id,
                EmergencyCaseId = request.EmergencyCaseId,
                AdmissionNumber = admNumber,
                AdmissionDateUtc = now,
                ExpectedDischargeDate = request.ExpectedDischargeDate,
                AdmissionType = request.AdmissionType,
                Status = request.AutoApproveIfAuthorized || request.InitialBedId.HasValue
                    ? AdmissionStatus.Approved
                    : AdmissionStatus.Requested,
                AdmittingDiagnosis = request.AdmittingDiagnosis.Trim(),
                AdmissionNotes = request.AdmissionNotes?.Trim(),
                ApprovedBy = request.AutoApproveIfAuthorized || request.InitialBedId.HasValue ? actor : null,
                ApprovedAtUtc = request.AutoApproveIfAuthorized || request.InitialBedId.HasValue ? now : null
            };

            if (request.InitialBedId.HasValue)
            {
                await AssignBedInternalAsync(admission, request.InitialBedId.Value, "Initial admission bed allocation", actor, now, isTransfer: false, ct);
            }

            _dbContext.Admissions.Add(admission);
            await _dbContext.SaveChangesAsync(ct);

            return (admission.Id, admNumber, patient.RegistrationNumber);
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "IPD",
            "ADMISSION_CREATE",
            "Admission",
            createdId.Id.ToString(),
            $"Created IPD admission {createdId.admNumber} for patient {createdId.RegistrationNumber}",
            AuditActionStatus.Success,
            hospitalId: request.HospitalId,
            branchId: request.BranchId,
            cancellationToken: cancellationToken);

        return (await GetAdmissionByIdAsync(createdId.Id, cancellationToken)).Admission;
    }

    public async Task<AdmissionDto> ApproveAdmissionAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var admission = await _dbContext.Admissions
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw new NotFoundException("Admission", id);

        await EnsureScopeAsync(admission.HospitalId, admission.BranchId, admission.DepartmentId, "ApproveAdmission", cancellationToken);

        if (admission.Status != AdmissionStatus.Requested)
            throw new ConflictException($"Only 'Requested' admissions can be approved (current: {admission.Status}).");

        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
        admission.Status = AdmissionStatus.Approved;
        admission.ApprovedBy = actor;
        admission.ApprovedAtUtc = _dateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "IPD",
            "ADMISSION_APPROVE",
            "Admission",
            admission.Id.ToString(),
            $"Approved IPD admission {admission.AdmissionNumber}",
            AuditActionStatus.Success,
            hospitalId: admission.HospitalId,
            branchId: admission.BranchId,
            cancellationToken: cancellationToken);

        return (await GetAdmissionByIdAsync(admission.Id, cancellationToken)).Admission;
    }

    public async Task<AdmissionDto> AllocateOrTransferBedAsync(
        Guid admissionId,
        AllocateOrTransferBedRequest request,
        CancellationToken cancellationToken = default)
    {
        var preview = await _dbContext.Admissions.AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == admissionId, cancellationToken)
            ?? throw new NotFoundException("Admission", admissionId);

        await EnsureScopeAsync(preview.HospitalId, preview.BranchId, preview.DepartmentId, "AllocateBed", cancellationToken);

        await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var admission = await _dbContext.Admissions
                .FirstOrDefaultAsync(a => a.Id == admissionId, ct)
                ?? throw new NotFoundException("Admission", admissionId);

            if (admission.Status is AdmissionStatus.Discharged or AdmissionStatus.Cancelled)
                throw new ConflictException($"Cannot allocate/transfer bed for an admission in '{admission.Status}' status.");

            if (admission.Status == AdmissionStatus.Requested)
                throw new ConflictException("Admission must be approved before allocating a bed.");

            var isTransfer = admission.CurrentBedId.HasValue;
            var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
            await AssignBedInternalAsync(
                admission,
                request.TargetBedId,
                request.TransferReason ?? (isTransfer ? "Ward/bed transfer" : "Bed allocation"),
                actor,
                _dateTime.UtcNow,
                isTransfer,
                ct);

            await _dbContext.SaveChangesAsync(ct);
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "IPD",
            "BED_ALLOCATE_OR_TRANSFER",
            "Admission",
            admissionId.ToString(),
            $"Allocated/transferred bed {request.TargetBedId} for admission {preview.AdmissionNumber}",
            AuditActionStatus.Success,
            hospitalId: preview.HospitalId,
            branchId: preview.BranchId,
            cancellationToken: cancellationToken);

        return (await GetAdmissionByIdAsync(admissionId, cancellationToken)).Admission;
    }

    public async Task<IpdProgressNoteDto> AddProgressNoteAsync(
        Guid admissionId,
        CreateIpdProgressNoteRequest request,
        CancellationToken cancellationToken = default)
    {
        var admission = await _dbContext.Admissions.AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == admissionId, cancellationToken)
            ?? throw new NotFoundException("Admission", admissionId);

        await EnsureScopeAsync(admission.HospitalId, admission.BranchId, admission.DepartmentId, "AddIpdProgressNote", cancellationToken);

        if (admission.Status is AdmissionStatus.Discharged or AdmissionStatus.Cancelled)
            throw new ConflictException("Cannot add progress notes to a closed admission.");

        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
        var note = new IpdProgressNote
        {
            HospitalId = admission.HospitalId,
            AdmissionId = admission.Id,
            DoctorId = request.DoctorId ?? admission.DoctorId,
            PatientId = admission.PatientId,
            NoteDateUtc = _dateTime.UtcNow,
            NoteType = request.NoteType.Trim(),
            ClinicalSummary = request.ClinicalSummary.Trim(),
            Assessment = request.Assessment?.Trim(),
            Plan = request.Plan?.Trim(),
            RecordedBy = actor
        };

        _dbContext.IpdProgressNotes.Add(note);
        await _dbContext.SaveChangesAsync(cancellationToken);

        string? doctorName = null;
        if (note.DoctorId.HasValue)
        {
            doctorName = await _dbContext.Doctors.AsNoTracking()
                .Where(d => d.Id == note.DoctorId.Value)
                .Select(d => d.FullName)
                .FirstOrDefaultAsync(cancellationToken);
        }

        return new IpdProgressNoteDto
        {
            Id = note.Id,
            AdmissionId = note.AdmissionId,
            DoctorId = note.DoctorId,
            DoctorName = doctorName,
            NoteDateUtc = note.NoteDateUtc,
            NoteType = note.NoteType,
            ClinicalSummary = note.ClinicalSummary,
            Assessment = note.Assessment,
            Plan = note.Plan,
            RecordedBy = note.RecordedBy
        };
    }

    public async Task<DischargeSummaryDto> PlanDischargeAsync(
        Guid admissionId,
        PlanDischargeRequest request,
        CancellationToken cancellationToken = default)
    {
        var preview = await _dbContext.Admissions.AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == admissionId, cancellationToken)
            ?? throw new NotFoundException("Admission", admissionId);

        await EnsureScopeAsync(preview.HospitalId, preview.BranchId, preview.DepartmentId, "PlanDischarge", cancellationToken);

        var summary = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var admission = await _dbContext.Admissions
                .Include(a => a.Hospital)
                .Include(a => a.DischargeSummary)
                .FirstOrDefaultAsync(a => a.Id == admissionId, ct)
                ?? throw new NotFoundException("Admission", admissionId);

            if (admission.Status is AdmissionStatus.Discharged or AdmissionStatus.Cancelled or AdmissionStatus.Requested)
                throw new ConflictException($"Cannot plan discharge for an admission in '{admission.Status}' status.");

            var now = _dateTime.UtcNow;
            var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";

            admission.Status = AdmissionStatus.DischargePlanned;

            if (admission.DischargeSummary is null)
            {
                var dateScope = now.ToString("yyyyMMdd");
                var sumNo = await _sequenceService.NextFormattedNumberAsync(
                    admission.HospitalId, "DISCHARGE_NO", $"{admission.Hospital.Code}-DIS-{dateScope}", dateScope, padWidth: 5, ct);

                admission.DischargeSummary = new DischargeSummary
                {
                    HospitalId = admission.HospitalId,
                    AdmissionId = admission.Id,
                    PatientId = admission.PatientId,
                    DoctorId = admission.DoctorId,
                    SummaryNumber = sumNo,
                    FinalDiagnosis = request.FinalDiagnosis.Trim(),
                    TreatmentGiven = request.TreatmentGiven?.Trim(),
                    ConditionAtDischarge = request.ConditionAtDischarge?.Trim(),
                    DischargeMedicationsSummary = request.DischargeMedicationsSummary?.Trim(),
                    FollowUpInstructions = request.FollowUpInstructions?.Trim(),
                    DoctorCleared = true,
                    DoctorClearedBy = actor,
                    DoctorClearedAtUtc = now
                };
                _dbContext.DischargeSummaries.Add(admission.DischargeSummary);
            }
            else
            {
                admission.DischargeSummary.FinalDiagnosis = request.FinalDiagnosis.Trim();
                admission.DischargeSummary.TreatmentGiven = request.TreatmentGiven?.Trim();
                admission.DischargeSummary.ConditionAtDischarge = request.ConditionAtDischarge?.Trim();
                admission.DischargeSummary.DischargeMedicationsSummary = request.DischargeMedicationsSummary?.Trim();
                admission.DischargeSummary.FollowUpInstructions = request.FollowUpInstructions?.Trim();
            }

            await _dbContext.SaveChangesAsync(ct);
            return admission.DischargeSummary;
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "IPD",
            "DISCHARGE_PLANNED",
            "Admission",
            admissionId.ToString(),
            $"Planned discharge summary {summary.SummaryNumber}",
            AuditActionStatus.Success,
            hospitalId: preview.HospitalId,
            branchId: preview.BranchId,
            cancellationToken: cancellationToken);

        return MapDischargeSummary(summary);
    }

    public async Task<DischargeSummaryDto> GrantDischargeClearanceAsync(
        Guid admissionId,
        string clearanceType,
        CancellationToken cancellationToken = default)
    {
        var admission = await _dbContext.Admissions
            .Include(a => a.Hospital)
            .Include(a => a.DischargeSummary)
            .FirstOrDefaultAsync(a => a.Id == admissionId, cancellationToken)
            ?? throw new NotFoundException("Admission", admissionId);

        await EnsureScopeAsync(admission.HospitalId, admission.BranchId, admission.DepartmentId, "DischargeClearance", cancellationToken);

        if (admission.Status is AdmissionStatus.Discharged or AdmissionStatus.Cancelled or AdmissionStatus.Requested)
            throw new ConflictException($"Cannot grant discharge clearance for an admission in '{admission.Status}' status.");

        var now = _dateTime.UtcNow;
        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";

        if (admission.DischargeSummary is null)
        {
            admission.Status = AdmissionStatus.DischargePlanned;
            var dateScope = now.ToString("yyyyMMdd");
            var sumNo = await _sequenceService.NextFormattedNumberAsync(
                admission.HospitalId, "DISCHARGE_NO", $"{admission.Hospital.Code}-DIS-{dateScope}", dateScope, padWidth: 5, cancellationToken);

            admission.DischargeSummary = new DischargeSummary
            {
                HospitalId = admission.HospitalId,
                AdmissionId = admission.Id,
                PatientId = admission.PatientId,
                DoctorId = admission.DoctorId,
                SummaryNumber = sumNo,
                FinalDiagnosis = admission.AdmittingDiagnosis
            };
            _dbContext.DischargeSummaries.Add(admission.DischargeSummary);
        }

        var normalized = clearanceType.Trim().ToUpperInvariant();
        switch (normalized)
        {
            case "DOCTOR":
                admission.DischargeSummary.DoctorCleared = true;
                admission.DischargeSummary.DoctorClearedBy = actor;
                admission.DischargeSummary.DoctorClearedAtUtc = now;
                break;
            case "NURSING":
                admission.DischargeSummary.NursingCleared = true;
                admission.DischargeSummary.NursingClearedBy = actor;
                admission.DischargeSummary.NursingClearedAtUtc = now;
                break;
            case "PHARMACY":
                admission.DischargeSummary.PharmacyCleared = true;
                admission.DischargeSummary.PharmacyClearedBy = actor;
                admission.DischargeSummary.PharmacyClearedAtUtc = now;
                break;
            case "BILLING":
                admission.DischargeSummary.BillingCleared = true;
                admission.DischargeSummary.BillingClearedBy = actor;
                admission.DischargeSummary.BillingClearedAtUtc = now;
                break;
            default:
                throw new ValidationAppException([$"Unsupported clearance type '{clearanceType}'. Must be Doctor, Nursing, Pharmacy, or Billing."]);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "IPD",
            $"DISCHARGE_CLEARANCE_{normalized}",
            "DischargeSummary",
            admission.DischargeSummary.Id.ToString(),
            $"Granted {normalized} discharge clearance for admission {admission.AdmissionNumber}",
            AuditActionStatus.Success,
            hospitalId: admission.HospitalId,
            branchId: admission.BranchId,
            cancellationToken: cancellationToken);

        return MapDischargeSummary(admission.DischargeSummary);
    }

    public async Task<AdmissionDetailDto> FinalizeDischargeAsync(
        Guid admissionId,
        FinalizeDischargeRequest request,
        CancellationToken cancellationToken = default)
    {
        var preview = await _dbContext.Admissions.AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == admissionId, cancellationToken)
            ?? throw new NotFoundException("Admission", admissionId);

        await EnsureScopeAsync(preview.HospitalId, preview.BranchId, preview.DepartmentId, "FinalizeDischarge", cancellationToken);

        await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var admission = await _dbContext.Admissions
                .Include(a => a.DischargeSummary)
                .FirstOrDefaultAsync(a => a.Id == admissionId, ct)
                ?? throw new NotFoundException("Admission", admissionId);

            if (admission.Status == AdmissionStatus.Discharged)
                throw new ConflictException("Admission is already discharged.");

            var summary = admission.DischargeSummary
                ?? throw new ConflictException("Discharge has not been planned or cleared yet.", "DISCHARGE_CLEARANCES_INCOMPLETE");

            if (!summary.DoctorCleared || !summary.NursingCleared || !summary.PharmacyCleared || !summary.BillingCleared)
            {
                var missing = new List<string>();
                if (!summary.DoctorCleared) missing.Add("Doctor");
                if (!summary.NursingCleared) missing.Add("Nursing");
                if (!summary.PharmacyCleared) missing.Add("Pharmacy");
                if (!summary.BillingCleared) missing.Add("Billing");
                throw new ConflictException(
                    $"Cannot finalize discharge until all clearances are complete. Pending: {string.Join(", ", missing)}.",
                    "DISCHARGE_CLEARANCES_INCOMPLETE");
            }

            var now = _dateTime.UtcNow;
            var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";

            summary.FinalDiagnosis = request.FinalDiagnosis.Trim();
            summary.TreatmentGiven = request.TreatmentGiven?.Trim() ?? summary.TreatmentGiven;
            summary.ConditionAtDischarge = request.ConditionAtDischarge?.Trim() ?? summary.ConditionAtDischarge;
            summary.DischargeMedicationsSummary = request.DischargeMedicationsSummary?.Trim() ?? summary.DischargeMedicationsSummary;
            summary.FollowUpInstructions = request.FollowUpInstructions?.Trim() ?? summary.FollowUpInstructions;
            summary.IsFinalized = true;
            summary.FinalizedAtUtc = now;
            summary.FinalizedBy = actor;

            admission.Status = AdmissionStatus.Discharged;
            admission.ActualDischargeDateUtc = now;
            admission.DischargedBy = actor;

            // Release active bed -> Cleaning and close active BedAssignment
            if (admission.CurrentBedId.HasValue)
            {
                var bed = await _dbContext.Beds.FirstOrDefaultAsync(b => b.Id == admission.CurrentBedId.Value, ct);
                if (bed is not null)
                {
                    bed.Status = BedStatus.Cleaning;
                    bed.CurrentAdmissionId = null;
                }

                var activeAssignment = await _dbContext.BedAssignments
                    .FirstOrDefaultAsync(ba => ba.AdmissionId == admission.Id && ba.IsCurrent, ct);
                if (activeAssignment is not null)
                {
                    activeAssignment.IsCurrent = false;
                    activeAssignment.ReleasedAtUtc = now;
                }

                admission.CurrentBedId = null;
                admission.CurrentWardId = null;
            }

            await _dbContext.SaveChangesAsync(ct);
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "IPD",
            "DISCHARGE_FINALIZED",
            "Admission",
            admissionId.ToString(),
            $"Finalized discharge for admission {preview.AdmissionNumber} and released bed to Cleaning status",
            AuditActionStatus.Success,
            hospitalId: preview.HospitalId,
            branchId: preview.BranchId,
            cancellationToken: cancellationToken);

        return await GetAdmissionByIdAsync(admissionId, cancellationToken);
    }

    private async Task AssignBedInternalAsync(
        Admission admission,
        Guid targetBedId,
        string reason,
        string actor,
        DateTime now,
        bool isTransfer,
        CancellationToken ct)
    {
        var targetBed = await _dbContext.Beds
            .FirstOrDefaultAsync(b => b.Id == targetBedId, ct)
            ?? throw new NotFoundException("Bed", targetBedId);

        if (targetBed.HospitalId != admission.HospitalId || targetBed.BranchId != admission.BranchId)
            throw new ValidationAppException(["Target bed does not belong to the admission's hospital and branch."]);

        if (!targetBed.IsActive)
            throw new ValidationAppException(["Target bed is inactive."]);

        if (targetBed.Status == BedStatus.Occupied || targetBed.CurrentAdmissionId.HasValue ||
            targetBed.Status is BedStatus.Cleaning or BedStatus.Maintenance or BedStatus.Blocked)
        {
            throw new ConflictException(
                $"Bed '{targetBed.BedNumber}' is currently '{targetBed.Status}' and cannot be allocated.",
                "BED_NOT_AVAILABLE");
        }

        if (isTransfer && admission.CurrentBedId.HasValue)
        {
            if (admission.CurrentBedId.Value == targetBedId)
                throw new ConflictException("Patient is already assigned to this bed.");

            var oldBed = await _dbContext.Beds.FirstOrDefaultAsync(b => b.Id == admission.CurrentBedId.Value, ct);
            if (oldBed is not null)
            {
                oldBed.Status = BedStatus.Cleaning;
                oldBed.CurrentAdmissionId = null;
            }

            var oldAssign = await _dbContext.BedAssignments
                .FirstOrDefaultAsync(ba => ba.AdmissionId == admission.Id && ba.IsCurrent, ct);
            if (oldAssign is not null)
            {
                oldAssign.IsCurrent = false;
                oldAssign.ReleasedAtUtc = now;
            }
        }

        targetBed.Status = BedStatus.Occupied;
        targetBed.CurrentAdmissionId = admission.Id;

        admission.CurrentWardId = targetBed.WardId;
        admission.CurrentBedId = targetBed.Id;
        admission.Status = isTransfer ? AdmissionStatus.Transferred : AdmissionStatus.Active;

        _dbContext.BedAssignments.Add(new BedAssignment
        {
            HospitalId = admission.HospitalId,
            AdmissionId = admission.Id,
            WardId = targetBed.WardId,
            BedId = targetBed.Id,
            AssignedAtUtc = now,
            TransferReason = reason.Trim(),
            AssignedBy = actor,
            IsCurrent = true
        });
    }

    private IQueryable<Admission> BaseAdmissionQuery() => _dbContext.Admissions
        .AsNoTracking()
        .Include(a => a.Hospital)
        .Include(a => a.Branch)
        .Include(a => a.Department)
        .Include(a => a.Doctor)
        .Include(a => a.Patient)
        .Include(a => a.CurrentWard)
        .Include(a => a.CurrentBed);

    private async Task EnsureScopeAsync(Guid hospitalId, Guid branchId, Guid departmentId, string operation, CancellationToken ct)
    {
        await _tenantScope.EnsureHospitalAccessAsync(hospitalId, operation, ct);
        await _tenantScope.EnsureBranchAccessAsync(hospitalId, branchId, operation, ct);
        await _tenantScope.EnsureDepartmentAccessAsync(hospitalId, departmentId, operation, ct);
    }

    private static AdmissionDto MapAdmissionDto(Admission a) => new()
    {
        Id = a.Id,
        HospitalId = a.HospitalId,
        HospitalName = a.Hospital.Name,
        BranchId = a.BranchId,
        BranchName = a.Branch.Name,
        DepartmentId = a.DepartmentId,
        DepartmentName = a.Department.Name,
        DoctorId = a.DoctorId,
        DoctorName = a.Doctor.FullName,
        PatientId = a.PatientId,
        PatientRegistrationNumber = a.Patient.RegistrationNumber,
        PatientName = a.Patient.FullName,
        EmergencyCaseId = a.EmergencyCaseId,
        AdmissionNumber = a.AdmissionNumber,
        AdmissionDateUtc = a.AdmissionDateUtc,
        ExpectedDischargeDate = a.ExpectedDischargeDate,
        AdmissionType = a.AdmissionType,
        Status = a.Status,
        CurrentWardId = a.CurrentWardId,
        CurrentWardName = a.CurrentWard?.Name,
        CurrentBedId = a.CurrentBedId,
        CurrentBedNumber = a.CurrentBed?.BedNumber,
        AdmittingDiagnosis = a.AdmittingDiagnosis,
        AdmissionNotes = a.AdmissionNotes,
        ApprovedBy = a.ApprovedBy,
        ApprovedAtUtc = a.ApprovedAtUtc,
        ActualDischargeDateUtc = a.ActualDischargeDateUtc,
        DischargedBy = a.DischargedBy
    };

    private static DischargeSummaryDto MapDischargeSummary(DischargeSummary s) => new()
    {
        Id = s.Id,
        AdmissionId = s.AdmissionId,
        SummaryNumber = s.SummaryNumber,
        DoctorCleared = s.DoctorCleared,
        DoctorClearedBy = s.DoctorClearedBy,
        DoctorClearedAtUtc = s.DoctorClearedAtUtc,
        NursingCleared = s.NursingCleared,
        NursingClearedBy = s.NursingClearedBy,
        NursingClearedAtUtc = s.NursingClearedAtUtc,
        PharmacyCleared = s.PharmacyCleared,
        PharmacyClearedBy = s.PharmacyClearedBy,
        PharmacyClearedAtUtc = s.PharmacyClearedAtUtc,
        BillingCleared = s.BillingCleared,
        BillingClearedBy = s.BillingClearedBy,
        BillingClearedAtUtc = s.BillingClearedAtUtc,
        FinalDiagnosis = s.FinalDiagnosis,
        TreatmentGiven = s.TreatmentGiven,
        ConditionAtDischarge = s.ConditionAtDischarge,
        DischargeMedicationsSummary = s.DischargeMedicationsSummary,
        FollowUpInstructions = s.FollowUpInstructions,
        IsFinalized = s.IsFinalized,
        FinalizedAtUtc = s.FinalizedAtUtc,
        FinalizedBy = s.FinalizedBy
    };
}

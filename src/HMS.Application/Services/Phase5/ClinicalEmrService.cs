using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.Clinical;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase5;

public sealed class ClinicalEmrService : IClinicalEmrService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly INumberSequenceService _sequenceService;
    private readonly ITransactionExecutor _txExecutor;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTime;

    public ClinicalEmrService(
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

    public async Task<IReadOnlyList<PatientAllergyDto>> GetPatientAllergiesAsync(
        Guid patientId,
        CancellationToken cancellationToken = default)
    {
        var patient = await _dbContext.Patients.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == patientId, cancellationToken)
            ?? throw new NotFoundException("Patient", patientId);

        await _tenantScope.EnsureHospitalAccessAsync(patient.HospitalId, "ViewPatientAllergies", cancellationToken);
        if (patient.RegisteredBranchId.HasValue)
            await _tenantScope.EnsureBranchAccessAsync(patient.HospitalId, patient.RegisteredBranchId.Value, "ViewPatientAllergies", cancellationToken);

        return await _dbContext.PatientAllergies.AsNoTracking()
            .Where(a => a.PatientId == patientId && a.IsActive)
            .OrderByDescending(a => a.Severity)
            .ThenBy(a => a.Allergen)
            .Select(a => new PatientAllergyDto
            {
                Id = a.Id,
                HospitalId = a.HospitalId,
                PatientId = a.PatientId,
                PatientName = patient.FullName,
                Allergen = a.Allergen,
                AllergyType = a.AllergyType,
                Severity = a.Severity,
                Reaction = a.Reaction,
                IsActive = a.IsActive,
                RecordedAtUtc = a.RecordedAtUtc,
                RecordedBy = a.RecordedBy
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<PatientAllergyDto> AddPatientAllergyAsync(
        CreatePatientAllergyRequest request,
        CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "AddPatientAllergy", cancellationToken);

        var patient = await _dbContext.Patients.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == request.PatientId, cancellationToken)
            ?? throw new NotFoundException("Patient", request.PatientId);

        if (patient.HospitalId != request.HospitalId)
            throw new ForbiddenException("Patient belongs to another hospital.");

        var normalizedAllergen = request.Allergen.Trim();
        var exists = await _dbContext.PatientAllergies.AnyAsync(a =>
            a.PatientId == request.PatientId && a.IsActive && a.Allergen == normalizedAllergen, cancellationToken);

        if (exists)
            throw new ConflictException($"Active allergy for '{normalizedAllergen}' is already documented for this patient.", "DUPLICATE_ALLERGY");

        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
        var entity = new PatientAllergy
        {
            HospitalId = request.HospitalId,
            PatientId = request.PatientId,
            Allergen = normalizedAllergen,
            AllergyType = request.AllergyType.Trim(),
            Severity = request.Severity,
            Reaction = request.Reaction?.Trim(),
            IsActive = true,
            RecordedAtUtc = _dateTime.UtcNow,
            RecordedBy = actor
        };

        _dbContext.PatientAllergies.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "CLINICAL",
            "ALLERGY_RECORDED",
            "PatientAllergy",
            entity.Id.ToString(),
            $"Documented {entity.Severity} allergy '{entity.Allergen}' for patient {patient.RegistrationNumber}",
            AuditActionStatus.Success,
            hospitalId: entity.HospitalId,
            cancellationToken: cancellationToken);

        return new PatientAllergyDto
        {
            Id = entity.Id,
            HospitalId = entity.HospitalId,
            PatientId = entity.PatientId,
            PatientName = patient.FullName,
            Allergen = entity.Allergen,
            AllergyType = entity.AllergyType,
            Severity = entity.Severity,
            Reaction = entity.Reaction,
            IsActive = entity.IsActive,
            RecordedAtUtc = entity.RecordedAtUtc,
            RecordedBy = entity.RecordedBy
        };
    }

    public async Task DeactivatePatientAllergyAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.PatientAllergies
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw new NotFoundException("PatientAllergy", id);

        await _tenantScope.EnsureHospitalAccessAsync(entity.HospitalId, "DeactivatePatientAllergy", cancellationToken);
        entity.IsActive = false;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "CLINICAL",
            "ALLERGY_DEACTIVATED",
            "PatientAllergy",
            entity.Id.ToString(),
            $"Deactivated allergy '{entity.Allergen}'",
            AuditActionStatus.Success,
            hospitalId: entity.HospitalId,
            cancellationToken: cancellationToken);
    }

    public async Task<PagedResult<ClinicalRecordDto>> GetClinicalRecordsAsync(
        ClinicalRecordListQuery query,
        CancellationToken cancellationToken = default)
    {
        var q = BaseQuery();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(r => allowedHospitals.Contains(r.HospitalId));

            if (_currentUser.AssignedBranchIds.Count > 0)
            {
                var allowedBranches = _currentUser.AssignedBranchIds;
                q = q.Where(r => allowedBranches.Contains(r.BranchId));
            }

            if (_currentUser.AssignedDepartmentIds.Count > 0)
            {
                var allowedDepts = _currentUser.AssignedDepartmentIds;
                q = q.Where(r => allowedDepts.Contains(r.DepartmentId));
            }
        }

        if (query.HospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(query.HospitalId.Value, "ListClinicalRecords", cancellationToken);
            q = q.Where(r => r.HospitalId == query.HospitalId.Value);
        }

        if (query.BranchId.HasValue) q = q.Where(r => r.BranchId == query.BranchId.Value);
        if (query.DepartmentId.HasValue) q = q.Where(r => r.DepartmentId == query.DepartmentId.Value);
        if (query.PatientId.HasValue) q = q.Where(r => r.PatientId == query.PatientId.Value);
        if (query.DoctorId.HasValue) q = q.Where(r => r.DoctorId == query.DoctorId.Value);
        if (query.AdmissionId.HasValue) q = q.Where(r => r.AdmissionId == query.AdmissionId.Value);
        if (query.Status.HasValue) q = q.Where(r => r.Status == query.Status.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(r =>
                r.RecordNumber.Contains(s) ||
                r.Title.Contains(s) ||
                r.Patient.FullName.Contains(s) ||
                r.Patient.RegistrationNumber.Contains(s) ||
                (r.Diagnosis != null && r.Diagnosis.Contains(s)));
        }

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(r => r.CreatedAtUtc)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ClinicalRecordDto>
        {
            Items = items.Select(MapDto).ToList(),
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<ClinicalRecordDto> GetClinicalRecordByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await BaseQuery().FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException("ClinicalRecord", id);

        await EnsureScopeAsync(entity.HospitalId, entity.BranchId, entity.DepartmentId, "ViewClinicalRecord", cancellationToken);
        return MapDto(entity);
    }

    public async Task<ClinicalRecordDto> CreateClinicalRecordAsync(
        CreateClinicalRecordRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureScopeAsync(request.HospitalId, request.BranchId, request.DepartmentId, "CreateClinicalRecord", cancellationToken);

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
                .FirstOrDefaultAsync(p => p.Id == request.PatientId && p.HospitalId == request.HospitalId, ct)
                ?? throw new NotFoundException("Patient", request.PatientId);

            var doctor = await _dbContext.Doctors.AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == request.DoctorId && d.HospitalId == request.HospitalId && d.IsActive, ct)
                ?? throw new NotFoundException("Doctor", request.DoctorId);

            var now = _dateTime.UtcNow;
            var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
            var dateScope = now.ToString("yyyyMMdd");
            var recordNumber = await _sequenceService.NextFormattedNumberAsync(
                hospital.Id, "EMR_RECORD_NO", $"{hospital.Code}-EMR-{dateScope}", dateScope, padWidth: 5, ct);

            var record = new ClinicalRecord
            {
                HospitalId = hospital.Id,
                BranchId = branch.Id,
                DepartmentId = dept.Id,
                PatientId = patient.Id,
                DoctorId = doctor.Id,
                ConsultationId = request.ConsultationId,
                AdmissionId = request.AdmissionId,
                EmergencyCaseId = request.EmergencyCaseId,
                RecordNumber = recordNumber,
                RecordType = request.RecordType.Trim(),
                Title = request.Title.Trim(),
                PresentComplaints = request.PresentComplaints?.Trim(),
                MedicalHistory = request.MedicalHistory?.Trim(),
                SurgicalHistory = request.SurgicalHistory?.Trim(),
                FamilyHistory = request.FamilyHistory?.Trim(),
                ExaminationFindings = request.ExaminationFindings?.Trim(),
                Diagnosis = request.Diagnosis?.Trim(),
                TreatmentPlan = request.TreatmentPlan?.Trim(),
                CurrentVersionNumber = 1,
                Status = ClinicalRecordStatus.Draft
            };

            record.Versions.Add(CreateSnapshot(record, 1, ClinicalRecordStatus.Draft, "InitialDraft", null, actor, now));
            _dbContext.ClinicalRecords.Add(record);
            await _dbContext.SaveChangesAsync(ct);

            return (record.Id, recordNumber, patient.RegistrationNumber);
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "CLINICAL",
            "EMR_RECORD_CREATE",
            "ClinicalRecord",
            createdId.Id.ToString(),
            $"Created draft EMR {createdId.recordNumber} for patient {createdId.RegistrationNumber}",
            AuditActionStatus.Success,
            hospitalId: request.HospitalId,
            branchId: request.BranchId,
            cancellationToken: cancellationToken);

        return await GetClinicalRecordByIdAsync(createdId.Id, cancellationToken);
    }

    public async Task<ClinicalRecordDto> UpdateDraftClinicalRecordAsync(
        Guid id,
        UpdateClinicalRecordRequest request,
        CancellationToken cancellationToken = default)
    {
        var record = await _dbContext.ClinicalRecords
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException("ClinicalRecord", id);

        await EnsureScopeAsync(record.HospitalId, record.BranchId, record.DepartmentId, "UpdateClinicalRecord", cancellationToken);

        if (record.Status != ClinicalRecordStatus.Draft)
        {
            throw new ConflictException(
                $"Clinical record '{record.RecordNumber}' is '{record.Status}' and locked against direct overwrite. Submit an audited amendment instead.",
                "CLINICAL_RECORD_IMMUTABLE");
        }

        var now = _dateTime.UtcNow;
        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";

        record.Title = request.Title.Trim();
        record.PresentComplaints = request.PresentComplaints?.Trim();
        record.MedicalHistory = request.MedicalHistory?.Trim();
        record.SurgicalHistory = request.SurgicalHistory?.Trim();
        record.FamilyHistory = request.FamilyHistory?.Trim();
        record.ExaminationFindings = request.ExaminationFindings?.Trim();
        record.Diagnosis = request.Diagnosis?.Trim();
        record.TreatmentPlan = request.TreatmentPlan?.Trim();
        record.CurrentVersionNumber += 1;

        _dbContext.ClinicalRecordVersions.Add(CreateSnapshot(
            record, record.CurrentVersionNumber, ClinicalRecordStatus.Draft, "DraftUpdate", null, actor, now));

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "CLINICAL",
            "EMR_RECORD_UPDATE",
            "ClinicalRecord",
            record.Id.ToString(),
            $"Updated draft EMR {record.RecordNumber} (v{record.CurrentVersionNumber})",
            AuditActionStatus.Success,
            hospitalId: record.HospitalId,
            branchId: record.BranchId,
            cancellationToken: cancellationToken);

        return await GetClinicalRecordByIdAsync(record.Id, cancellationToken);
    }

    public async Task<ClinicalRecordDto> SignClinicalRecordAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var record = await _dbContext.ClinicalRecords
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException("ClinicalRecord", id);

        await EnsureScopeAsync(record.HospitalId, record.BranchId, record.DepartmentId, "SignClinicalRecord", cancellationToken);

        if (record.Status != ClinicalRecordStatus.Draft)
        {
            throw new ConflictException($"Clinical record '{record.RecordNumber}' is already '{record.Status}'.");
        }

        var now = _dateTime.UtcNow;
        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";

        record.Status = ClinicalRecordStatus.Signed;
        record.SignedAtUtc = now;
        record.SignedBy = actor;
        record.LockedAtUtc = now;
        record.CurrentVersionNumber += 1;

        _dbContext.ClinicalRecordVersions.Add(CreateSnapshot(
            record, record.CurrentVersionNumber, ClinicalRecordStatus.Signed, "Signed", null, actor, now));

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "CLINICAL",
            "EMR_RECORD_SIGN",
            "ClinicalRecord",
            record.Id.ToString(),
            $"Signed & locked EMR {record.RecordNumber} (v{record.CurrentVersionNumber})",
            AuditActionStatus.Success,
            hospitalId: record.HospitalId,
            branchId: record.BranchId,
            cancellationToken: cancellationToken);

        return await GetClinicalRecordByIdAsync(record.Id, cancellationToken);
    }

    public async Task<ClinicalRecordDto> AmendClinicalRecordAsync(
        Guid id,
        AmendClinicalRecordRequest request,
        CancellationToken cancellationToken = default)
    {
        var record = await _dbContext.ClinicalRecords
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException("ClinicalRecord", id);

        await EnsureScopeAsync(record.HospitalId, record.BranchId, record.DepartmentId, "AmendClinicalRecord", cancellationToken);

        if (record.Status == ClinicalRecordStatus.Draft)
        {
            throw new ConflictException("Draft clinical records should be updated directly before signing rather than amended.");
        }

        var now = _dateTime.UtcNow;
        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
        var reason = request.AmendmentReason.Trim();

        record.Title = request.Title.Trim();
        record.PresentComplaints = request.PresentComplaints?.Trim();
        record.MedicalHistory = request.MedicalHistory?.Trim();
        record.SurgicalHistory = request.SurgicalHistory?.Trim();
        record.FamilyHistory = request.FamilyHistory?.Trim();
        record.ExaminationFindings = request.ExaminationFindings?.Trim();
        record.Diagnosis = request.Diagnosis?.Trim();
        record.TreatmentPlan = request.TreatmentPlan?.Trim();
        record.Status = ClinicalRecordStatus.Amended;
        record.CurrentVersionNumber += 1;

        _dbContext.ClinicalRecordVersions.Add(CreateSnapshot(
            record, record.CurrentVersionNumber, ClinicalRecordStatus.Amended, "Amended", reason, actor, now));

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "CLINICAL",
            "EMR_RECORD_AMEND",
            "ClinicalRecord",
            record.Id.ToString(),
            $"Amended EMR {record.RecordNumber} to v{record.CurrentVersionNumber}. Reason: {reason}",
            AuditActionStatus.Success,
            hospitalId: record.HospitalId,
            branchId: record.BranchId,
            cancellationToken: cancellationToken);

        return await GetClinicalRecordByIdAsync(record.Id, cancellationToken);
    }

    private IQueryable<ClinicalRecord> BaseQuery() => _dbContext.ClinicalRecords
        .AsNoTracking()
        .Include(r => r.Hospital)
        .Include(r => r.Branch)
        .Include(r => r.Department)
        .Include(r => r.Patient)
        .Include(r => r.Doctor)
        .Include(r => r.Versions.OrderBy(v => v.VersionNumber));

    private async Task EnsureScopeAsync(Guid hospitalId, Guid branchId, Guid departmentId, string operation, CancellationToken ct)
    {
        await _tenantScope.EnsureHospitalAccessAsync(hospitalId, operation, ct);
        await _tenantScope.EnsureBranchAccessAsync(hospitalId, branchId, operation, ct);
        await _tenantScope.EnsureDepartmentAccessAsync(hospitalId, departmentId, operation, ct);
    }

    private static ClinicalRecordVersion CreateSnapshot(
        ClinicalRecord r, int version, ClinicalRecordStatus status, string changeType, string? reason, string actor, DateTime now) => new()
        {
            ClinicalRecordId = r.Id,
            VersionNumber = version,
            Title = r.Title,
            PresentComplaints = r.PresentComplaints,
            MedicalHistory = r.MedicalHistory,
            SurgicalHistory = r.SurgicalHistory,
            FamilyHistory = r.FamilyHistory,
            ExaminationFindings = r.ExaminationFindings,
            Diagnosis = r.Diagnosis,
            TreatmentPlan = r.TreatmentPlan,
            StatusAtVersion = status,
            ChangeType = changeType,
            AmendmentReason = reason,
            AuthoredBy = actor,
            AuthoredAtUtc = now
        };

    private static ClinicalRecordDto MapDto(ClinicalRecord r) => new()
    {
        Id = r.Id,
        HospitalId = r.HospitalId,
        HospitalName = r.Hospital.Name,
        BranchId = r.BranchId,
        BranchName = r.Branch.Name,
        DepartmentId = r.DepartmentId,
        DepartmentName = r.Department.Name,
        PatientId = r.PatientId,
        PatientRegistrationNumber = r.Patient.RegistrationNumber,
        PatientName = r.Patient.FullName,
        DoctorId = r.DoctorId,
        DoctorName = r.Doctor.FullName,
        ConsultationId = r.ConsultationId,
        AdmissionId = r.AdmissionId,
        EmergencyCaseId = r.EmergencyCaseId,
        RecordNumber = r.RecordNumber,
        RecordType = r.RecordType,
        Title = r.Title,
        PresentComplaints = r.PresentComplaints,
        MedicalHistory = r.MedicalHistory,
        SurgicalHistory = r.SurgicalHistory,
        FamilyHistory = r.FamilyHistory,
        ExaminationFindings = r.ExaminationFindings,
        Diagnosis = r.Diagnosis,
        TreatmentPlan = r.TreatmentPlan,
        CurrentVersionNumber = r.CurrentVersionNumber,
        Status = r.Status,
        SignedAtUtc = r.SignedAtUtc,
        SignedBy = r.SignedBy,
        LockedAtUtc = r.LockedAtUtc,
        CreatedAtUtc = r.CreatedAtUtc,
        Versions = r.Versions.Select(v => new ClinicalRecordVersionDto
        {
            Id = v.Id,
            VersionNumber = v.VersionNumber,
            Title = v.Title,
            PresentComplaints = v.PresentComplaints,
            MedicalHistory = v.MedicalHistory,
            SurgicalHistory = v.SurgicalHistory,
            FamilyHistory = v.FamilyHistory,
            ExaminationFindings = v.ExaminationFindings,
            Diagnosis = v.Diagnosis,
            TreatmentPlan = v.TreatmentPlan,
            StatusAtVersion = v.StatusAtVersion,
            ChangeType = v.ChangeType,
            AmendmentReason = v.AmendmentReason,
            AuthoredBy = v.AuthoredBy,
            AuthoredAtUtc = v.AuthoredAtUtc
        }).ToList()
    };
}

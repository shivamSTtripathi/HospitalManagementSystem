using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.Inpatient;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase5;

public sealed class EmergencyService : IEmergencyService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly INumberSequenceService _sequenceService;
    private readonly ITransactionExecutor _txExecutor;
    private readonly IIpdAdmissionService _admissionService;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTime;

    public EmergencyService(
        IApplicationDbContext dbContext,
        ICurrentUserService currentUser,
        ITenantScopeService tenantScope,
        INumberSequenceService sequenceService,
        ITransactionExecutor txExecutor,
        IIpdAdmissionService admissionService,
        IAuditService auditService,
        IDateTimeProvider dateTime)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _tenantScope = tenantScope;
        _sequenceService = sequenceService;
        _txExecutor = txExecutor;
        _admissionService = admissionService;
        _auditService = auditService;
        _dateTime = dateTime;
    }

    public async Task<PagedResult<EmergencyCaseDto>> GetEmergencyCasesAsync(
        EmergencyListQuery query,
        CancellationToken cancellationToken = default)
    {
        var q = BaseQuery();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(e => allowedHospitals.Contains(e.HospitalId));

            if (_currentUser.AssignedBranchIds.Count > 0)
            {
                var allowedBranches = _currentUser.AssignedBranchIds;
                q = q.Where(e => allowedBranches.Contains(e.BranchId));
            }
        }

        if (query.HospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(query.HospitalId.Value, "ListEmergencyCases", cancellationToken);
            q = q.Where(e => e.HospitalId == query.HospitalId.Value);
        }

        if (query.BranchId.HasValue) q = q.Where(e => e.BranchId == query.BranchId.Value);
        if (query.TriageCategory.HasValue) q = q.Where(e => e.TriageCategory == query.TriageCategory.Value);
        if (query.Status.HasValue) q = q.Where(e => e.Status == query.Status.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(e =>
                e.EmergencyNumber.Contains(s) ||
                e.PatientName.Contains(s) ||
                e.ChiefComplaint.Contains(s));
        }

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderBy(e => e.TriageCategory)
            .ThenByDescending(e => e.ArrivalDateTimeUtc)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<EmergencyCaseDto>
        {
            Items = items.Select(MapDto).ToList(),
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<EmergencyCaseDto> GetEmergencyCaseByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await BaseQuery().FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
            ?? throw new NotFoundException("EmergencyCase", id);

        await _tenantScope.EnsureHospitalAccessAsync(entity.HospitalId, "ViewEmergencyCase", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(entity.HospitalId, entity.BranchId, "ViewEmergencyCase", cancellationToken);
        return MapDto(entity);
    }

    public async Task<EmergencyCaseDto> RegisterEmergencyCaseAsync(
        RegisterEmergencyCaseRequest request,
        CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "RegisterEmergencyCase", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "RegisterEmergencyCase", cancellationToken);

        var createdId = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var hospital = await _dbContext.Hospitals.AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == request.HospitalId && h.IsActive, ct)
                ?? throw new NotFoundException("Hospital", request.HospitalId);

            var branch = await _dbContext.HospitalBranches.AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == request.BranchId && b.HospitalId == request.HospitalId && b.IsActive, ct)
                ?? throw new ValidationAppException(["Invalid or inactive branch."]);

            if (request.PatientId.HasValue)
            {
                var exists = await _dbContext.Patients.AsNoTracking()
                    .AnyAsync(p => p.Id == request.PatientId.Value && p.HospitalId == request.HospitalId, ct);
                if (!exists)
                    throw new NotFoundException("Patient", request.PatientId.Value);
            }

            var now = _dateTime.UtcNow;
            var dateScope = now.ToString("yyyyMMdd");
            var erNo = await _sequenceService.NextFormattedNumberAsync(
                hospital.Id, "EMERGENCY_NO", $"{hospital.Code}-ER-{dateScope}", dateScope, padWidth: 5, ct);

            var entity = new EmergencyCase
            {
                HospitalId = hospital.Id,
                BranchId = branch.Id,
                DepartmentId = request.DepartmentId,
                PatientId = request.PatientId,
                PatientName = request.PatientName.Trim(),
                ContactNumber = request.ContactNumber?.Trim(),
                EmergencyNumber = erNo,
                ArrivalDateTimeUtc = now,
                ArrivalMode = request.ArrivalMode.Trim(),
                TriageCategory = request.TriageCategory,
                ChiefComplaint = request.ChiefComplaint.Trim(),
                AssignedDoctorId = request.AssignedDoctorId,
                InitialAssessmentNotes = request.InitialAssessmentNotes?.Trim(),
                Status = EmergencyStatus.Registered
            };

            _dbContext.EmergencyCases.Add(entity);
            await _dbContext.SaveChangesAsync(ct);
            return (entity.Id, erNo);
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "EMERGENCY",
            "EMERGENCY_REGISTER",
            "EmergencyCase",
            createdId.Id.ToString(),
            $"Registered Emergency Case {createdId.erNo} (Triage: {request.TriageCategory})",
            AuditActionStatus.Success,
            hospitalId: request.HospitalId,
            branchId: request.BranchId,
            cancellationToken: cancellationToken);

        return await GetEmergencyCaseByIdAsync(createdId.Id, cancellationToken);
    }

    public async Task<EmergencyCaseDto> RecordTriageAsync(
        Guid emergencyCaseId,
        RecordTriageRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.EmergencyCases
            .FirstOrDefaultAsync(e => e.Id == emergencyCaseId, cancellationToken)
            ?? throw new NotFoundException("EmergencyCase", emergencyCaseId);

        await _tenantScope.EnsureHospitalAccessAsync(entity.HospitalId, "RecordEmergencyTriage", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(entity.HospitalId, entity.BranchId, "RecordEmergencyTriage", cancellationToken);

        if (entity.Status is EmergencyStatus.AdmittedToIpd or EmergencyStatus.Discharged or EmergencyStatus.ReferredOut)
            throw new ConflictException($"Cannot triage closed emergency case in '{entity.Status}' status.");

        var now = _dateTime.UtcNow;
        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";

        entity.TriageCategory = request.TriageLevel;
        if (entity.Status == EmergencyStatus.Registered)
            entity.Status = EmergencyStatus.Triaged;

        _dbContext.TriageAssessments.Add(new TriageAssessment
        {
            EmergencyCaseId = entity.Id,
            TriageLevel = request.TriageLevel,
            TemperatureCelsius = request.TemperatureCelsius,
            SystolicBp = request.SystolicBp,
            DiastolicBp = request.DiastolicBp,
            PulseRate = request.PulseRate,
            RespiratoryRate = request.RespiratoryRate,
            SpO2Percent = request.SpO2Percent,
            ConsciousnessLevel = request.ConsciousnessLevel.Trim(),
            AllergiesFlagged = request.AllergiesFlagged?.Trim(),
            AssessmentNotes = request.AssessmentNotes?.Trim(),
            AssessedAtUtc = now,
            AssessedBy = actor
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "EMERGENCY",
            "EMERGENCY_TRIAGE_RECORDED",
            "EmergencyCase",
            entity.Id.ToString(),
            $"Triaged {entity.EmergencyNumber} as {entity.TriageCategory}",
            AuditActionStatus.Success,
            hospitalId: entity.HospitalId,
            branchId: entity.BranchId,
            cancellationToken: cancellationToken);

        return await GetEmergencyCaseByIdAsync(entity.Id, cancellationToken);
    }

    public async Task<EmergencyCaseDto> UpdateTreatmentAsync(
        Guid emergencyCaseId,
        UpdateEmergencyTreatmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.EmergencyCases
            .FirstOrDefaultAsync(e => e.Id == emergencyCaseId, cancellationToken)
            ?? throw new NotFoundException("EmergencyCase", emergencyCaseId);

        await _tenantScope.EnsureHospitalAccessAsync(entity.HospitalId, "UpdateEmergencyTreatment", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(entity.HospitalId, entity.BranchId, "UpdateEmergencyTreatment", cancellationToken);

        if (entity.Status is EmergencyStatus.AdmittedToIpd or EmergencyStatus.Discharged or EmergencyStatus.ReferredOut)
            throw new ConflictException($"Cannot update treatment on closed emergency case in '{entity.Status}' status.");

        if (request.Status is EmergencyStatus.AdmittedToIpd or EmergencyStatus.Discharged or EmergencyStatus.ReferredOut)
            throw new ValidationAppException(["Use Admit-to-IPD or Close endpoints to finalize an emergency case."]);

        entity.AssignedDoctorId = request.AssignedDoctorId ?? entity.AssignedDoctorId;
        entity.AssignedNurseUserId = request.AssignedNurseUserId ?? entity.AssignedNurseUserId;
        entity.Status = request.Status;
        if (!string.IsNullOrWhiteSpace(request.TreatmentNotes))
            entity.TreatmentNotes = request.TreatmentNotes.Trim();

        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetEmergencyCaseByIdAsync(entity.Id, cancellationToken);
    }

    public async Task<AdmissionDto> AdmitToIpdAsync(
        Guid emergencyCaseId,
        AdmitEmergencyToIpdRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.EmergencyCases
            .FirstOrDefaultAsync(e => e.Id == emergencyCaseId, cancellationToken)
            ?? throw new NotFoundException("EmergencyCase", emergencyCaseId);

        await _tenantScope.EnsureHospitalAccessAsync(entity.HospitalId, "AdmitEmergencyToIpd", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(entity.HospitalId, entity.BranchId, "AdmitEmergencyToIpd", cancellationToken);

        if (entity.Status is EmergencyStatus.AdmittedToIpd or EmergencyStatus.Discharged or EmergencyStatus.ReferredOut)
            throw new ConflictException($"Emergency case '{entity.EmergencyNumber}' is already closed/admitted.");

        var patientId = request.PatientId ?? entity.PatientId
            ?? throw new ValidationAppException(["A linked PatientId is required before converting an emergency case to an IPD admission."]);

        var admission = await _admissionService.CreateAdmissionAsync(new CreateAdmissionRequest
        {
            HospitalId = entity.HospitalId,
            BranchId = entity.BranchId,
            DepartmentId = request.DepartmentId,
            DoctorId = request.DoctorId,
            PatientId = patientId,
            EmergencyCaseId = entity.Id,
            AdmissionType = AdmissionType.Emergency,
            InitialBedId = request.InitialBedId,
            AutoApproveIfAuthorized = true,
            AdmittingDiagnosis = request.AdmittingDiagnosis,
            AdmissionNotes = request.AdmissionNotes
        }, cancellationToken);

        entity.PatientId = patientId;
        entity.LinkedAdmissionId = admission.Id;
        entity.Status = EmergencyStatus.AdmittedToIpd;
        entity.ClosedAtUtc = _dateTime.UtcNow;
        entity.OutcomeNotes = $"Converted to IPD admission {admission.AdmissionNumber}";
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "EMERGENCY",
            "EMERGENCY_ADMITTED_IPD",
            "EmergencyCase",
            entity.Id.ToString(),
            $"Converted emergency {entity.EmergencyNumber} to IPD {admission.AdmissionNumber}",
            AuditActionStatus.Success,
            hospitalId: entity.HospitalId,
            branchId: entity.BranchId,
            cancellationToken: cancellationToken);

        return admission;
    }

    public async Task<EmergencyCaseDto> CloseEmergencyCaseAsync(
        Guid emergencyCaseId,
        CloseEmergencyCaseRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.EmergencyCases
            .FirstOrDefaultAsync(e => e.Id == emergencyCaseId, cancellationToken)
            ?? throw new NotFoundException("EmergencyCase", emergencyCaseId);

        await _tenantScope.EnsureHospitalAccessAsync(entity.HospitalId, "CloseEmergencyCase", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(entity.HospitalId, entity.BranchId, "CloseEmergencyCase", cancellationToken);

        if (entity.Status is EmergencyStatus.AdmittedToIpd or EmergencyStatus.Discharged or EmergencyStatus.ReferredOut)
            throw new ConflictException($"Emergency case '{entity.EmergencyNumber}' is already closed.");

        entity.Status = request.OutcomeStatus;
        entity.OutcomeNotes = request.OutcomeNotes.Trim();
        entity.ClosedAtUtc = _dateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "EMERGENCY",
            "EMERGENCY_CLOSED",
            "EmergencyCase",
            entity.Id.ToString(),
            $"Closed emergency {entity.EmergencyNumber} with outcome {entity.Status}",
            AuditActionStatus.Success,
            hospitalId: entity.HospitalId,
            branchId: entity.BranchId,
            cancellationToken: cancellationToken);

        return await GetEmergencyCaseByIdAsync(entity.Id, cancellationToken);
    }

    private IQueryable<EmergencyCase> BaseQuery() => _dbContext.EmergencyCases
        .AsNoTracking()
        .Include(e => e.Hospital)
        .Include(e => e.Branch)
        .Include(e => e.Department)
        .Include(e => e.Patient)
        .Include(e => e.AssignedDoctor)
        .Include(e => e.TriageAssessments.OrderByDescending(t => t.AssessedAtUtc));

    private static EmergencyCaseDto MapDto(EmergencyCase e) => new()
    {
        Id = e.Id,
        HospitalId = e.HospitalId,
        HospitalName = e.Hospital.Name,
        BranchId = e.BranchId,
        BranchName = e.Branch.Name,
        DepartmentId = e.DepartmentId,
        DepartmentName = e.Department?.Name,
        PatientId = e.PatientId,
        PatientRegistrationNumber = e.Patient?.RegistrationNumber,
        PatientName = e.PatientName,
        ContactNumber = e.ContactNumber,
        EmergencyNumber = e.EmergencyNumber,
        ArrivalDateTimeUtc = e.ArrivalDateTimeUtc,
        ArrivalMode = e.ArrivalMode,
        TriageCategory = e.TriageCategory,
        ChiefComplaint = e.ChiefComplaint,
        AssignedDoctorId = e.AssignedDoctorId,
        AssignedDoctorName = e.AssignedDoctor?.FullName,
        AssignedNurseUserId = e.AssignedNurseUserId,
        InitialAssessmentNotes = e.InitialAssessmentNotes,
        TreatmentNotes = e.TreatmentNotes,
        Status = e.Status,
        LinkedAdmissionId = e.LinkedAdmissionId,
        OutcomeNotes = e.OutcomeNotes,
        ClosedAtUtc = e.ClosedAtUtc,
        TriageAssessments = e.TriageAssessments.Select(t => new TriageAssessmentDto
        {
            Id = t.Id,
            TriageLevel = t.TriageLevel,
            TemperatureCelsius = t.TemperatureCelsius,
            SystolicBp = t.SystolicBp,
            DiastolicBp = t.DiastolicBp,
            PulseRate = t.PulseRate,
            RespiratoryRate = t.RespiratoryRate,
            SpO2Percent = t.SpO2Percent,
            ConsciousnessLevel = t.ConsciousnessLevel,
            AllergiesFlagged = t.AllergiesFlagged,
            AssessmentNotes = t.AssessmentNotes,
            AssessedAtUtc = t.AssessedAtUtc,
            AssessedBy = t.AssessedBy
        }).ToList()
    };
}

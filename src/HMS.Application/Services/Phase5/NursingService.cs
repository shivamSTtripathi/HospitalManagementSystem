using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.Inpatient;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase5;

public sealed class NursingService : INursingService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTime;

    public NursingService(
        IApplicationDbContext dbContext,
        ICurrentUserService currentUser,
        ITenantScopeService tenantScope,
        IAuditService auditService,
        IDateTimeProvider dateTime)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _tenantScope = tenantScope;
        _auditService = auditService;
        _dateTime = dateTime;
    }

    public async Task<IReadOnlyList<NursingAssignmentDto>> GetNursingAssignmentsAsync(Guid admissionId, CancellationToken cancellationToken = default)
    {
        var admission = await LoadScopedAdmissionAsync(admissionId, "ViewNursingAssignments", cancellationToken);
        return await _dbContext.NursingAssignments.AsNoTracking()
            .Where(n => n.AdmissionId == admission.Id)
            .OrderByDescending(n => n.AssignedFromUtc)
            .Select(n => new NursingAssignmentDto
            {
                Id = n.Id,
                AdmissionId = n.AdmissionId,
                NurseUserId = n.NurseUserId,
                NurseName = n.NurseName,
                ShiftName = n.ShiftName,
                AssignedFromUtc = n.AssignedFromUtc,
                AssignedToUtc = n.AssignedToUtc,
                IsActive = n.IsActive,
                HandoverNotes = n.HandoverNotes
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<NursingAssignmentDto> AssignNurseAsync(Guid admissionId, AssignNurseRequest request, CancellationToken cancellationToken = default)
    {
        var admission = await LoadScopedAdmissionAsync(admissionId, "AssignNurse", cancellationToken);
        if (admission.Status is AdmissionStatus.Discharged or AdmissionStatus.Cancelled)
            throw new ConflictException("Cannot assign nurses to a closed admission.");

        var entity = new NursingAssignment
        {
            HospitalId = admission.HospitalId,
            AdmissionId = admission.Id,
            NurseUserId = request.NurseUserId,
            NurseName = request.NurseName.Trim(),
            ShiftName = request.ShiftName.Trim(),
            AssignedFromUtc = _dateTime.UtcNow,
            IsActive = true,
            HandoverNotes = request.HandoverNotes?.Trim()
        };

        _dbContext.NursingAssignments.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "NURSING",
            "NURSE_ASSIGNED",
            "NursingAssignment",
            entity.Id.ToString(),
            $"Assigned nurse {entity.NurseName} ({entity.ShiftName}) to admission {admission.AdmissionNumber}",
            AuditActionStatus.Success,
            hospitalId: admission.HospitalId,
            branchId: admission.BranchId,
            cancellationToken: cancellationToken);

        return new NursingAssignmentDto
        {
            Id = entity.Id,
            AdmissionId = entity.AdmissionId,
            NurseUserId = entity.NurseUserId,
            NurseName = entity.NurseName,
            ShiftName = entity.ShiftName,
            AssignedFromUtc = entity.AssignedFromUtc,
            IsActive = entity.IsActive,
            HandoverNotes = entity.HandoverNotes
        };
    }

    public async Task<IReadOnlyList<NursingVitalRecordDto>> GetVitalsAsync(Guid admissionId, CancellationToken cancellationToken = default)
    {
        var admission = await LoadScopedAdmissionAsync(admissionId, "ViewNursingVitals", cancellationToken);
        return await _dbContext.NursingVitalRecords.AsNoTracking()
            .Where(v => v.AdmissionId == admission.Id)
            .OrderByDescending(v => v.RecordedAtUtc)
            .Select(v => new NursingVitalRecordDto
            {
                Id = v.Id,
                AdmissionId = v.AdmissionId,
                RecordedAtUtc = v.RecordedAtUtc,
                TemperatureCelsius = v.TemperatureCelsius,
                SystolicBp = v.SystolicBp,
                DiastolicBp = v.DiastolicBp,
                PulseRate = v.PulseRate,
                RespiratoryRate = v.RespiratoryRate,
                SpO2Percent = v.SpO2Percent,
                IntakeMl = v.IntakeMl,
                OutputMl = v.OutputMl,
                PainScore = v.PainScore,
                FallRiskLevel = v.FallRiskLevel,
                RecordedBy = v.RecordedBy
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<NursingVitalRecordDto> RecordVitalsAsync(Guid admissionId, RecordNursingVitalsRequest request, CancellationToken cancellationToken = default)
    {
        var admission = await LoadScopedAdmissionAsync(admissionId, "RecordNursingVitals", cancellationToken);
        if (admission.Status is AdmissionStatus.Discharged or AdmissionStatus.Cancelled)
            throw new ConflictException("Cannot record nursing vitals on a closed admission.");

        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
        var entity = new NursingVitalRecord
        {
            HospitalId = admission.HospitalId,
            AdmissionId = admission.Id,
            PatientId = admission.PatientId,
            RecordedAtUtc = _dateTime.UtcNow,
            TemperatureCelsius = request.TemperatureCelsius,
            SystolicBp = request.SystolicBp,
            DiastolicBp = request.DiastolicBp,
            PulseRate = request.PulseRate,
            RespiratoryRate = request.RespiratoryRate,
            SpO2Percent = request.SpO2Percent,
            IntakeMl = request.IntakeMl,
            OutputMl = request.OutputMl,
            PainScore = request.PainScore,
            FallRiskLevel = request.FallRiskLevel?.Trim(),
            RecordedBy = actor
        };

        _dbContext.NursingVitalRecords.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new NursingVitalRecordDto
        {
            Id = entity.Id,
            AdmissionId = entity.AdmissionId,
            RecordedAtUtc = entity.RecordedAtUtc,
            TemperatureCelsius = entity.TemperatureCelsius,
            SystolicBp = entity.SystolicBp,
            DiastolicBp = entity.DiastolicBp,
            PulseRate = entity.PulseRate,
            RespiratoryRate = entity.RespiratoryRate,
            SpO2Percent = entity.SpO2Percent,
            IntakeMl = entity.IntakeMl,
            OutputMl = entity.OutputMl,
            PainScore = entity.PainScore,
            FallRiskLevel = entity.FallRiskLevel,
            RecordedBy = entity.RecordedBy
        };
    }

    public async Task<IReadOnlyList<NursingNoteDto>> GetNursingNotesAsync(Guid admissionId, CancellationToken cancellationToken = default)
    {
        var admission = await LoadScopedAdmissionAsync(admissionId, "ViewNursingNotes", cancellationToken);
        return await _dbContext.NursingNotes.AsNoTracking()
            .Where(n => n.AdmissionId == admission.Id)
            .OrderByDescending(n => n.RecordedAtUtc)
            .Select(n => new NursingNoteDto
            {
                Id = n.Id,
                AdmissionId = n.AdmissionId,
                NoteCategory = n.NoteCategory,
                Notes = n.Notes,
                RecordedAtUtc = n.RecordedAtUtc,
                RecordedBy = n.RecordedBy
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<NursingNoteDto> AddNursingNoteAsync(Guid admissionId, CreateNursingNoteRequest request, CancellationToken cancellationToken = default)
    {
        var admission = await LoadScopedAdmissionAsync(admissionId, "AddNursingNote", cancellationToken);
        if (admission.Status is AdmissionStatus.Discharged or AdmissionStatus.Cancelled)
            throw new ConflictException("Cannot record nursing notes on a closed admission.");

        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
        var entity = new NursingNote
        {
            HospitalId = admission.HospitalId,
            AdmissionId = admission.Id,
            PatientId = admission.PatientId,
            NoteCategory = request.NoteCategory.Trim(),
            Notes = request.Notes.Trim(),
            RecordedAtUtc = _dateTime.UtcNow,
            RecordedBy = actor
        };

        _dbContext.NursingNotes.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new NursingNoteDto
        {
            Id = entity.Id,
            AdmissionId = entity.AdmissionId,
            NoteCategory = entity.NoteCategory,
            Notes = entity.Notes,
            RecordedAtUtc = entity.RecordedAtUtc,
            RecordedBy = entity.RecordedBy
        };
    }

    public async Task<IReadOnlyList<MarRecordDto>> GetMarRecordsAsync(Guid admissionId, CancellationToken cancellationToken = default)
    {
        var admission = await LoadScopedAdmissionAsync(admissionId, "ViewMAR", cancellationToken);
        return await _dbContext.MedicationAdministrationRecords.AsNoTracking()
            .Where(m => m.AdmissionId == admission.Id)
            .OrderByDescending(m => m.ScheduledTimeUtc)
            .Select(m => new MarRecordDto
            {
                Id = m.Id,
                AdmissionId = m.AdmissionId,
                PrescriptionItemId = m.PrescriptionItemId,
                MedicationName = m.MedicationName,
                Dosage = m.Dosage,
                Route = m.Route,
                ScheduledTimeUtc = m.ScheduledTimeUtc,
                AdministeredAtUtc = m.AdministeredAtUtc,
                Status = m.Status,
                AdministeredBy = m.AdministeredBy,
                Notes = m.Notes
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<MarRecordDto> ScheduleMarAsync(Guid admissionId, ScheduleMarRequest request, CancellationToken cancellationToken = default)
    {
        var admission = await LoadScopedAdmissionAsync(admissionId, "ScheduleMAR", cancellationToken);
        if (admission.Status is AdmissionStatus.Discharged or AdmissionStatus.Cancelled)
            throw new ConflictException("Cannot schedule medication administration on a closed admission.");

        var entity = new MedicationAdministrationRecord
        {
            HospitalId = admission.HospitalId,
            AdmissionId = admission.Id,
            PatientId = admission.PatientId,
            PrescriptionItemId = request.PrescriptionItemId,
            MedicationName = request.MedicationName.Trim(),
            Dosage = request.Dosage.Trim(),
            Route = request.Route.Trim(),
            ScheduledTimeUtc = request.ScheduledTimeUtc ?? _dateTime.UtcNow,
            Status = MarStatus.Scheduled,
            Notes = request.Notes?.Trim()
        };

        _dbContext.MedicationAdministrationRecords.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new MarRecordDto
        {
            Id = entity.Id,
            AdmissionId = entity.AdmissionId,
            PrescriptionItemId = entity.PrescriptionItemId,
            MedicationName = entity.MedicationName,
            Dosage = entity.Dosage,
            Route = entity.Route,
            ScheduledTimeUtc = entity.ScheduledTimeUtc,
            Status = entity.Status,
            Notes = entity.Notes
        };
    }

    public async Task<MarRecordDto> ExecuteMarAsync(Guid marId, ExecuteMarRequest request, CancellationToken cancellationToken = default)
    {
        var mar = await _dbContext.MedicationAdministrationRecords
            .FirstOrDefaultAsync(m => m.Id == marId, cancellationToken)
            ?? throw new NotFoundException("MedicationAdministrationRecord", marId);

        var admission = await LoadScopedAdmissionAsync(mar.AdmissionId, "ExecuteMAR", cancellationToken);
        if (admission.Status is AdmissionStatus.Discharged or AdmissionStatus.Cancelled)
            throw new ConflictException("Cannot administer medications on a closed admission.");

        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
        mar.Status = request.Status;
        mar.AdministeredAtUtc = request.Status == MarStatus.Administered ? _dateTime.UtcNow : null;
        mar.AdministeredBy = actor;
        if (!string.IsNullOrWhiteSpace(request.Notes))
            mar.Notes = request.Notes.Trim();

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "NURSING",
            "MAR_UPDATED",
            "MedicationAdministrationRecord",
            mar.Id.ToString(),
            $"Recorded MAR '{mar.MedicationName}' status '{mar.Status}' for admission {admission.AdmissionNumber}",
            AuditActionStatus.Success,
            hospitalId: admission.HospitalId,
            branchId: admission.BranchId,
            cancellationToken: cancellationToken);

        return new MarRecordDto
        {
            Id = mar.Id,
            AdmissionId = mar.AdmissionId,
            PrescriptionItemId = mar.PrescriptionItemId,
            MedicationName = mar.MedicationName,
            Dosage = mar.Dosage,
            Route = mar.Route,
            ScheduledTimeUtc = mar.ScheduledTimeUtc,
            AdministeredAtUtc = mar.AdministeredAtUtc,
            Status = mar.Status,
            AdministeredBy = mar.AdministeredBy,
            Notes = mar.Notes
        };
    }

    private async Task<Admission> LoadScopedAdmissionAsync(Guid admissionId, string operation, CancellationToken ct)
    {
        var admission = await _dbContext.Admissions.AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == admissionId, ct)
            ?? throw new NotFoundException("Admission", admissionId);

        await _tenantScope.EnsureHospitalAccessAsync(admission.HospitalId, operation, ct);
        await _tenantScope.EnsureBranchAccessAsync(admission.HospitalId, admission.BranchId, operation, ct);
        await _tenantScope.EnsureDepartmentAccessAsync(admission.HospitalId, admission.DepartmentId, operation, ct);
        return admission;
    }
}

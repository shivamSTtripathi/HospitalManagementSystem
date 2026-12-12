using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.Clinical;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase5;

public sealed class PrescriptionService : IPrescriptionService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly INumberSequenceService _sequenceService;
    private readonly ITransactionExecutor _txExecutor;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTime;

    public PrescriptionService(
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

    public async Task<PagedResult<PrescriptionDto>> GetPrescriptionsAsync(
        PrescriptionListQuery query,
        CancellationToken cancellationToken = default)
    {
        var q = BaseQuery();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(p => allowedHospitals.Contains(p.HospitalId));

            if (_currentUser.AssignedBranchIds.Count > 0)
            {
                var allowedBranches = _currentUser.AssignedBranchIds;
                q = q.Where(p => allowedBranches.Contains(p.BranchId));
            }

            if (_currentUser.AssignedDepartmentIds.Count > 0)
            {
                var allowedDepts = _currentUser.AssignedDepartmentIds;
                q = q.Where(p => allowedDepts.Contains(p.DepartmentId));
            }
        }

        if (query.HospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(query.HospitalId.Value, "ListPrescriptions", cancellationToken);
            q = q.Where(p => p.HospitalId == query.HospitalId.Value);
        }

        if (query.PatientId.HasValue) q = q.Where(p => p.PatientId == query.PatientId.Value);
        if (query.DoctorId.HasValue) q = q.Where(p => p.DoctorId == query.DoctorId.Value);
        if (query.AdmissionId.HasValue) q = q.Where(p => p.AdmissionId == query.AdmissionId.Value);
        if (query.Status.HasValue) q = q.Where(p => p.Status == query.Status.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(p =>
                p.PrescriptionNumber.Contains(s) ||
                p.Patient.FullName.Contains(s) ||
                p.Patient.RegistrationNumber.Contains(s));
        }

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(p => p.PrescribedAtUtc)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<PrescriptionDto>
        {
            Items = items.Select(MapDto).ToList(),
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<PrescriptionDto> GetPrescriptionByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await BaseQuery().FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException("Prescription", id);

        await EnsureScopeAsync(entity.HospitalId, entity.BranchId, entity.DepartmentId, "ViewPrescription", cancellationToken);
        return MapDto(entity);
    }

    public async Task<PrescriptionDto> CreatePrescriptionAsync(
        CreatePrescriptionRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureScopeAsync(request.HospitalId, request.BranchId, request.DepartmentId, "CreatePrescription", cancellationToken);

        var warningMatches = await DetectAllergyMatchesAsync(
            request.PatientId,
            request.Items.Select(i => (i.MedicineName, i.GenericName)),
            cancellationToken);

        if (warningMatches.Count > 0 && !request.AcknowledgeAllergyWarnings)
        {
            throw new ConflictException(
                $"Allergy safety warning: prescribed medicines conflict with documented patient allergies [{string.Join(", ", warningMatches)}]. Explicit acknowledgment is required.",
                "ALLERGY_WARNING_UNACKNOWLEDGED");
        }

        var createdId = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var hospital = await _dbContext.Hospitals.AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == request.HospitalId && h.IsActive, ct)
                ?? throw new NotFoundException("Hospital", request.HospitalId);

            var branch = await _dbContext.HospitalBranches.AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == request.BranchId && b.HospitalId == request.HospitalId && b.IsActive, ct)
                ?? throw new ValidationAppException(["Invalid or inactive branch."]);

            var dept = await _dbContext.Departments.AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == request.DepartmentId && d.HospitalId == request.HospitalId && d.IsActive, ct)
                ?? throw new ValidationAppException(["Invalid or inactive department."]);

            var patient = await _dbContext.Patients.AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == request.PatientId && p.HospitalId == request.HospitalId && p.IsActive, ct)
                ?? throw new NotFoundException("Patient", request.PatientId);

            var doctor = await _dbContext.Doctors.AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == request.DoctorId && d.HospitalId == request.HospitalId && d.IsActive, ct)
                ?? throw new NotFoundException("Doctor", request.DoctorId);

            var now = _dateTime.UtcNow;
            var dateScope = now.ToString("yyyyMMdd");
            var rxNo = await _sequenceService.NextFormattedNumberAsync(
                hospital.Id, "PRESCRIPTION_NO", $"{hospital.Code}-RX-{dateScope}", dateScope, padWidth: 5, ct);

            var rx = new Prescription
            {
                HospitalId = hospital.Id,
                BranchId = branch.Id,
                DepartmentId = dept.Id,
                PatientId = patient.Id,
                DoctorId = doctor.Id,
                ConsultationId = request.ConsultationId,
                AdmissionId = request.AdmissionId,
                EmergencyCaseId = request.EmergencyCaseId,
                PrescriptionNumber = rxNo,
                PrescribedAtUtc = now,
                Status = PrescriptionStatus.Draft,
                AllergyWarningAcknowledged = warningMatches.Count > 0 && request.AcknowledgeAllergyWarnings,
                WarningSummary = warningMatches.Count > 0 ? $"Acknowledged allergies: {string.Join(", ", warningMatches)}" : null,
                Notes = request.Notes?.Trim()
            };

            foreach (var item in request.Items)
            {
                rx.Items.Add(new PrescriptionItem
                {
                    PrescriptionId = rx.Id,
                    MedicineName = item.MedicineName.Trim(),
                    GenericName = item.GenericName?.Trim(),
                    Strength = item.Strength?.Trim(),
                    DosageForm = item.DosageForm.Trim(),
                    Dosage = item.Dosage.Trim(),
                    Route = item.Route.Trim(),
                    Frequency = item.Frequency.Trim(),
                    DurationDays = item.DurationDays,
                    Quantity = item.Quantity,
                    Instructions = item.Instructions?.Trim()
                });
            }

            _dbContext.Prescriptions.Add(rx);
            await _dbContext.SaveChangesAsync(ct);

            return (rx.Id, rxNo);
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "PRESCRIPTIONS",
            "PRESCRIPTION_CREATE",
            "Prescription",
            createdId.Id.ToString(),
            $"Created electronic prescription {createdId.rxNo} ({request.Items.Count} item(s))",
            AuditActionStatus.Success,
            hospitalId: request.HospitalId,
            branchId: request.BranchId,
            cancellationToken: cancellationToken);

        return await GetPrescriptionByIdAsync(createdId.Id, cancellationToken);
    }

    public async Task<PrescriptionDto> ApprovePrescriptionAsync(
        Guid id,
        ApprovePrescriptionRequest? request,
        CancellationToken cancellationToken = default)
    {
        var rx = await _dbContext.Prescriptions
            .Include(p => p.Items)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException("Prescription", id);

        await EnsureScopeAsync(rx.HospitalId, rx.BranchId, rx.DepartmentId, "ApprovePrescription", cancellationToken);

        if (rx.Status != PrescriptionStatus.Draft)
            throw new ConflictException($"Prescription '{rx.PrescriptionNumber}' is already '{rx.Status}'.");

        var warningMatches = await DetectAllergyMatchesAsync(
            rx.PatientId,
            rx.Items.Select(i => (i.MedicineName, i.GenericName)),
            cancellationToken);

        var acknowledged = rx.AllergyWarningAcknowledged || (request?.AcknowledgeAllergyWarnings ?? false);
        if (warningMatches.Count > 0 && !acknowledged)
        {
            throw new ConflictException(
                $"Cannot approve prescription: active allergies match [{string.Join(", ", warningMatches)}]. Acknowledge warning explicitly.",
                "ALLERGY_WARNING_UNACKNOWLEDGED");
        }

        var now = _dateTime.UtcNow;
        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";

        rx.Status = PrescriptionStatus.Approved;
        rx.ApprovedAtUtc = now;
        rx.ApprovedBy = actor;
        if (warningMatches.Count > 0)
        {
            rx.AllergyWarningAcknowledged = true;
            rx.WarningSummary = $"Approved with acknowledged allergies: {string.Join(", ", warningMatches)}";
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "PRESCRIPTIONS",
            "PRESCRIPTION_APPROVE",
            "Prescription",
            rx.Id.ToString(),
            $"Approved prescription {rx.PrescriptionNumber}",
            AuditActionStatus.Success,
            hospitalId: rx.HospitalId,
            branchId: rx.BranchId,
            cancellationToken: cancellationToken);

        return await GetPrescriptionByIdAsync(rx.Id, cancellationToken);
    }

    public async Task<PrescriptionDto> CancelPrescriptionAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var rx = await _dbContext.Prescriptions
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException("Prescription", id);

        await EnsureScopeAsync(rx.HospitalId, rx.BranchId, rx.DepartmentId, "CancelPrescription", cancellationToken);

        if (rx.Status is PrescriptionStatus.Dispensed or PrescriptionStatus.Cancelled)
            throw new ConflictException($"Cannot cancel a prescription in '{rx.Status}' status.");

        rx.Status = PrescriptionStatus.Cancelled;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "PRESCRIPTIONS",
            "PRESCRIPTION_CANCEL",
            "Prescription",
            rx.Id.ToString(),
            $"Cancelled prescription {rx.PrescriptionNumber}",
            AuditActionStatus.Success,
            hospitalId: rx.HospitalId,
            branchId: rx.BranchId,
            cancellationToken: cancellationToken);

        return await GetPrescriptionByIdAsync(rx.Id, cancellationToken);
    }

    private async Task<List<string>> DetectAllergyMatchesAsync(
        Guid patientId,
        IEnumerable<(string MedicineName, string? GenericName)> items,
        CancellationToken ct)
    {
        var activeAllergies = await _dbContext.PatientAllergies.AsNoTracking()
            .Where(a => a.PatientId == patientId && a.IsActive)
            .ToListAsync(ct);

        if (activeAllergies.Count == 0)
            return [];

        var matches = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (med, generic) in items)
        {
            foreach (var allergy in activeAllergies)
            {
                if (med.Contains(allergy.Allergen, StringComparison.OrdinalIgnoreCase) ||
                    (!string.IsNullOrWhiteSpace(generic) && generic.Contains(allergy.Allergen, StringComparison.OrdinalIgnoreCase)) ||
                    allergy.Allergen.Contains(med, StringComparison.OrdinalIgnoreCase))
                {
                    matches.Add($"{allergy.Allergen} ({allergy.Severity}) vs {med}");
                }
            }
        }

        return matches.ToList();
    }

    private IQueryable<Prescription> BaseQuery() => _dbContext.Prescriptions
        .AsNoTracking()
        .Include(p => p.Hospital)
        .Include(p => p.Branch)
        .Include(p => p.Department)
        .Include(p => p.Patient)
        .Include(p => p.Doctor)
        .Include(p => p.Items);

    private async Task EnsureScopeAsync(Guid hospitalId, Guid branchId, Guid departmentId, string operation, CancellationToken ct)
    {
        await _tenantScope.EnsureHospitalAccessAsync(hospitalId, operation, ct);
        await _tenantScope.EnsureBranchAccessAsync(hospitalId, branchId, operation, ct);
        await _tenantScope.EnsureDepartmentAccessAsync(hospitalId, departmentId, operation, ct);
    }

    private static PrescriptionDto MapDto(Prescription p) => new()
    {
        Id = p.Id,
        HospitalId = p.HospitalId,
        HospitalName = p.Hospital.Name,
        BranchId = p.BranchId,
        BranchName = p.Branch.Name,
        DepartmentId = p.DepartmentId,
        DepartmentName = p.Department.Name,
        PatientId = p.PatientId,
        PatientRegistrationNumber = p.Patient.RegistrationNumber,
        PatientName = p.Patient.FullName,
        DoctorId = p.DoctorId,
        DoctorName = p.Doctor.FullName,
        ConsultationId = p.ConsultationId,
        AdmissionId = p.AdmissionId,
        EmergencyCaseId = p.EmergencyCaseId,
        PrescriptionNumber = p.PrescriptionNumber,
        PrescribedAtUtc = p.PrescribedAtUtc,
        Status = p.Status,
        AllergyWarningAcknowledged = p.AllergyWarningAcknowledged,
        WarningSummary = p.WarningSummary,
        Notes = p.Notes,
        ApprovedAtUtc = p.ApprovedAtUtc,
        ApprovedBy = p.ApprovedBy,
        Items = p.Items.Select(i => new PrescriptionItemDto
        {
            Id = i.Id,
            MedicineName = i.MedicineName,
            GenericName = i.GenericName,
            Strength = i.Strength,
            DosageForm = i.DosageForm,
            Dosage = i.Dosage,
            Route = i.Route,
            Frequency = i.Frequency,
            DurationDays = i.DurationDays,
            Quantity = i.Quantity,
            Instructions = i.Instructions,
            DispensedQuantity = i.DispensedQuantity
        }).ToList()
    };
}

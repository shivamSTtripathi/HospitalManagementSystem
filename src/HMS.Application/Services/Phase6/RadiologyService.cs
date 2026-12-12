using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.Diagnostics;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase6;

public sealed class RadiologyService : IRadiologyService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly INumberSequenceService _sequenceService;
    private readonly ITransactionExecutor _txExecutor;
    private readonly IPacsDicomAdapter _pacsAdapter;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTime;

    public RadiologyService(
        IApplicationDbContext dbContext,
        ICurrentUserService currentUser,
        ITenantScopeService tenantScope,
        INumberSequenceService sequenceService,
        ITransactionExecutor txExecutor,
        IPacsDicomAdapter pacsAdapter,
        IAuditService auditService,
        IDateTimeProvider dateTime)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _tenantScope = tenantScope;
        _sequenceService = sequenceService;
        _txExecutor = txExecutor;
        _pacsAdapter = pacsAdapter;
        _auditService = auditService;
        _dateTime = dateTime;
    }

    public async Task<IReadOnlyList<RadiologyServiceMasterDto>> GetServicesAsync(
        Guid? hospitalId,
        string? modality,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var q = _dbContext.RadiologyServiceMasters.AsNoTracking().AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(s => allowedHospitals.Contains(s.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListRadiologyServices", cancellationToken);
            q = q.Where(s => s.HospitalId == hospitalId.Value);
        }

        if (!string.IsNullOrWhiteSpace(modality))
            q = q.Where(s => s.Modality == modality.Trim());

        if (isActive.HasValue)
            q = q.Where(s => s.IsActive == isActive.Value);

        return await q
            .OrderBy(s => s.Modality)
            .ThenBy(s => s.Name)
            .Select(s => new RadiologyServiceMasterDto
            {
                Id = s.Id,
                HospitalId = s.HospitalId,
                Code = s.Code,
                Name = s.Name,
                Modality = s.Modality,
                BodyPart = s.BodyPart,
                Price = s.Price,
                ContrastRequired = s.ContrastRequired,
                PreparationInstructions = s.PreparationInstructions,
                EstimatedMinutes = s.EstimatedMinutes,
                IsActive = s.IsActive
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<RadiologyServiceMasterDto> CreateServiceAsync(
        CreateRadiologyServiceRequest request,
        CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateRadiologyService", cancellationToken);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _dbContext.RadiologyServiceMasters.AnyAsync(s => s.HospitalId == request.HospitalId && s.Code == code, cancellationToken))
            throw new ConflictException($"Radiology service code '{code}' already exists in this hospital.", "DUPLICATE_RADIOLOGY_SERVICE_CODE");

        var entity = new RadiologyServiceMaster
        {
            HospitalId = request.HospitalId,
            Code = code,
            Name = request.Name.Trim(),
            Modality = request.Modality.Trim(),
            BodyPart = request.BodyPart?.Trim(),
            Price = request.Price,
            ContrastRequired = request.ContrastRequired,
            PreparationInstructions = request.PreparationInstructions?.Trim(),
            EstimatedMinutes = request.EstimatedMinutes,
            IsActive = true
        };

        _dbContext.RadiologyServiceMasters.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "RADIOLOGY",
            "RADIOLOGY_SERVICE_CREATE",
            "RadiologyServiceMaster",
            entity.Id.ToString(),
            $"Configured radiology service {entity.Code} ({entity.Modality}: {entity.Name})",
            AuditActionStatus.Success,
            hospitalId: entity.HospitalId,
            cancellationToken: cancellationToken);

        return new RadiologyServiceMasterDto
        {
            Id = entity.Id,
            HospitalId = entity.HospitalId,
            Code = entity.Code,
            Name = entity.Name,
            Modality = entity.Modality,
            BodyPart = entity.BodyPart,
            Price = entity.Price,
            ContrastRequired = entity.ContrastRequired,
            PreparationInstructions = entity.PreparationInstructions,
            EstimatedMinutes = entity.EstimatedMinutes,
            IsActive = entity.IsActive
        };
    }

    public async Task<PagedResult<RadiologyOrderDto>> GetOrdersAsync(RadiologyOrderListQuery query, CancellationToken cancellationToken = default)
    {
        var q = BaseOrderQuery();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(o => allowedHospitals.Contains(o.HospitalId));

            if (_currentUser.AssignedBranchIds.Count > 0)
            {
                var allowedBranches = _currentUser.AssignedBranchIds;
                q = q.Where(o => allowedBranches.Contains(o.BranchId));
            }
        }

        if (query.HospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(query.HospitalId.Value, "ListRadiologyOrders", cancellationToken);
            q = q.Where(o => o.HospitalId == query.HospitalId.Value);
        }

        if (query.BranchId.HasValue) q = q.Where(o => o.BranchId == query.BranchId.Value);
        if (query.PatientId.HasValue) q = q.Where(o => o.PatientId == query.PatientId.Value);
        if (!string.IsNullOrWhiteSpace(query.Modality)) q = q.Where(o => o.Modality == query.Modality.Trim());
        if (query.Status.HasValue) q = q.Where(o => o.Status == query.Status.Value);
        if (query.Priority.HasValue) q = q.Where(o => o.Priority == query.Priority.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(o =>
                o.OrderNumber.Contains(s) ||
                o.AccessionNumber.Contains(s) ||
                o.ProcedureName.Contains(s) ||
                o.Patient.FullName.Contains(s));
        }

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(o => o.Priority)
            .ThenByDescending(o => o.OrderedAtUtc)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<RadiologyOrderDto>
        {
            Items = items.Select(MapOrderDto).ToList(),
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<RadiologyOrderDto> GetOrderByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var order = await BaseOrderQuery().FirstOrDefaultAsync(o => o.Id == id, cancellationToken)
            ?? throw new NotFoundException("RadiologyOrder", id);

        await EnsureScopeAsync(order.HospitalId, order.BranchId, "ViewRadiologyOrder", cancellationToken);
        return MapOrderDto(order);
    }

    public async Task<RadiologyOrderDto> CreateOrderAsync(CreateRadiologyOrderRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateRadiologyOrder", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "CreateRadiologyOrder", cancellationToken);

        var created = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var hospital = await _dbContext.Hospitals.AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == request.HospitalId && h.IsActive, ct)
                ?? throw new NotFoundException("Hospital", request.HospitalId);

            if (!await _dbContext.HospitalBranches.AnyAsync(b => b.Id == request.BranchId && b.HospitalId == request.HospitalId && b.IsActive, ct))
                throw new ValidationAppException(["Invalid or inactive branch for the selected hospital."]);

            if (!await _dbContext.Departments.AnyAsync(d => d.Id == request.DepartmentId && d.HospitalId == request.HospitalId && d.IsActive, ct))
                throw new ValidationAppException(["Invalid or inactive department."]);

            if (!await _dbContext.Patients.AnyAsync(p => p.Id == request.PatientId && p.HospitalId == request.HospitalId && p.IsActive, ct))
                throw new ValidationAppException(["Patient not found or inactive."]);

            if (!await _dbContext.Doctors.AnyAsync(d => d.Id == request.DoctorId && d.HospitalId == request.HospitalId && d.IsActive, ct))
                throw new ValidationAppException(["Ordering doctor not found or inactive."]);

            var service = await _dbContext.RadiologyServiceMasters.AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == request.RadiologyServiceMasterId && s.HospitalId == request.HospitalId && s.IsActive, ct)
                ?? throw new ValidationAppException(["Selected radiology procedure was not found or is inactive."]);

            var now = _dateTime.UtcNow;
            var dateScope = now.ToString("yyyyMMdd");
            var orderNo = await _sequenceService.NextFormattedNumberAsync(
                request.HospitalId, "RAD_ORDER_NO", $"{hospital.Code}-RAD-{dateScope}", dateScope, padWidth: 5, ct);
            var accessionNo = await _sequenceService.NextFormattedNumberAsync(
                request.HospitalId, "RAD_ACCESSION_NO", $"{hospital.Code}-ACC-{dateScope}", dateScope, padWidth: 5, ct);

            var order = new RadiologyOrder
            {
                HospitalId = request.HospitalId,
                BranchId = request.BranchId,
                DepartmentId = request.DepartmentId,
                PatientId = request.PatientId,
                DoctorId = request.DoctorId,
                RadiologyServiceMasterId = service.Id,
                ConsultationId = request.ConsultationId,
                AdmissionId = request.AdmissionId,
                EmergencyCaseId = request.EmergencyCaseId,
                OrderNumber = orderNo,
                AccessionNumber = accessionNo,
                Modality = service.Modality,
                ProcedureName = service.Name,
                Price = service.Price,
                Priority = request.Priority,
                ClinicalIndication = request.ClinicalIndication?.Trim(),
                Status = RadiologyOrderStatus.Ordered,
                OrderedAtUtc = now
            };

            _dbContext.RadiologyOrders.Add(order);
            await _dbContext.SaveChangesAsync(ct);
            return order;
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "RADIOLOGY",
            "RADIOLOGY_ORDER_CREATE",
            "RadiologyOrder",
            created.Id.ToString(),
            $"Ordered {created.Modality} ({created.ProcedureName}) [{created.OrderNumber}]",
            AuditActionStatus.Success,
            hospitalId: created.HospitalId,
            branchId: created.BranchId,
            cancellationToken: cancellationToken);

        return await GetOrderByIdAsync(created.Id, cancellationToken);
    }

    public async Task<RadiologyOrderDto> ScheduleOrderAsync(
        Guid orderId,
        ScheduleRadiologyOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.RadiologyOrders.FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException("RadiologyOrder", orderId);

        await EnsureScopeAsync(order.HospitalId, order.BranchId, "ScheduleRadiologyOrder", cancellationToken);

        if (order.Status is RadiologyOrderStatus.Approved or RadiologyOrderStatus.Cancelled)
            throw new ConflictException($"Cannot schedule radiology order in '{order.Status}' status.");

        order.ScheduledAtUtc = request.ScheduledAtUtc;
        order.ScheduledBy = _currentUser.UserName ?? _currentUser.UserId ?? "system";
        order.PerformingTechnicianUserId = request.PerformingTechnicianUserId;
        order.AssignedRadiologistUserId = request.AssignedRadiologistUserId;
        if (order.Status == RadiologyOrderStatus.Ordered)
            order.Status = RadiologyOrderStatus.Scheduled;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "RADIOLOGY",
            "RADIOLOGY_ORDER_SCHEDULED",
            "RadiologyOrder",
            order.Id.ToString(),
            $"Scheduled {order.OrderNumber} for {request.ScheduledAtUtc:u}",
            AuditActionStatus.Success,
            hospitalId: order.HospitalId,
            branchId: order.BranchId,
            cancellationToken: cancellationToken);

        return await GetOrderByIdAsync(order.Id, cancellationToken);
    }

    public async Task<RadiologyOrderDto> MarkImageAcquiredAsync(
        Guid orderId,
        AcquireRadiologyStudyRequest? request,
        CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.RadiologyOrders.FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException("RadiologyOrder", orderId);

        await EnsureScopeAsync(order.HospitalId, order.BranchId, "AcquireRadiologyStudy", cancellationToken);

        if (order.Status is RadiologyOrderStatus.Approved or RadiologyOrderStatus.Cancelled)
            throw new ConflictException($"Cannot acquire images for radiology order in '{order.Status}' status.");

        var pacsResult = await _pacsAdapter.RegisterStudyAcquisitionAsync(
            order.AccessionNumber,
            order.Modality,
            request?.StudyInstanceUid,
            cancellationToken);

        order.StudyInstanceUid = pacsResult.StudyInstanceUid;
        order.PacsStudyUrl = pacsResult.PacsStudyUrl;
        order.AcquiredAtUtc = _dateTime.UtcNow;
        order.AcquiredBy = _currentUser.UserName ?? _currentUser.UserId ?? "system";
        if (order.Status is RadiologyOrderStatus.Ordered or RadiologyOrderStatus.Scheduled or RadiologyOrderStatus.InProgress)
            order.Status = RadiologyOrderStatus.ImageAcquired;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "RADIOLOGY",
            "RADIOLOGY_IMAGE_ACQUIRED",
            "RadiologyOrder",
            order.Id.ToString(),
            $"Acquired DICOM study {order.StudyInstanceUid} for {order.AccessionNumber}",
            AuditActionStatus.Success,
            hospitalId: order.HospitalId,
            branchId: order.BranchId,
            cancellationToken: cancellationToken);

        return await GetOrderByIdAsync(order.Id, cancellationToken);
    }

    public async Task<RadiologyReportDto> UpsertReportDraftAsync(
        Guid orderId,
        UpsertRadiologyReportRequest request,
        CancellationToken cancellationToken = default)
    {
        var preview = await _dbContext.RadiologyOrders.AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException("RadiologyOrder", orderId);

        await EnsureScopeAsync(preview.HospitalId, preview.BranchId, "DraftRadiologyReport", cancellationToken);

        var reportId = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var order = await _dbContext.RadiologyOrders
                .Include(o => o.Hospital)
                .Include(o => o.Report)
                .FirstOrDefaultAsync(o => o.Id == orderId, ct)
                ?? throw new NotFoundException("RadiologyOrder", orderId);

            if (order.Status == RadiologyOrderStatus.Cancelled)
                throw new ConflictException("Cannot report on a cancelled radiology order.");

            if (order.Report is { Status: RadiologyReportStatus.Approved })
                throw new ConflictException("Approved radiology reports are locked and cannot be overwritten directly.", "RADIOLOGY_REPORT_LOCKED");

            var now = _dateTime.UtcNow;
            var dateScope = now.ToString("yyyyMMdd");
            var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";

            if (order.Report is null)
            {
                var rptNo = await _sequenceService.NextFormattedNumberAsync(
                    order.HospitalId,
                    "RAD_REPORT_NO",
                    $"{order.Hospital.Code}-RPT-{dateScope}",
                    dateScope,
                    padWidth: 5,
                    ct);

                order.Report = new RadiologyReport
                {
                    HospitalId = order.HospitalId,
                    RadiologyOrderId = order.Id,
                    ReportNumber = rptNo,
                    Technique = request.Technique?.Trim(),
                    Findings = request.Findings.Trim(),
                    Impression = request.Impression.Trim(),
                    Recommendations = request.Recommendations?.Trim(),
                    CriticalFindingFlag = request.CriticalFindingFlag,
                    Status = RadiologyReportStatus.Draft,
                    VersionNumber = 1,
                    DraftedAtUtc = now,
                    DraftedBy = actor
                };
                _dbContext.RadiologyReports.Add(order.Report);
            }
            else
            {
                order.Report.Technique = request.Technique?.Trim();
                order.Report.Findings = request.Findings.Trim();
                order.Report.Impression = request.Impression.Trim();
                order.Report.Recommendations = request.Recommendations?.Trim();
                order.Report.CriticalFindingFlag = request.CriticalFindingFlag;
                order.Report.Status = RadiologyReportStatus.Draft;
                order.Report.VersionNumber += 1;
                order.Report.DraftedAtUtc = now;
                order.Report.DraftedBy = actor;
            }

            order.Status = RadiologyOrderStatus.ReportDrafted;
            await _dbContext.SaveChangesAsync(ct);
            return order.Report.Id;
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "RADIOLOGY",
            "RADIOLOGY_REPORT_DRAFTED",
            "RadiologyReport",
            reportId.ToString(),
            $"Drafted radiology report for {preview.OrderNumber}",
            AuditActionStatus.Success,
            hospitalId: preview.HospitalId,
            branchId: preview.BranchId,
            cancellationToken: cancellationToken);

        var updated = await _dbContext.RadiologyReports.AsNoTracking().FirstAsync(r => r.Id == reportId, cancellationToken);
        return MapReportDto(updated);
    }

    public async Task<RadiologyReportDto> VerifyReportAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.RadiologyOrders
            .Include(o => o.Report)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException("RadiologyOrder", orderId);

        await EnsureScopeAsync(order.HospitalId, order.BranchId, "VerifyRadiologyReport", cancellationToken);

        if (order.Report is null || order.Report.Status != RadiologyReportStatus.Draft)
            throw new ConflictException("Radiology report must be drafted before verification.");

        var now = _dateTime.UtcNow;
        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";

        order.Report.Status = RadiologyReportStatus.Verified;
        order.Report.VerifiedAtUtc = now;
        order.Report.VerifiedBy = actor;
        order.Status = RadiologyOrderStatus.Verified;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "RADIOLOGY",
            "RADIOLOGY_REPORT_VERIFIED",
            "RadiologyReport",
            order.Report.Id.ToString(),
            $"Verified radiology report {order.Report.ReportNumber}",
            AuditActionStatus.Success,
            hospitalId: order.HospitalId,
            branchId: order.BranchId,
            cancellationToken: cancellationToken);

        return MapReportDto(order.Report);
    }

    public async Task<RadiologyReportDto> ApproveReportAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.RadiologyOrders
            .Include(o => o.Report)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException("RadiologyOrder", orderId);

        await EnsureScopeAsync(order.HospitalId, order.BranchId, "ApproveRadiologyReport", cancellationToken);

        if (order.Report is null || order.Report.Status != RadiologyReportStatus.Verified)
        {
            throw new ConflictException(
                "Radiology report must be verified before final approval.",
                "RADIOLOGY_VERIFICATION_REQUIRED");
        }

        var now = _dateTime.UtcNow;
        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";

        order.Report.Status = RadiologyReportStatus.Approved;
        order.Report.ApprovedAtUtc = now;
        order.Report.ApprovedBy = actor;
        order.Status = RadiologyOrderStatus.Approved;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "RADIOLOGY",
            "RADIOLOGY_REPORT_APPROVED",
            "RadiologyReport",
            order.Report.Id.ToString(),
            $"Approved & published radiology report {order.Report.ReportNumber}",
            AuditActionStatus.Success,
            hospitalId: order.HospitalId,
            branchId: order.BranchId,
            cancellationToken: cancellationToken);

        return MapReportDto(order.Report);
    }

    private IQueryable<RadiologyOrder> BaseOrderQuery() => _dbContext.RadiologyOrders
        .AsNoTracking()
        .Include(o => o.Hospital)
        .Include(o => o.Branch)
        .Include(o => o.Department)
        .Include(o => o.Patient)
        .Include(o => o.Doctor)
        .Include(o => o.Report);

    private async Task EnsureScopeAsync(Guid hospitalId, Guid branchId, string operation, CancellationToken cancellationToken)
    {
        await _tenantScope.EnsureHospitalAccessAsync(hospitalId, operation, cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(hospitalId, branchId, operation, cancellationToken);
    }

    private static RadiologyReportDto MapReportDto(RadiologyReport r) => new()
    {
        Id = r.Id,
        RadiologyOrderId = r.RadiologyOrderId,
        ReportNumber = r.ReportNumber,
        Technique = r.Technique,
        Findings = r.Findings,
        Impression = r.Impression,
        Recommendations = r.Recommendations,
        CriticalFindingFlag = r.CriticalFindingFlag,
        Status = r.Status,
        VersionNumber = r.VersionNumber,
        DraftedAtUtc = r.DraftedAtUtc,
        DraftedBy = r.DraftedBy,
        VerifiedAtUtc = r.VerifiedAtUtc,
        VerifiedBy = r.VerifiedBy,
        ApprovedAtUtc = r.ApprovedAtUtc,
        ApprovedBy = r.ApprovedBy
    };

    private static RadiologyOrderDto MapOrderDto(RadiologyOrder o) => new()
    {
        Id = o.Id,
        HospitalId = o.HospitalId,
        HospitalName = o.Hospital.Name,
        BranchId = o.BranchId,
        BranchName = o.Branch.Name,
        DepartmentId = o.DepartmentId,
        DepartmentName = o.Department.Name,
        PatientId = o.PatientId,
        PatientRegistrationNumber = o.Patient.RegistrationNumber,
        PatientName = o.Patient.FullName,
        DoctorId = o.DoctorId,
        DoctorName = o.Doctor.FullName,
        RadiologyServiceMasterId = o.RadiologyServiceMasterId,
        OrderNumber = o.OrderNumber,
        AccessionNumber = o.AccessionNumber,
        Modality = o.Modality,
        ProcedureName = o.ProcedureName,
        Price = o.Price,
        Priority = o.Priority,
        ClinicalIndication = o.ClinicalIndication,
        Status = o.Status,
        OrderedAtUtc = o.OrderedAtUtc,
        ScheduledAtUtc = o.ScheduledAtUtc,
        StudyInstanceUid = o.StudyInstanceUid,
        PacsStudyUrl = o.PacsStudyUrl,
        AcquiredAtUtc = o.AcquiredAtUtc,
        Report = o.Report is null ? null : MapReportDto(o.Report)
    };
}

using System.Globalization;
using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.Diagnostics;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase6;

public sealed class LabService : ILabService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly INumberSequenceService _sequenceService;
    private readonly ITransactionExecutor _txExecutor;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTime;

    public LabService(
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

    public async Task<IReadOnlyList<LabTestMasterDto>> GetTestsAsync(
        Guid? hospitalId,
        string? category,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var q = _dbContext.LabTestMasters.AsNoTracking().AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(t => allowedHospitals.Contains(t.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListLabTests", cancellationToken);
            q = q.Where(t => t.HospitalId == hospitalId.Value);
        }

        if (!string.IsNullOrWhiteSpace(category))
            q = q.Where(t => t.Category == category.Trim());

        if (isActive.HasValue)
            q = q.Where(t => t.IsActive == isActive.Value);

        return await q
            .OrderBy(t => t.Category)
            .ThenBy(t => t.Name)
            .Select(t => MapTestDto(t))
            .ToListAsync(cancellationToken);
    }

    public async Task<LabTestMasterDto> CreateTestAsync(
        CreateLabTestMasterRequest request,
        CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateLabTest", cancellationToken);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _dbContext.LabTestMasters.AnyAsync(t => t.HospitalId == request.HospitalId && t.Code == code, cancellationToken))
            throw new ConflictException($"Lab test code '{code}' already exists in this hospital.", "DUPLICATE_LAB_TEST_CODE");

        var entity = new LabTestMaster
        {
            HospitalId = request.HospitalId,
            Code = code,
            Name = request.Name.Trim(),
            Category = request.Category.Trim(),
            SampleType = request.SampleType.Trim(),
            ContainerType = request.ContainerType?.Trim(),
            Methodology = request.Methodology?.Trim(),
            Price = request.Price,
            TurnaroundHours = request.TurnaroundHours,
            Unit = request.Unit?.Trim(),
            NormalRangeLow = request.NormalRangeLow,
            NormalRangeHigh = request.NormalRangeHigh,
            CriticalLow = request.CriticalLow,
            CriticalHigh = request.CriticalHigh,
            ReferenceRangeText = request.ReferenceRangeText?.Trim(),
            IsActive = true
        };

        _dbContext.LabTestMasters.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "LABORATORY",
            "LAB_TEST_MASTER_CREATE",
            "LabTestMaster",
            entity.Id.ToString(),
            $"Configured lab test {entity.Code} ({entity.Name})",
            AuditActionStatus.Success,
            hospitalId: entity.HospitalId,
            cancellationToken: cancellationToken);

        return MapTestDto(entity);
    }

    public async Task<IReadOnlyList<LabTestProfileDto>> GetProfilesAsync(Guid? hospitalId, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.LabTestProfiles
            .AsNoTracking()
            .Include(p => p.Items)
            .ThenInclude(i => i.LabTestMaster)
            .AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(p => allowedHospitals.Contains(p.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListLabProfiles", cancellationToken);
            q = q.Where(p => p.HospitalId == hospitalId.Value);
        }

        var profiles = await q.OrderBy(p => p.Name).ToListAsync(cancellationToken);
        return profiles.Select(p => new LabTestProfileDto
        {
            Id = p.Id,
            HospitalId = p.HospitalId,
            ProfileCode = p.ProfileCode,
            Name = p.Name,
            Category = p.Category,
            Price = p.Price,
            Description = p.Description,
            IsActive = p.IsActive,
            Tests = p.Items.OrderBy(i => i.DisplayOrder).Select(i => MapTestDto(i.LabTestMaster)).ToList()
        }).ToList();
    }

    public async Task<LabTestProfileDto> CreateProfileAsync(
        CreateLabTestProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateLabProfile", cancellationToken);

        var code = request.ProfileCode.Trim().ToUpperInvariant();
        if (await _dbContext.LabTestProfiles.AnyAsync(p => p.HospitalId == request.HospitalId && p.ProfileCode == code, cancellationToken))
            throw new ConflictException($"Lab profile code '{code}' already exists in this hospital.", "DUPLICATE_LAB_PROFILE_CODE");

        var testIds = request.LabTestMasterIds.Distinct().ToList();
        var tests = await _dbContext.LabTestMasters
            .Where(t => t.HospitalId == request.HospitalId && testIds.Contains(t.Id) && t.IsActive)
            .ToListAsync(cancellationToken);

        if (tests.Count != testIds.Count)
            throw new ValidationAppException(["One or more selected lab tests are invalid, inactive, or belong to another hospital."]);

        var profile = new LabTestProfile
        {
            HospitalId = request.HospitalId,
            ProfileCode = code,
            Name = request.Name.Trim(),
            Category = request.Category.Trim(),
            Price = request.Price,
            Description = request.Description?.Trim(),
            IsActive = true
        };

        for (var i = 0; i < testIds.Count; i++)
        {
            profile.Items.Add(new LabTestProfileItem
            {
                LabTestMasterId = testIds[i],
                DisplayOrder = i + 1
            });
        }

        _dbContext.LabTestProfiles.Add(profile);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "LABORATORY",
            "LAB_PROFILE_CREATE",
            "LabTestProfile",
            profile.Id.ToString(),
            $"Configured lab panel {profile.ProfileCode} ({tests.Count} tests)",
            AuditActionStatus.Success,
            hospitalId: profile.HospitalId,
            cancellationToken: cancellationToken);

        return new LabTestProfileDto
        {
            Id = profile.Id,
            HospitalId = profile.HospitalId,
            ProfileCode = profile.ProfileCode,
            Name = profile.Name,
            Category = profile.Category,
            Price = profile.Price,
            Description = profile.Description,
            IsActive = profile.IsActive,
            Tests = tests.Select(MapTestDto).ToList()
        };
    }

    public async Task<PagedResult<LabOrderDto>> GetOrdersAsync(LabOrderListQuery query, CancellationToken cancellationToken = default)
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
            await _tenantScope.EnsureHospitalAccessAsync(query.HospitalId.Value, "ListLabOrders", cancellationToken);
            q = q.Where(o => o.HospitalId == query.HospitalId.Value);
        }

        if (query.BranchId.HasValue) q = q.Where(o => o.BranchId == query.BranchId.Value);
        if (query.PatientId.HasValue) q = q.Where(o => o.PatientId == query.PatientId.Value);
        if (query.DoctorId.HasValue) q = q.Where(o => o.DoctorId == query.DoctorId.Value);
        if (query.Status.HasValue) q = q.Where(o => o.Status == query.Status.Value);
        if (query.Priority.HasValue) q = q.Where(o => o.Priority == query.Priority.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(o =>
                o.OrderNumber.Contains(s) ||
                o.Patient.FullName.Contains(s) ||
                o.Patient.RegistrationNumber.Contains(s));
        }

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(o => o.Priority)
            .ThenByDescending(o => o.OrderedAtUtc)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<LabOrderDto>
        {
            Items = items.Select(MapOrderDto).ToList(),
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<LabOrderDto> GetOrderByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var order = await BaseOrderQuery().FirstOrDefaultAsync(o => o.Id == id, cancellationToken)
            ?? throw new NotFoundException("LabOrder", id);

        await EnsureLabScopeAsync(order.HospitalId, order.BranchId, "ViewLabOrder", cancellationToken);
        return MapOrderDto(order);
    }

    public async Task<LabOrderDto> CreateOrderAsync(CreateLabOrderRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateLabOrder", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "CreateLabOrder", cancellationToken);

        var createdId = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var hospital = await _dbContext.Hospitals.AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == request.HospitalId && h.IsActive, ct)
                ?? throw new NotFoundException("Hospital", request.HospitalId);

            var branchOk = await _dbContext.HospitalBranches.AnyAsync(b => b.Id == request.BranchId && b.HospitalId == request.HospitalId && b.IsActive, ct);
            if (!branchOk) throw new ValidationAppException(["Invalid or inactive branch for the selected hospital."]);

            var deptOk = await _dbContext.Departments.AnyAsync(d => d.Id == request.DepartmentId && d.HospitalId == request.HospitalId && d.IsActive, ct);
            if (!deptOk) throw new ValidationAppException(["Invalid or inactive department."]);

            var patientOk = await _dbContext.Patients.AnyAsync(p => p.Id == request.PatientId && p.HospitalId == request.HospitalId && p.IsActive, ct);
            if (!patientOk) throw new ValidationAppException(["Patient not found or inactive."]);

            var doctorOk = await _dbContext.Doctors.AnyAsync(d => d.Id == request.DoctorId && d.HospitalId == request.HospitalId && d.IsActive, ct);
            if (!doctorOk) throw new ValidationAppException(["Ordering doctor not found or inactive."]);

            var testIds = new HashSet<Guid>(request.LabTestMasterIds);
            if (request.LabTestProfileIds.Count > 0)
            {
                var profileTestIds = await _dbContext.LabTestProfileItems
                    .AsNoTracking()
                    .Where(pi => request.LabTestProfileIds.Contains(pi.LabTestProfileId)
                                 && pi.LabTestProfile.HospitalId == request.HospitalId
                                 && pi.LabTestProfile.IsActive)
                    .Select(pi => pi.LabTestMasterId)
                    .ToListAsync(ct);

                foreach (var tid in profileTestIds)
                    testIds.Add(tid);
            }

            if (testIds.Count == 0)
                throw new ValidationAppException(["No valid active laboratory tests resolved for order."]);

            var tests = await _dbContext.LabTestMasters
                .AsNoTracking()
                .Where(t => t.HospitalId == request.HospitalId && testIds.Contains(t.Id) && t.IsActive)
                .ToListAsync(ct);

            if (tests.Count != testIds.Count)
                throw new ValidationAppException(["One or more selected lab tests are invalid or inactive."]);

            var now = _dateTime.UtcNow;
            var dateScope = now.ToString("yyyyMMdd");
            var orderNo = await _sequenceService.NextFormattedNumberAsync(
                request.HospitalId, "LAB_ORDER_NO", $"{hospital.Code}-LAB-{dateScope}", dateScope, padWidth: 5, ct);

            var order = new LabOrder
            {
                HospitalId = request.HospitalId,
                BranchId = request.BranchId,
                DepartmentId = request.DepartmentId,
                PatientId = request.PatientId,
                DoctorId = request.DoctorId,
                ConsultationId = request.ConsultationId,
                AdmissionId = request.AdmissionId,
                EmergencyCaseId = request.EmergencyCaseId,
                OrderNumber = orderNo,
                Priority = request.Priority,
                ClinicalNotes = request.ClinicalNotes?.Trim(),
                Status = LabOrderStatus.Ordered,
                OrderedAtUtc = now
            };

            foreach (var test in tests.OrderBy(t => t.Name))
            {
                order.Items.Add(new LabOrderItem
                {
                    HospitalId = request.HospitalId,
                    LabTestMasterId = test.Id,
                    TestCode = test.Code,
                    TestName = test.Name,
                    SampleType = test.SampleType,
                    UnitPrice = test.Price,
                    Unit = test.Unit,
                    NormalRangeLow = test.NormalRangeLow,
                    NormalRangeHigh = test.NormalRangeHigh,
                    CriticalLow = test.CriticalLow,
                    CriticalHigh = test.CriticalHigh,
                    ReferenceRangeText = test.ReferenceRangeText,
                    SampleStatus = LabSampleStatus.Pending,
                    ResultStatus = LabResultStatus.Pending
                });
            }

            _dbContext.LabOrders.Add(order);
            await _dbContext.SaveChangesAsync(ct);
            return order;
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "LABORATORY",
            "LAB_ORDER_CREATE",
            "LabOrder",
            createdId.Id.ToString(),
            $"Created Lab Order {createdId.OrderNumber} with {createdId.Items.Count} tests",
            AuditActionStatus.Success,
            hospitalId: createdId.HospitalId,
            branchId: createdId.BranchId,
            cancellationToken: cancellationToken);

        return await GetOrderByIdAsync(createdId.Id, cancellationToken);
    }

    public async Task<LabOrderDto> CollectSamplesAsync(
        Guid orderId,
        CollectLabSampleRequest? request,
        CancellationToken cancellationToken = default)
    {
        var preview = await _dbContext.LabOrders.AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException("LabOrder", orderId);

        await EnsureLabScopeAsync(preview.HospitalId, preview.BranchId, "CollectLabSample", cancellationToken);

        await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var order = await _dbContext.LabOrders
                .Include(o => o.Hospital)
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == orderId, ct)
                ?? throw new NotFoundException("LabOrder", orderId);

            if (order.Status == LabOrderStatus.Cancelled)
                throw new ConflictException("Cannot collect specimens for a cancelled lab order.");

            var targetItemIds = request?.OrderItemIds is { Count: > 0 }
                ? request.OrderItemIds.ToHashSet()
                : null;

            var itemsToCollect = order.Items
                .Where(i => (targetItemIds == null || targetItemIds.Contains(i.Id))
                            && i.SampleStatus is LabSampleStatus.Pending or LabSampleStatus.Rejected)
                .ToList();

            if (itemsToCollect.Count == 0)
                throw new ConflictException("No pending or rejected specimens found to collect on this order.");

            var now = _dateTime.UtcNow;
            var dateScope = now.ToString("yyyyMMdd");
            var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";

            foreach (var item in itemsToCollect)
            {
                item.Barcode = await _sequenceService.NextFormattedNumberAsync(
                    order.HospitalId,
                    "LAB_BARCODE_NO",
                    $"{order.Hospital.Code}-SMP-{dateScope}",
                    dateScope,
                    padWidth: 5,
                    ct);
                item.SampleStatus = LabSampleStatus.Collected;
                item.SampleCollectedAtUtc = now;
                item.SampleCollectedBy = actor;
                item.RejectionReason = null;
            }

            order.CollectedAtUtc ??= now;
            if (order.Status is LabOrderStatus.Ordered or LabOrderStatus.SampleRejected)
                order.Status = LabOrderStatus.SampleCollected;

            await _dbContext.SaveChangesAsync(ct);
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "LABORATORY",
            "LAB_SAMPLE_COLLECTED",
            "LabOrder",
            orderId.ToString(),
            $"Collected labeled specimen samples for order {preview.OrderNumber}",
            AuditActionStatus.Success,
            hospitalId: preview.HospitalId,
            branchId: preview.BranchId,
            cancellationToken: cancellationToken);

        return await GetOrderByIdAsync(orderId, cancellationToken);
    }

    public async Task<LabOrderItemDto> RejectSampleAsync(
        Guid orderItemId,
        RejectLabSampleRequest request,
        CancellationToken cancellationToken = default)
    {
        var item = await _dbContext.LabOrderItems
            .Include(i => i.LabOrder)
            .ThenInclude(o => o.Items)
            .FirstOrDefaultAsync(i => i.Id == orderItemId, cancellationToken)
            ?? throw new NotFoundException("LabOrderItem", orderItemId);

        await EnsureLabScopeAsync(item.LabOrder.HospitalId, item.LabOrder.BranchId, "RejectLabSample", cancellationToken);

        if (item.IsApproved)
            throw new ConflictException("Cannot reject specimen for an already approved laboratory test.");

        item.SampleStatus = LabSampleStatus.Rejected;
        item.RejectionReason = request.RejectionReason.Trim();
        item.ResultStatus = LabResultStatus.Pending;
        item.NumericResult = null;
        item.ResultValue = null;
        item.IsVerified = false;

        if (item.LabOrder.Items.All(x => x.Id == item.Id ? true : x.SampleStatus == LabSampleStatus.Rejected))
            item.LabOrder.Status = LabOrderStatus.SampleRejected;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "LABORATORY",
            "LAB_SAMPLE_REJECTED",
            "LabOrderItem",
            item.Id.ToString(),
            $"Rejected specimen for {item.TestName} ({item.Barcode ?? "N/A"}): {item.RejectionReason}",
            AuditActionStatus.Success,
            hospitalId: item.LabOrder.HospitalId,
            branchId: item.LabOrder.BranchId,
            cancellationToken: cancellationToken);

        return MapItemDto(item);
    }

    public async Task<LabOrderItemDto> EnterResultAsync(
        Guid orderItemId,
        EnterLabResultRequest request,
        CancellationToken cancellationToken = default)
    {
        var preview = await _dbContext.LabOrderItems.AsNoTracking()
            .Include(i => i.LabOrder)
            .FirstOrDefaultAsync(i => i.Id == orderItemId, cancellationToken)
            ?? throw new NotFoundException("LabOrderItem", orderItemId);

        await EnsureLabScopeAsync(preview.LabOrder.HospitalId, preview.LabOrder.BranchId, "EnterLabResult", cancellationToken);

        var alertId = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var item = await _dbContext.LabOrderItems
                .Include(i => i.LabOrder)
                .ThenInclude(o => o.Items)
                .FirstOrDefaultAsync(i => i.Id == orderItemId, ct)
                ?? throw new NotFoundException("LabOrderItem", orderItemId);

            if (item.IsApproved)
                throw new ConflictException("Approved laboratory reports are immutable and cannot be modified.");

            if (item.SampleStatus is LabSampleStatus.Pending or LabSampleStatus.Rejected)
                throw new ConflictException($"Specimen for '{item.TestName}' must be collected before entering results (current status: {item.SampleStatus}).");

            var now = _dateTime.UtcNow;
            var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";

            item.NumericResult = request.NumericResult;
            item.ResultValue = !string.IsNullOrWhiteSpace(request.ResultValue)
                ? request.ResultValue.Trim()
                : request.NumericResult!.Value.ToString(CultureInfo.InvariantCulture);
            item.Remarks = request.Remarks?.Trim();
            item.SampleStatus = LabSampleStatus.Completed;
            item.ResultStatus = LabResultStatus.Entered;
            item.ProcessedAtUtc = now;
            item.ProcessedBy = actor;
            item.IsVerified = false;
            item.VerifiedAtUtc = null;
            item.VerifiedBy = null;

            item.AbnormalFlag = EvaluateAbnormalFlag(item);

            Guid? createdAlertId = null;
            if (item.AbnormalFlag is LabAbnormalFlag.CriticalHigh or LabAbnormalFlag.CriticalLow)
            {
                var alert = new LabCriticalAlert
                {
                    HospitalId = item.HospitalId,
                    LabOrderId = item.LabOrderId,
                    LabOrderItemId = item.Id,
                    PatientId = item.LabOrder.PatientId,
                    TestName = item.TestName,
                    CriticalValue = $"{item.ResultValue} {item.Unit}".Trim(),
                    ReferenceSummary = BuildReferenceSummary(item),
                    Severity = item.AbnormalFlag,
                    TriggeredAtUtc = now,
                    IsAcknowledged = false
                };
                _dbContext.LabCriticalAlerts.Add(alert);
                createdAlertId = alert.Id;
            }

            if (item.LabOrder.Items.All(i => i.ResultStatus is LabResultStatus.Entered or LabResultStatus.Verified or LabResultStatus.Approved))
                item.LabOrder.Status = LabOrderStatus.ResultEntered;
            else
                item.LabOrder.Status = LabOrderStatus.InProcessing;

            await _dbContext.SaveChangesAsync(ct);
            return createdAlertId;
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "LABORATORY",
            alertId.HasValue ? "LAB_RESULT_CRITICAL_ENTERED" : "LAB_RESULT_ENTERED",
            "LabOrderItem",
            orderItemId.ToString(),
            $"Entered result for {preview.TestName} on order {preview.LabOrder.OrderNumber}" + (alertId.HasValue ? " [CRITICAL ALERT RAISED]" : string.Empty),
            AuditActionStatus.Success,
            hospitalId: preview.LabOrder.HospitalId,
            branchId: preview.LabOrder.BranchId,
            cancellationToken: cancellationToken);

        var updated = await _dbContext.LabOrderItems.AsNoTracking().FirstAsync(i => i.Id == orderItemId, cancellationToken);
        return MapItemDto(updated);
    }

    public async Task<LabOrderItemDto> VerifyResultAsync(Guid orderItemId, CancellationToken cancellationToken = default)
    {
        var item = await _dbContext.LabOrderItems
            .Include(i => i.LabOrder)
            .ThenInclude(o => o.Items)
            .FirstOrDefaultAsync(i => i.Id == orderItemId, cancellationToken)
            ?? throw new NotFoundException("LabOrderItem", orderItemId);

        await EnsureLabScopeAsync(item.LabOrder.HospitalId, item.LabOrder.BranchId, "VerifyLabResult", cancellationToken);

        if (item.ResultStatus != LabResultStatus.Entered)
            throw new ConflictException($"Lab result must be in 'Entered' state before verification (current: '{item.ResultStatus}').");

        var now = _dateTime.UtcNow;
        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";

        item.IsVerified = true;
        item.VerifiedAtUtc = now;
        item.VerifiedBy = actor;
        item.ResultStatus = LabResultStatus.Verified;

        if (item.LabOrder.Items.All(i => i.IsVerified || i.IsApproved))
        {
            item.LabOrder.VerifiedAtUtc = now;
            item.LabOrder.Status = LabOrderStatus.Verified;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "LABORATORY",
            "LAB_RESULT_VERIFIED",
            "LabOrderItem",
            item.Id.ToString(),
            $"Verified result for {item.TestName} on order {item.LabOrder.OrderNumber}",
            AuditActionStatus.Success,
            hospitalId: item.LabOrder.HospitalId,
            branchId: item.LabOrder.BranchId,
            cancellationToken: cancellationToken);

        return MapItemDto(item);
    }

    public async Task<LabOrderItemDto> ApproveResultAsync(Guid orderItemId, CancellationToken cancellationToken = default)
    {
        var item = await _dbContext.LabOrderItems
            .Include(i => i.LabOrder)
            .ThenInclude(o => o.Items)
            .FirstOrDefaultAsync(i => i.Id == orderItemId, cancellationToken)
            ?? throw new NotFoundException("LabOrderItem", orderItemId);

        await EnsureLabScopeAsync(item.LabOrder.HospitalId, item.LabOrder.BranchId, "ApproveLabResult", cancellationToken);

        if (!item.IsVerified || item.ResultStatus != LabResultStatus.Verified)
        {
            throw new ConflictException(
                $"Lab result for '{item.TestName}' must be verified before final approval.",
                "LAB_VERIFICATION_REQUIRED");
        }

        var now = _dateTime.UtcNow;
        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";

        item.IsApproved = true;
        item.ApprovedAtUtc = now;
        item.ApprovedBy = actor;
        item.ResultStatus = LabResultStatus.Approved;

        if (item.LabOrder.Items.All(i => i.IsApproved))
        {
            item.LabOrder.ApprovedAtUtc = now;
            item.LabOrder.ApprovedBy = actor;
            item.LabOrder.Status = LabOrderStatus.Approved;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "LABORATORY",
            "LAB_RESULT_APPROVED",
            "LabOrderItem",
            item.Id.ToString(),
            $"Approved & published report for {item.TestName} on order {item.LabOrder.OrderNumber}",
            AuditActionStatus.Success,
            hospitalId: item.LabOrder.HospitalId,
            branchId: item.LabOrder.BranchId,
            cancellationToken: cancellationToken);

        return MapItemDto(item);
    }

    public async Task<IReadOnlyList<LabCriticalAlertDto>> GetCriticalAlertsAsync(
        Guid? hospitalId,
        bool? isAcknowledged,
        CancellationToken cancellationToken = default)
    {
        var q = _dbContext.LabCriticalAlerts
            .AsNoTracking()
            .Include(a => a.Patient)
            .Include(a => a.LabOrder)
            .AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            q = q.Where(a => allowedHospitals.Contains(a.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ViewCriticalLabAlerts", cancellationToken);
            q = q.Where(a => a.HospitalId == hospitalId.Value);
        }

        if (isAcknowledged.HasValue)
            q = q.Where(a => a.IsAcknowledged == isAcknowledged.Value);

        var alerts = await q.OrderByDescending(a => a.TriggeredAtUtc).ToListAsync(cancellationToken);
        return alerts.Select(MapAlertDto).ToList();
    }

    public async Task<LabCriticalAlertDto> AcknowledgeCriticalAlertAsync(
        Guid alertId,
        AcknowledgeCriticalAlertRequest? request,
        CancellationToken cancellationToken = default)
    {
        var alert = await _dbContext.LabCriticalAlerts
            .Include(a => a.Patient)
            .Include(a => a.LabOrder)
            .FirstOrDefaultAsync(a => a.Id == alertId, cancellationToken)
            ?? throw new NotFoundException("LabCriticalAlert", alertId);

        await EnsureLabScopeAsync(alert.HospitalId, alert.LabOrder.BranchId, "AcknowledgeCriticalLabAlert", cancellationToken);

        if (alert.IsAcknowledged)
            throw new ConflictException("Critical alert is already acknowledged.");

        alert.IsAcknowledged = true;
        alert.AcknowledgedAtUtc = _dateTime.UtcNow;
        alert.AcknowledgedBy = _currentUser.UserName ?? _currentUser.UserId ?? "system";
        alert.AcknowledgmentNotes = request?.Notes?.Trim();

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "LABORATORY",
            "LAB_CRITICAL_ALERT_ACKNOWLEDGED",
            "LabCriticalAlert",
            alert.Id.ToString(),
            $"Acknowledged critical result '{alert.TestName}: {alert.CriticalValue}' for {alert.Patient.FullName}",
            AuditActionStatus.Success,
            hospitalId: alert.HospitalId,
            branchId: alert.LabOrder.BranchId,
            cancellationToken: cancellationToken);

        return MapAlertDto(alert);
    }

    public async Task<IReadOnlyList<LabPatientHistoryPointDto>> GetPatientHistoryAsync(
        Guid patientId,
        Guid? testMasterId,
        CancellationToken cancellationToken = default)
    {
        var patient = await _dbContext.Patients.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == patientId, cancellationToken)
            ?? throw new NotFoundException("Patient", patientId);

        await _tenantScope.EnsureHospitalAccessAsync(patient.HospitalId, "ViewLabPatientHistory", cancellationToken);

        var q = _dbContext.LabOrderItems
            .AsNoTracking()
            .Include(i => i.LabOrder)
            .Where(i => i.LabOrder.PatientId == patientId && i.IsApproved);

        if (testMasterId.HasValue)
            q = q.Where(i => i.LabTestMasterId == testMasterId.Value);

        return await q
            .OrderByDescending(i => i.ApprovedAtUtc)
            .Select(i => new LabPatientHistoryPointDto
            {
                RecordedAtUtc = i.ApprovedAtUtc ?? i.LabOrder.OrderedAtUtc,
                OrderNumber = i.LabOrder.OrderNumber,
                TestCode = i.TestCode,
                TestName = i.TestName,
                NumericResult = i.NumericResult,
                ResultValue = i.ResultValue,
                Unit = i.Unit,
                AbnormalFlag = i.AbnormalFlag
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<LabDashboardDto> GetDashboardAsync(Guid? hospitalId, CancellationToken cancellationToken = default)
    {
        var ordersQ = _dbContext.LabOrders.AsNoTracking().AsQueryable();
        var alertsQ = _dbContext.LabCriticalAlerts.AsNoTracking().AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowedHospitals = _currentUser.AssignedHospitalIds;
            ordersQ = ordersQ.Where(o => allowedHospitals.Contains(o.HospitalId));
            alertsQ = alertsQ.Where(a => allowedHospitals.Contains(a.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ViewLabDashboard", cancellationToken);
            ordersQ = ordersQ.Where(o => o.HospitalId == hospitalId.Value);
            alertsQ = alertsQ.Where(a => a.HospitalId == hospitalId.Value);
        }

        return new LabDashboardDto
        {
            PendingCollectionCount = await ordersQ.CountAsync(o => o.Status == LabOrderStatus.Ordered || o.Status == LabOrderStatus.SampleRejected, cancellationToken),
            InProcessingCount = await ordersQ.CountAsync(o => o.Status == LabOrderStatus.SampleCollected || o.Status == LabOrderStatus.InProcessing, cancellationToken),
            AwaitingVerificationCount = await ordersQ.CountAsync(o => o.Status == LabOrderStatus.ResultEntered || o.Status == LabOrderStatus.Verified, cancellationToken),
            ApprovedCount = await ordersQ.CountAsync(o => o.Status == LabOrderStatus.Approved, cancellationToken),
            UnacknowledgedCriticalAlertsCount = await alertsQ.CountAsync(a => !a.IsAcknowledged, cancellationToken)
        };
    }

    private IQueryable<LabOrder> BaseOrderQuery() => _dbContext.LabOrders
        .AsNoTracking()
        .Include(o => o.Hospital)
        .Include(o => o.Branch)
        .Include(o => o.Department)
        .Include(o => o.Patient)
        .Include(o => o.Doctor)
        .Include(o => o.Items)
        .Include(o => o.CriticalAlerts);

    private async Task EnsureLabScopeAsync(Guid hospitalId, Guid branchId, string operation, CancellationToken cancellationToken)
    {
        await _tenantScope.EnsureHospitalAccessAsync(hospitalId, operation, cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(hospitalId, branchId, operation, cancellationToken);
    }

    private static LabAbnormalFlag EvaluateAbnormalFlag(LabOrderItem item)
    {
        if (!item.NumericResult.HasValue)
            return LabAbnormalFlag.Normal;

        var val = item.NumericResult.Value;
        if (item.CriticalLow.HasValue && val < item.CriticalLow.Value)
            return LabAbnormalFlag.CriticalLow;
        if (item.CriticalHigh.HasValue && val > item.CriticalHigh.Value)
            return LabAbnormalFlag.CriticalHigh;
        if (item.NormalRangeLow.HasValue && val < item.NormalRangeLow.Value)
            return LabAbnormalFlag.Low;
        if (item.NormalRangeHigh.HasValue && val > item.NormalRangeHigh.Value)
            return LabAbnormalFlag.High;

        return LabAbnormalFlag.Normal;
    }

    private static string? BuildReferenceSummary(LabOrderItem item)
    {
        if (!string.IsNullOrWhiteSpace(item.ReferenceRangeText))
            return item.ReferenceRangeText;
        if (item.NormalRangeLow.HasValue && item.NormalRangeHigh.HasValue)
            return $"{item.NormalRangeLow} - {item.NormalRangeHigh} {item.Unit}".Trim();
        return null;
    }

    private static LabTestMasterDto MapTestDto(LabTestMaster t) => new()
    {
        Id = t.Id,
        HospitalId = t.HospitalId,
        Code = t.Code,
        Name = t.Name,
        Category = t.Category,
        SampleType = t.SampleType,
        ContainerType = t.ContainerType,
        Methodology = t.Methodology,
        Price = t.Price,
        TurnaroundHours = t.TurnaroundHours,
        Unit = t.Unit,
        NormalRangeLow = t.NormalRangeLow,
        NormalRangeHigh = t.NormalRangeHigh,
        CriticalLow = t.CriticalLow,
        CriticalHigh = t.CriticalHigh,
        ReferenceRangeText = t.ReferenceRangeText,
        IsActive = t.IsActive
    };

    private static LabOrderItemDto MapItemDto(LabOrderItem i) => new()
    {
        Id = i.Id,
        LabTestMasterId = i.LabTestMasterId,
        TestCode = i.TestCode,
        TestName = i.TestName,
        SampleType = i.SampleType,
        Barcode = i.Barcode,
        UnitPrice = i.UnitPrice,
        Unit = i.Unit,
        NormalRangeLow = i.NormalRangeLow,
        NormalRangeHigh = i.NormalRangeHigh,
        CriticalLow = i.CriticalLow,
        CriticalHigh = i.CriticalHigh,
        ReferenceRangeText = i.ReferenceRangeText,
        SampleStatus = i.SampleStatus,
        SampleCollectedAtUtc = i.SampleCollectedAtUtc,
        SampleCollectedBy = i.SampleCollectedBy,
        RejectionReason = i.RejectionReason,
        NumericResult = i.NumericResult,
        ResultValue = i.ResultValue,
        AbnormalFlag = i.AbnormalFlag,
        Remarks = i.Remarks,
        ResultStatus = i.ResultStatus,
        ProcessedBy = i.ProcessedBy,
        IsVerified = i.IsVerified,
        VerifiedBy = i.VerifiedBy,
        VerifiedAtUtc = i.VerifiedAtUtc,
        IsApproved = i.IsApproved,
        ApprovedBy = i.ApprovedBy,
        ApprovedAtUtc = i.ApprovedAtUtc
    };

    private static LabCriticalAlertDto MapAlertDto(LabCriticalAlert a) => new()
    {
        Id = a.Id,
        LabOrderId = a.LabOrderId,
        LabOrderItemId = a.LabOrderItemId,
        PatientId = a.PatientId,
        PatientName = a.Patient?.FullName ?? string.Empty,
        OrderNumber = a.LabOrder?.OrderNumber ?? string.Empty,
        TestName = a.TestName,
        CriticalValue = a.CriticalValue,
        ReferenceSummary = a.ReferenceSummary,
        Severity = a.Severity,
        TriggeredAtUtc = a.TriggeredAtUtc,
        IsAcknowledged = a.IsAcknowledged,
        AcknowledgedAtUtc = a.AcknowledgedAtUtc,
        AcknowledgedBy = a.AcknowledgedBy,
        AcknowledgmentNotes = a.AcknowledgmentNotes
    };

    private static LabOrderDto MapOrderDto(LabOrder o) => new()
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
        ConsultationId = o.ConsultationId,
        AdmissionId = o.AdmissionId,
        EmergencyCaseId = o.EmergencyCaseId,
        OrderNumber = o.OrderNumber,
        Priority = o.Priority,
        ClinicalNotes = o.ClinicalNotes,
        Status = o.Status,
        OrderedAtUtc = o.OrderedAtUtc,
        CollectedAtUtc = o.CollectedAtUtc,
        VerifiedAtUtc = o.VerifiedAtUtc,
        ApprovedAtUtc = o.ApprovedAtUtc,
        ApprovedBy = o.ApprovedBy,
        Items = o.Items.OrderBy(i => i.TestName).Select(MapItemDto).ToList(),
        CriticalAlerts = o.CriticalAlerts.OrderByDescending(a => a.TriggeredAtUtc).Select(MapAlertDto).ToList()
    };
}

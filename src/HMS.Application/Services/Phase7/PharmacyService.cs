using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.Pharmacy;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase7;

public sealed class PharmacyService : IPharmacyService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly INumberSequenceService _sequenceService;
    private readonly ITransactionExecutor _txExecutor;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTime;

    public PharmacyService(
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

    public async Task<IReadOnlyList<MedicineDto>> GetMedicinesAsync(Guid? hospitalId, string? search, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Medicines.AsNoTracking().Include(m => m.Batches).AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(m => allowed.Contains(m.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListMedicines", cancellationToken);
            q = q.Where(m => m.HospitalId == hospitalId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            q = q.Where(m => m.Name.Contains(s) || m.GenericName.Contains(s) || m.Code.Contains(s));
        }

        var today = DateOnly.FromDateTime(_dateTime.UtcNow);
        var list = await q.OrderBy(m => m.Name).ToListAsync(cancellationToken);
        return list.Select(m => MapMedicineDto(m, today)).ToList();
    }

    public async Task<MedicineDto> CreateMedicineAsync(CreateMedicineRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateMedicine", cancellationToken);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _dbContext.Medicines.AnyAsync(m => m.HospitalId == request.HospitalId && m.Code == code, cancellationToken))
            throw new ConflictException($"Medicine code '{code}' already exists in this hospital.", "DUPLICATE_MEDICINE_CODE");

        var entity = new Medicine
        {
            HospitalId = request.HospitalId,
            Code = code,
            Name = request.Name.Trim(),
            GenericName = request.GenericName.Trim(),
            Manufacturer = request.Manufacturer?.Trim(),
            Category = request.Category.Trim(),
            DosageForm = request.DosageForm.Trim(),
            Strength = request.Strength.Trim(),
            UnitOfMeasure = request.UnitOfMeasure.Trim(),
            ReorderLevel = request.ReorderLevel,
            DefaultMrp = request.DefaultMrp,
            RequiresPrescription = request.RequiresPrescription,
            IsNarcotic = request.IsNarcotic,
            IsActive = true
        };

        _dbContext.Medicines.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "PHARMACY",
            "MEDICINE_CREATE",
            "Medicine",
            entity.Id.ToString(),
            $"Added medicine {entity.Code} ({entity.Name})",
            AuditActionStatus.Success,
            hospitalId: entity.HospitalId,
            cancellationToken: cancellationToken);

        return MapMedicineDto(entity, DateOnly.FromDateTime(_dateTime.UtcNow));
    }

    public async Task<IReadOnlyList<MedicineBatchDto>> GetBatchesAsync(
        Guid? hospitalId,
        Guid? branchId,
        Guid? medicineId,
        bool includeExpired,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(_dateTime.UtcNow);
        var q = _dbContext.MedicineBatches.AsNoTracking()
            .Include(b => b.Branch)
            .Include(b => b.Medicine)
            .AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(b => allowed.Contains(b.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListMedicineBatches", cancellationToken);
            q = q.Where(b => b.HospitalId == hospitalId.Value);
        }

        if (branchId.HasValue) q = q.Where(b => b.BranchId == branchId.Value);
        if (medicineId.HasValue) q = q.Where(b => b.MedicineId == medicineId.Value);
        if (!includeExpired) q = q.Where(b => b.ExpiryDate >= today && b.AvailableQuantity > 0);

        var rows = await q.OrderBy(b => b.ExpiryDate).ThenBy(b => b.ReceivedAtUtc).ToListAsync(cancellationToken);
        return rows.Select(b => MapBatchDto(b, today)).ToList();
    }

    public async Task<MedicineBatchDto> ReceiveBatchAsync(ReceiveMedicineBatchRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "ReceiveMedicineBatch", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "ReceiveMedicineBatch", cancellationToken);

        var now = _dateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        if (request.ExpiryDate < today)
            throw new ValidationAppException(["Cannot receive an already-expired medicine batch into active pharmacy stock."]);

        var batchId = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var med = await _dbContext.Medicines.AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == request.MedicineId && m.HospitalId == request.HospitalId && m.IsActive, ct)
                ?? throw new ValidationAppException(["Medicine not found or inactive."]);

            var branchOk = await _dbContext.HospitalBranches.AnyAsync(b => b.Id == request.BranchId && b.HospitalId == request.HospitalId && b.IsActive, ct);
            if (!branchOk) throw new ValidationAppException(["Branch not found or inactive."]);

            var batchNo = request.BatchNumber.Trim().ToUpperInvariant();
            if (await _dbContext.MedicineBatches.AnyAsync(b => b.BranchId == request.BranchId && b.MedicineId == med.Id && b.BatchNumber == batchNo, ct))
                throw new ConflictException($"Batch '{batchNo}' for '{med.Name}' already exists at this branch.", "DUPLICATE_MEDICINE_BATCH");

            var batch = new MedicineBatch
            {
                HospitalId = request.HospitalId,
                BranchId = request.BranchId,
                MedicineId = med.Id,
                SupplierId = request.SupplierId,
                BatchNumber = batchNo,
                ManufacturedDate = request.ManufacturedDate,
                ExpiryDate = request.ExpiryDate,
                ReceivedAtUtc = now,
                InitialQuantity = request.Quantity,
                AvailableQuantity = request.Quantity,
                PurchasePrice = request.PurchasePrice,
                SellingPrice = request.SellingPrice,
                IsActive = true
            };

            _dbContext.MedicineBatches.Add(batch);
            _dbContext.PharmacyStockLedgers.Add(new PharmacyStockLedger
            {
                HospitalId = request.HospitalId,
                BranchId = request.BranchId,
                MedicineId = med.Id,
                MedicineBatch = batch,
                MovementType = PharmacyLedgerType.BatchReceipt,
                QuantityDelta = request.Quantity,
                BalanceAfter = request.Quantity,
                ReferenceNumber = batchNo,
                Notes = "Initial batch intake",
                OccurredAtUtc = now,
                PerformedBy = _currentUser.UserName ?? _currentUser.UserId ?? "system"
            });

            await _dbContext.SaveChangesAsync(ct);
            return batch.Id;
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "PHARMACY",
            "PHARMACY_BATCH_RECEIVED",
            "MedicineBatch",
            batchId.ToString(),
            $"Received {request.Quantity} units of batch {request.BatchNumber}",
            AuditActionStatus.Success,
            hospitalId: request.HospitalId,
            branchId: request.BranchId,
            cancellationToken: cancellationToken);

        var saved = await _dbContext.MedicineBatches.AsNoTracking()
            .Include(b => b.Branch)
            .Include(b => b.Medicine)
            .FirstAsync(b => b.Id == batchId, cancellationToken);
        return MapBatchDto(saved, today);
    }

    public async Task<PagedResult<PharmacySaleDto>> GetSalesAsync(PharmacyListQuery query, CancellationToken cancellationToken = default)
    {
        var q = BaseSaleQuery();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(s => allowed.Contains(s.HospitalId));
        }

        if (query.HospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(query.HospitalId.Value, "ListPharmacySales", cancellationToken);
            q = q.Where(s => s.HospitalId == query.HospitalId.Value);
        }

        if (query.BranchId.HasValue) q = q.Where(s => s.BranchId == query.BranchId.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(x => x.SaleNumber.Contains(s) || (x.CustomerName != null && x.CustomerName.Contains(s)));
        }

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(s => s.DispensedAtUtc)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<PharmacySaleDto>
        {
            Items = items.Select(MapSaleDto).ToList(),
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<PharmacySaleDto> GetSaleByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var sale = await BaseSaleQuery().FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException("PharmacySale", id);

        await _tenantScope.EnsureHospitalAccessAsync(sale.HospitalId, "ViewPharmacySale", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(sale.HospitalId, sale.BranchId, "ViewPharmacySale", cancellationToken);
        return MapSaleDto(sale);
    }

    public async Task<PharmacySaleDto> DispensePrescriptionAsync(
        Guid prescriptionId,
        DispensePrescriptionRequest request,
        CancellationToken cancellationToken = default)
    {
        var preview = await _dbContext.Prescriptions.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == prescriptionId, cancellationToken)
            ?? throw new NotFoundException("Prescription", prescriptionId);

        await _tenantScope.EnsureHospitalAccessAsync(preview.HospitalId, "DispensePrescription", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(preview.HospitalId, preview.BranchId, "DispensePrescription", cancellationToken);

        var saleId = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var rx = await _dbContext.Prescriptions
                .Include(p => p.Hospital)
                .Include(p => p.Items)
                .FirstOrDefaultAsync(p => p.Id == prescriptionId, ct)
                ?? throw new NotFoundException("Prescription", prescriptionId);

            if (rx.Status is not PrescriptionStatus.Approved and not PrescriptionStatus.PartiallyDispensed)
                throw new ConflictException($"Prescription '{rx.PrescriptionNumber}' must be Approved before dispensing (current: {rx.Status}).");

            var now = _dateTime.UtcNow;
            var today = DateOnly.FromDateTime(now);
            var dateScope = now.ToString("yyyyMMdd");
            var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
            var saleNumber = await _sequenceService.NextFormattedNumberAsync(
                rx.HospitalId, "PHM_SALE_NO", $"{rx.Hospital.Code}-PHM-{dateScope}", dateScope, padWidth: 5, ct);

            var sale = new PharmacySale
            {
                HospitalId = rx.HospitalId,
                BranchId = rx.BranchId,
                SaleNumber = saleNumber,
                SaleType = PharmacySaleType.PrescriptionDispense,
                PatientId = rx.PatientId,
                PrescriptionId = rx.Id,
                AllocationStrategy = request.Strategy,
                Status = PharmacySaleStatus.Completed,
                DispensedAtUtc = now,
                DispensedBy = actor,
                Notes = request.Notes?.Trim()
            };

            decimal totalAmount = 0m;

            foreach (var line in request.Items)
            {
                var rxItem = rx.Items.FirstOrDefault(i => i.Id == line.PrescriptionItemId)
                    ?? throw new ValidationAppException([$"Prescription item '{line.PrescriptionItemId}' does not belong to this prescription."]);

                var remaining = rxItem.Quantity - rxItem.DispensedQuantity;
                if (line.Quantity > remaining)
                    throw new ConflictException($"Cannot dispense {line.Quantity} of '{rxItem.MedicineName}'; only {remaining} remaining on prescription.");

                var allocated = await AllocateAndDeductBatchesAsync(
                    rx.HospitalId, rx.BranchId, line.MedicineId, line.Quantity,
                    request.Strategy, today, now, actor, saleNumber, PharmacyLedgerType.DispenseOut, ct);

                foreach (var (batch, qty) in allocated)
                {
                    var lineTotal = batch.SellingPrice * qty;
                    totalAmount += lineTotal;
                    sale.Items.Add(new PharmacySaleItem
                    {
                        MedicineId = batch.MedicineId,
                        MedicineBatchId = batch.Id,
                        PrescriptionItemId = rxItem.Id,
                        MedicineName = batch.Medicine.Name,
                        BatchNumber = batch.BatchNumber,
                        ExpiryDate = batch.ExpiryDate,
                        Quantity = qty,
                        UnitPrice = batch.SellingPrice,
                        LineTotal = lineTotal
                    });
                }

                rxItem.DispensedQuantity += line.Quantity;
            }

            if (request.DiscountAmount > totalAmount)
                throw new ValidationAppException(["Discount amount cannot exceed total dispensed amount."]);

            sale.TotalAmount = totalAmount;
            sale.DiscountAmount = request.DiscountAmount;
            sale.NetAmount = totalAmount - request.DiscountAmount;

            rx.Status = rx.Items.All(i => i.DispensedQuantity >= i.Quantity)
                ? PrescriptionStatus.Dispensed
                : PrescriptionStatus.PartiallyDispensed;

            _dbContext.PharmacySales.Add(sale);
            await _dbContext.SaveChangesAsync(ct);
            return sale.Id;
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "PHARMACY",
            "PRESCRIPTION_DISPENSED",
            "PharmacySale",
            saleId.ToString(),
            $"Dispensed prescription {preview.PrescriptionNumber} using {request.Strategy}",
            AuditActionStatus.Success,
            hospitalId: preview.HospitalId,
            branchId: preview.BranchId,
            cancellationToken: cancellationToken);

        return await GetSaleByIdAsync(saleId, cancellationToken);
    }

    public async Task<PharmacySaleDto> CreateOtcSaleAsync(CreateOtcSaleRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateOtcSale", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "CreateOtcSale", cancellationToken);

        var saleId = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var hospital = await _dbContext.Hospitals.AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == request.HospitalId && h.IsActive, ct)
                ?? throw new NotFoundException("Hospital", request.HospitalId);

            var now = _dateTime.UtcNow;
            var today = DateOnly.FromDateTime(now);
            var dateScope = now.ToString("yyyyMMdd");
            var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
            var saleNumber = await _sequenceService.NextFormattedNumberAsync(
                request.HospitalId, "PHM_SALE_NO", $"{hospital.Code}-OTC-{dateScope}", dateScope, padWidth: 5, ct);

            var sale = new PharmacySale
            {
                HospitalId = request.HospitalId,
                BranchId = request.BranchId,
                SaleNumber = saleNumber,
                SaleType = PharmacySaleType.OtcSale,
                PatientId = request.PatientId,
                CustomerName = request.CustomerName?.Trim(),
                AllocationStrategy = request.Strategy,
                Status = PharmacySaleStatus.Completed,
                DispensedAtUtc = now,
                DispensedBy = actor,
                Notes = request.Notes?.Trim()
            };

            decimal totalAmount = 0m;
            foreach (var line in request.Items)
            {
                var med = await _dbContext.Medicines.AsNoTracking()
                    .FirstOrDefaultAsync(m => m.Id == line.MedicineId && m.HospitalId == request.HospitalId && m.IsActive, ct)
                    ?? throw new ValidationAppException([$"Medicine '{line.MedicineId}' not found or inactive."]);

                if (med.RequiresPrescription)
                    throw new ConflictException($"Medicine '{med.Name}' requires a valid clinical prescription and cannot be sold OTC.", "PRESCRIPTION_REQUIRED_FOR_MEDICINE");

                var allocated = await AllocateAndDeductBatchesAsync(
                    request.HospitalId, request.BranchId, line.MedicineId, line.Quantity,
                    request.Strategy, today, now, actor, saleNumber, PharmacyLedgerType.OtcSaleOut, ct);

                foreach (var (batch, qty) in allocated)
                {
                    var lineTotal = batch.SellingPrice * qty;
                    totalAmount += lineTotal;
                    sale.Items.Add(new PharmacySaleItem
                    {
                        MedicineId = batch.MedicineId,
                        MedicineBatchId = batch.Id,
                        MedicineName = batch.Medicine.Name,
                        BatchNumber = batch.BatchNumber,
                        ExpiryDate = batch.ExpiryDate,
                        Quantity = qty,
                        UnitPrice = batch.SellingPrice,
                        LineTotal = lineTotal
                    });
                }
            }

            if (request.DiscountAmount > totalAmount)
                throw new ValidationAppException(["Discount amount cannot exceed sale total."]);

            sale.TotalAmount = totalAmount;
            sale.DiscountAmount = request.DiscountAmount;
            sale.NetAmount = totalAmount - request.DiscountAmount;

            _dbContext.PharmacySales.Add(sale);
            await _dbContext.SaveChangesAsync(ct);
            return sale.Id;
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "PHARMACY",
            "PHARMACY_OTC_SALE",
            "PharmacySale",
            saleId.ToString(),
            $"Processed OTC sale using {request.Strategy}",
            AuditActionStatus.Success,
            hospitalId: request.HospitalId,
            branchId: request.BranchId,
            cancellationToken: cancellationToken);

        return await GetSaleByIdAsync(saleId, cancellationToken);
    }

    public async Task<PharmacyReturnDto> ProcessReturnAsync(
        Guid pharmacySaleId,
        CreatePharmacyReturnRequest request,
        CancellationToken cancellationToken = default)
    {
        var preview = await _dbContext.PharmacySales.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == pharmacySaleId, cancellationToken)
            ?? throw new NotFoundException("PharmacySale", pharmacySaleId);

        await _tenantScope.EnsureHospitalAccessAsync(preview.HospitalId, "ProcessPharmacyReturn", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(preview.HospitalId, preview.BranchId, "ProcessPharmacyReturn", cancellationToken);

        var returnEntity = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var sale = await _dbContext.PharmacySales
                .Include(s => s.Hospital)
                .Include(s => s.Items)
                .FirstOrDefaultAsync(s => s.Id == pharmacySaleId, ct)
                ?? throw new NotFoundException("PharmacySale", pharmacySaleId);

            var now = _dateTime.UtcNow;
            var today = DateOnly.FromDateTime(now);
            var dateScope = now.ToString("yyyyMMdd");
            var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
            var returnNumber = await _sequenceService.NextFormattedNumberAsync(
                sale.HospitalId, "PHM_RETURN_NO", $"{sale.Hospital.Code}-PHR-{dateScope}", dateScope, padWidth: 5, ct);

            var ret = new PharmacyReturn
            {
                HospitalId = sale.HospitalId,
                BranchId = sale.BranchId,
                PharmacySaleId = sale.Id,
                ReturnNumber = returnNumber,
                Reason = request.Reason.Trim(),
                RestockToBatch = request.RestockToBatch,
                ReturnedAtUtc = now,
                ProcessedBy = actor
            };

            decimal refundTotal = 0m;

            foreach (var line in request.Items)
            {
                var saleItem = sale.Items.FirstOrDefault(i => i.Id == line.PharmacySaleItemId)
                    ?? throw new ValidationAppException([$"Sale item '{line.PharmacySaleItemId}' does not belong to this pharmacy sale."]);

                var returnable = saleItem.Quantity - saleItem.ReturnedQuantity;
                if (line.QuantityToReturn > returnable)
                    throw new ConflictException($"Cannot return {line.QuantityToReturn} of '{saleItem.MedicineName}'; only {returnable} unit(s) eligible for return.");

                var refundAmount = saleItem.UnitPrice * line.QuantityToReturn;
                refundTotal += refundAmount;
                saleItem.ReturnedQuantity += line.QuantityToReturn;

                ret.Items.Add(new PharmacyReturnItem
                {
                    PharmacySaleItemId = saleItem.Id,
                    MedicineId = saleItem.MedicineId,
                    MedicineBatchId = saleItem.MedicineBatchId,
                    QuantityReturned = line.QuantityToReturn,
                    RefundAmount = refundAmount
                });

                if (request.RestockToBatch)
                {
                    var batch = await _dbContext.MedicineBatches.FirstAsync(b => b.Id == saleItem.MedicineBatchId, ct);
                    if (batch.ExpiryDate >= today)
                    {
                        batch.AvailableQuantity += line.QuantityToReturn;
                        _dbContext.PharmacyStockLedgers.Add(new PharmacyStockLedger
                        {
                            HospitalId = sale.HospitalId,
                            BranchId = sale.BranchId,
                            MedicineId = batch.MedicineId,
                            MedicineBatchId = batch.Id,
                            MovementType = PharmacyLedgerType.PatientReturnIn,
                            QuantityDelta = line.QuantityToReturn,
                            BalanceAfter = batch.AvailableQuantity,
                            ReferenceNumber = returnNumber,
                            Notes = request.Reason.Trim(),
                            OccurredAtUtc = now,
                            PerformedBy = actor
                        });
                    }
                }
            }

            ret.TotalRefundAmount = refundTotal;
            sale.Status = sale.Items.All(i => i.ReturnedQuantity >= i.Quantity)
                ? PharmacySaleStatus.Returned
                : PharmacySaleStatus.PartiallyReturned;

            _dbContext.PharmacyReturns.Add(ret);
            await _dbContext.SaveChangesAsync(ct);
            return ret;
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "PHARMACY",
            "PHARMACY_RETURN_PROCESSED",
            "PharmacyReturn",
            returnEntity.Id.ToString(),
            $"Processed pharmacy return {returnEntity.ReturnNumber} (Refund: {returnEntity.TotalRefundAmount:N2})",
            AuditActionStatus.Success,
            hospitalId: returnEntity.HospitalId,
            branchId: returnEntity.BranchId,
            cancellationToken: cancellationToken);

        return new PharmacyReturnDto
        {
            Id = returnEntity.Id,
            PharmacySaleId = returnEntity.PharmacySaleId,
            ReturnNumber = returnEntity.ReturnNumber,
            Reason = returnEntity.Reason,
            TotalRefundAmount = returnEntity.TotalRefundAmount,
            RestockToBatch = returnEntity.RestockToBatch,
            ReturnedAtUtc = returnEntity.ReturnedAtUtc,
            ProcessedBy = returnEntity.ProcessedBy
        };
    }

    public async Task<PharmacyAlertsDto> GetAlertsAsync(Guid? hospitalId, int expiryDaysThreshold = 30, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(_dateTime.UtcNow);
        var horizon = today.AddDays(expiryDaysThreshold);

        var medsQ = _dbContext.Medicines.AsNoTracking().Include(m => m.Batches).Where(m => m.IsActive).AsQueryable();
        var batchQ = _dbContext.MedicineBatches.AsNoTracking().Include(b => b.Branch).Include(b => b.Medicine).Where(b => b.AvailableQuantity > 0).AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            medsQ = medsQ.Where(m => allowed.Contains(m.HospitalId));
            batchQ = batchQ.Where(b => allowed.Contains(b.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ViewPharmacyAlerts", cancellationToken);
            medsQ = medsQ.Where(m => m.HospitalId == hospitalId.Value);
            batchQ = batchQ.Where(b => b.HospitalId == hospitalId.Value);
        }

        var meds = await medsQ.ToListAsync(cancellationToken);
        var batches = await batchQ.OrderBy(b => b.ExpiryDate).ToListAsync(cancellationToken);

        return new PharmacyAlertsDto
        {
            LowStockMedicines = meds.Select(m => MapMedicineDto(m, today)).Where(m => m.IsLowStock).ToList(),
            ExpiringSoonBatches = batches.Where(b => b.ExpiryDate >= today && b.ExpiryDate <= horizon).Select(b => MapBatchDto(b, today)).ToList(),
            ExpiredBatchesWithStock = batches.Where(b => b.ExpiryDate < today).Select(b => MapBatchDto(b, today)).ToList()
        };
    }

    private async Task<List<(MedicineBatch Batch, int Qty)>> AllocateAndDeductBatchesAsync(
        Guid hospitalId,
        Guid branchId,
        Guid medicineId,
        int requestedQty,
        StockAllocationStrategy strategy,
        DateOnly today,
        DateTime now,
        string actor,
        string referenceNumber,
        PharmacyLedgerType ledgerType,
        CancellationToken ct)
    {
        var med = await _dbContext.Medicines.AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == medicineId && m.HospitalId == hospitalId && m.IsActive, ct)
            ?? throw new ValidationAppException([$"Medicine '{medicineId}' was not found or is inactive."]);

        var query = _dbContext.MedicineBatches
            .Include(b => b.Medicine)
            .Where(b => b.HospitalId == hospitalId
                        && b.BranchId == branchId
                        && b.MedicineId == medicineId
                        && b.IsActive
                        && b.AvailableQuantity > 0
                        && b.ExpiryDate >= today);

        var eligible = strategy == StockAllocationStrategy.FEFO
            ? await query.OrderBy(b => b.ExpiryDate).ThenBy(b => b.ReceivedAtUtc).ToListAsync(ct)
            : await query.OrderBy(b => b.ReceivedAtUtc).ThenBy(b => b.ExpiryDate).ToListAsync(ct);

        var totalAvailable = eligible.Sum(b => b.AvailableQuantity);
        if (totalAvailable < requestedQty)
        {
            throw new ConflictException(
                $"Insufficient non-expired stock for '{med.Name}'. Requested {requestedQty}, available non-expired {totalAvailable}.",
                "INSUFFICIENT_NON_EXPIRED_STOCK");
        }

        var allocations = new List<(MedicineBatch Batch, int Qty)>();
        var remaining = requestedQty;

        foreach (var batch in eligible)
        {
            if (remaining == 0) break;
            var take = Math.Min(remaining, batch.AvailableQuantity);
            batch.AvailableQuantity -= take;
            remaining -= take;

            allocations.Add((batch, take));
            _dbContext.PharmacyStockLedgers.Add(new PharmacyStockLedger
            {
                HospitalId = hospitalId,
                BranchId = branchId,
                MedicineId = medicineId,
                MedicineBatchId = batch.Id,
                MovementType = ledgerType,
                QuantityDelta = -take,
                BalanceAfter = batch.AvailableQuantity,
                ReferenceNumber = referenceNumber,
                Notes = $"{strategy} allocation",
                OccurredAtUtc = now,
                PerformedBy = actor
            });
        }

        return allocations;
    }

    private IQueryable<PharmacySale> BaseSaleQuery() => _dbContext.PharmacySales
        .AsNoTracking()
        .Include(s => s.Branch)
        .Include(s => s.Patient)
        .Include(s => s.Items);

    private static MedicineDto MapMedicineDto(Medicine m, DateOnly today)
    {
        var nonExpired = m.Batches.Where(b => b.IsActive && b.ExpiryDate >= today).Sum(b => b.AvailableQuantity);
        return new MedicineDto
        {
            Id = m.Id,
            HospitalId = m.HospitalId,
            Code = m.Code,
            Name = m.Name,
            GenericName = m.GenericName,
            Manufacturer = m.Manufacturer,
            Category = m.Category,
            DosageForm = m.DosageForm,
            Strength = m.Strength,
            UnitOfMeasure = m.UnitOfMeasure,
            ReorderLevel = m.ReorderLevel,
            DefaultMrp = m.DefaultMrp,
            RequiresPrescription = m.RequiresPrescription,
            IsNarcotic = m.IsNarcotic,
            IsActive = m.IsActive,
            NonExpiredAvailableStock = nonExpired,
            IsLowStock = nonExpired <= m.ReorderLevel
        };
    }

    private static MedicineBatchDto MapBatchDto(MedicineBatch b, DateOnly today) => new()
    {
        Id = b.Id,
        HospitalId = b.HospitalId,
        BranchId = b.BranchId,
        BranchName = b.Branch.Name,
        MedicineId = b.MedicineId,
        MedicineName = b.Medicine.Name,
        SupplierId = b.SupplierId,
        BatchNumber = b.BatchNumber,
        ManufacturedDate = b.ManufacturedDate,
        ExpiryDate = b.ExpiryDate,
        ReceivedAtUtc = b.ReceivedAtUtc,
        InitialQuantity = b.InitialQuantity,
        AvailableQuantity = b.AvailableQuantity,
        PurchasePrice = b.PurchasePrice,
        SellingPrice = b.SellingPrice,
        IsExpired = b.ExpiryDate < today,
        IsActive = b.IsActive
    };

    private static PharmacySaleDto MapSaleDto(PharmacySale s) => new()
    {
        Id = s.Id,
        HospitalId = s.HospitalId,
        BranchId = s.BranchId,
        BranchName = s.Branch.Name,
        SaleNumber = s.SaleNumber,
        SaleType = s.SaleType,
        PatientId = s.PatientId,
        PatientName = s.Patient?.FullName,
        PrescriptionId = s.PrescriptionId,
        CustomerName = s.CustomerName,
        TotalAmount = s.TotalAmount,
        DiscountAmount = s.DiscountAmount,
        NetAmount = s.NetAmount,
        AllocationStrategy = s.AllocationStrategy,
        Status = s.Status,
        DispensedAtUtc = s.DispensedAtUtc,
        DispensedBy = s.DispensedBy,
        Items = s.Items.Select(i => new PharmacySaleItemDto
        {
            Id = i.Id,
            MedicineId = i.MedicineId,
            MedicineBatchId = i.MedicineBatchId,
            PrescriptionItemId = i.PrescriptionItemId,
            MedicineName = i.MedicineName,
            BatchNumber = i.BatchNumber,
            ExpiryDate = i.ExpiryDate,
            Quantity = i.Quantity,
            ReturnedQuantity = i.ReturnedQuantity,
            UnitPrice = i.UnitPrice,
            LineTotal = i.LineTotal
        }).ToList()
    };
}

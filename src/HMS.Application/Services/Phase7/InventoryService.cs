using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.Inventory;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase7;

public sealed class InventoryService : IInventoryService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly INumberSequenceService _sequenceService;
    private readonly ITransactionExecutor _txExecutor;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTime;

    public InventoryService(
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

    public async Task<IReadOnlyList<SupplierDto>> GetSuppliersAsync(Guid? hospitalId, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Suppliers.AsNoTracking().AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(s => allowed.Contains(s.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListSuppliers", cancellationToken);
            q = q.Where(s => s.HospitalId == hospitalId.Value);
        }

        return await q.OrderBy(s => s.Name).Select(s => new SupplierDto
        {
            Id = s.Id,
            HospitalId = s.HospitalId,
            Code = s.Code,
            Name = s.Name,
            ContactPerson = s.ContactPerson,
            Phone = s.Phone,
            Email = s.Email,
            TaxNumber = s.TaxNumber,
            PaymentTerms = s.PaymentTerms,
            IsActive = s.IsActive
        }).ToListAsync(cancellationToken);
    }

    public async Task<SupplierDto> CreateSupplierAsync(CreateSupplierRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateSupplier", cancellationToken);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _dbContext.Suppliers.AnyAsync(s => s.HospitalId == request.HospitalId && s.Code == code, cancellationToken))
            throw new ConflictException($"Supplier code '{code}' already exists in this hospital.", "DUPLICATE_SUPPLIER_CODE");

        var entity = new Supplier
        {
            HospitalId = request.HospitalId,
            Code = code,
            Name = request.Name.Trim(),
            ContactPerson = request.ContactPerson?.Trim(),
            Phone = request.Phone?.Trim(),
            Email = request.Email?.Trim(),
            TaxNumber = request.TaxNumber?.Trim(),
            Address = request.Address?.Trim(),
            PaymentTerms = request.PaymentTerms?.Trim(),
            IsActive = true
        };

        _dbContext.Suppliers.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "INVENTORY",
            "SUPPLIER_CREATE",
            "Supplier",
            entity.Id.ToString(),
            $"Registered supplier {entity.Code} ({entity.Name})",
            AuditActionStatus.Success,
            hospitalId: entity.HospitalId,
            cancellationToken: cancellationToken);

        return new SupplierDto
        {
            Id = entity.Id,
            HospitalId = entity.HospitalId,
            Code = entity.Code,
            Name = entity.Name,
            ContactPerson = entity.ContactPerson,
            Phone = entity.Phone,
            Email = entity.Email,
            TaxNumber = entity.TaxNumber,
            PaymentTerms = entity.PaymentTerms,
            IsActive = entity.IsActive
        };
    }

    public async Task<IReadOnlyList<InventoryItemDto>> GetItemsAsync(Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.InventoryItems.AsNoTracking().Include(i => i.StockBalances).AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(i => allowed.Contains(i.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListInventoryItems", cancellationToken);
            q = q.Where(i => i.HospitalId == hospitalId.Value);
        }

        var items = await q.OrderBy(i => i.Name).ToListAsync(cancellationToken);
        return items.Select(i =>
        {
            var qty = branchId.HasValue
                ? i.StockBalances.Where(b => b.BranchId == branchId.Value).Sum(b => b.QuantityOnHand)
                : i.StockBalances.Sum(b => b.QuantityOnHand);

            return new InventoryItemDto
            {
                Id = i.Id,
                HospitalId = i.HospitalId,
                Code = i.Code,
                Name = i.Name,
                Category = i.Category,
                UnitOfMeasure = i.UnitOfMeasure,
                ReorderLevel = i.ReorderLevel,
                StandardCost = i.StandardCost,
                TotalQuantityOnHand = qty,
                IsLowStock = qty <= i.ReorderLevel,
                IsActive = i.IsActive
            };
        }).ToList();
    }

    public async Task<InventoryItemDto> CreateItemAsync(CreateInventoryItemRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateInventoryItem", cancellationToken);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _dbContext.InventoryItems.AnyAsync(i => i.HospitalId == request.HospitalId && i.Code == code, cancellationToken))
            throw new ConflictException($"Inventory item code '{code}' already exists in this hospital.", "DUPLICATE_INVENTORY_ITEM_CODE");

        var entity = new InventoryItem
        {
            HospitalId = request.HospitalId,
            Code = code,
            Name = request.Name.Trim(),
            Category = request.Category.Trim(),
            UnitOfMeasure = request.UnitOfMeasure.Trim(),
            ReorderLevel = request.ReorderLevel,
            StandardCost = request.StandardCost,
            Description = request.Description?.Trim(),
            IsActive = true
        };

        _dbContext.InventoryItems.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "INVENTORY",
            "INVENTORY_ITEM_CREATE",
            "InventoryItem",
            entity.Id.ToString(),
            $"Configured inventory item {entity.Code} ({entity.Name})",
            AuditActionStatus.Success,
            hospitalId: entity.HospitalId,
            cancellationToken: cancellationToken);

        return new InventoryItemDto
        {
            Id = entity.Id,
            HospitalId = entity.HospitalId,
            Code = entity.Code,
            Name = entity.Name,
            Category = entity.Category,
            UnitOfMeasure = entity.UnitOfMeasure,
            ReorderLevel = entity.ReorderLevel,
            StandardCost = entity.StandardCost,
            TotalQuantityOnHand = 0,
            IsLowStock = true,
            IsActive = entity.IsActive
        };
    }

    public async Task<IReadOnlyList<StockRequisitionDto>> GetRequisitionsAsync(Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.StockRequisitions.AsNoTracking()
            .Include(r => r.Branch)
            .Include(r => r.Department)
            .Include(r => r.Items).ThenInclude(i => i.InventoryItem)
            .AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(r => allowed.Contains(r.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListRequisitions", cancellationToken);
            q = q.Where(r => r.HospitalId == hospitalId.Value);
        }

        if (branchId.HasValue) q = q.Where(r => r.BranchId == branchId.Value);

        var rows = await q.OrderByDescending(r => r.RequestedAtUtc).ToListAsync(cancellationToken);
        return rows.Select(MapRequisitionDto).ToList();
    }

    public async Task<StockRequisitionDto> CreateRequisitionAsync(CreateStockRequisitionRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateRequisition", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "CreateRequisition", cancellationToken);

        var reqId = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var hospital = await _dbContext.Hospitals.AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == request.HospitalId && h.IsActive, ct)
                ?? throw new NotFoundException("Hospital", request.HospitalId);

            if (!await _dbContext.HospitalBranches.AnyAsync(b => b.Id == request.BranchId && b.HospitalId == request.HospitalId && b.IsActive, ct))
                throw new ValidationAppException(["Invalid or inactive branch."]);

            if (!await _dbContext.Departments.AnyAsync(d => d.Id == request.DepartmentId && d.HospitalId == request.HospitalId && d.IsActive, ct))
                throw new ValidationAppException(["Invalid or inactive department."]);

            var itemIds = request.Items.Select(i => i.InventoryItemId).Distinct().ToList();
            var validCount = await _dbContext.InventoryItems.CountAsync(i => i.HospitalId == request.HospitalId && itemIds.Contains(i.Id) && i.IsActive, ct);
            if (validCount != itemIds.Count)
                throw new ValidationAppException(["One or more selected inventory items are invalid or inactive."]);

            var now = _dateTime.UtcNow;
            var dateScope = now.ToString("yyyyMMdd");
            var reqNumber = await _sequenceService.NextFormattedNumberAsync(
                request.HospitalId, "INV_REQ_NO", $"{hospital.Code}-REQ-{dateScope}", dateScope, padWidth: 5, ct);

            var req = new StockRequisition
            {
                HospitalId = request.HospitalId,
                BranchId = request.BranchId,
                DepartmentId = request.DepartmentId,
                RequisitionNumber = reqNumber,
                Status = RequisitionStatus.Submitted,
                RequestedAtUtc = now,
                RequestedBy = _currentUser.UserName ?? _currentUser.UserId ?? "system",
                Notes = request.Notes?.Trim()
            };

            foreach (var line in request.Items)
            {
                req.Items.Add(new StockRequisitionItem
                {
                    InventoryItemId = line.InventoryItemId,
                    RequestedQuantity = line.RequestedQuantity
                });
            }

            _dbContext.StockRequisitions.Add(req);
            await _dbContext.SaveChangesAsync(ct);
            return req.Id;
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "INVENTORY",
            "REQUISITION_CREATE",
            "StockRequisition",
            reqId.ToString(),
            "Submitted department stock requisition",
            AuditActionStatus.Success,
            hospitalId: request.HospitalId,
            branchId: request.BranchId,
            cancellationToken: cancellationToken);

        var saved = await _dbContext.StockRequisitions.AsNoTracking()
            .Include(r => r.Branch).Include(r => r.Department).Include(r => r.Items).ThenInclude(i => i.InventoryItem)
            .FirstAsync(r => r.Id == reqId, cancellationToken);
        return MapRequisitionDto(saved);
    }

    public async Task<StockRequisitionDto> DecideRequisitionAsync(
        Guid requisitionId,
        ApproveRequisitionRequest request,
        CancellationToken cancellationToken = default)
    {
        var req = await _dbContext.StockRequisitions
            .Include(r => r.Branch).Include(r => r.Department).Include(r => r.Items).ThenInclude(i => i.InventoryItem)
            .FirstOrDefaultAsync(r => r.Id == requisitionId, cancellationToken)
            ?? throw new NotFoundException("StockRequisition", requisitionId);

        await _tenantScope.EnsureHospitalAccessAsync(req.HospitalId, "DecideRequisition", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(req.HospitalId, req.BranchId, "DecideRequisition", cancellationToken);

        if (req.Status is not RequisitionStatus.Submitted and not RequisitionStatus.Draft)
            throw new ConflictException($"Requisition '{req.RequisitionNumber}' is already '{req.Status}'.");

        var now = _dateTime.UtcNow;
        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";

        if (request.Approve)
        {
            req.Status = RequisitionStatus.Approved;
            req.ApprovedAtUtc = now;
            req.ApprovedBy = actor;
            foreach (var item in req.Items)
                item.ApprovedQuantity = item.RequestedQuantity;
        }
        else
        {
            req.Status = RequisitionStatus.Rejected;
            req.RejectionReason = request.RejectionReason?.Trim() ?? "Rejected by Inventory Manager";
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "INVENTORY",
            request.Approve ? "REQUISITION_APPROVED" : "REQUISITION_REJECTED",
            "StockRequisition",
            req.Id.ToString(),
            $"{(request.Approve ? "Approved" : "Rejected")} requisition {req.RequisitionNumber}",
            AuditActionStatus.Success,
            hospitalId: req.HospitalId,
            branchId: req.BranchId,
            cancellationToken: cancellationToken);

        return MapRequisitionDto(req);
    }

    public async Task<StockRequisitionDto> IssueRequisitionAsync(Guid requisitionId, CancellationToken cancellationToken = default)
    {
        var preview = await _dbContext.StockRequisitions.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == requisitionId, cancellationToken)
            ?? throw new NotFoundException("StockRequisition", requisitionId);

        await _tenantScope.EnsureHospitalAccessAsync(preview.HospitalId, "IssueRequisition", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(preview.HospitalId, preview.BranchId, "IssueRequisition", cancellationToken);

        await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var req = await _dbContext.StockRequisitions
                .Include(r => r.Items).ThenInclude(i => i.InventoryItem)
                .FirstOrDefaultAsync(r => r.Id == requisitionId, ct)
                ?? throw new NotFoundException("StockRequisition", requisitionId);

            if (req.Status != RequisitionStatus.Approved)
                throw new ConflictException($"Requisition '{req.RequisitionNumber}' must be Approved before stock issue.");

            var now = _dateTime.UtcNow;
            var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";

            foreach (var line in req.Items)
            {
                var qtyToIssue = line.ApprovedQuantity > 0 ? line.ApprovedQuantity : line.RequestedQuantity;
                await UpdateStockBalanceAndPostLedgerAsync(
                    req.HospitalId, req.BranchId, req.DepartmentId, line.InventoryItemId,
                    -qtyToIssue, StockMovementType.DepartmentIssue, req.RequisitionNumber,
                    $"Issued to department for {req.RequisitionNumber}", now, actor, ct);
                line.IssuedQuantity = qtyToIssue;
            }

            req.Status = RequisitionStatus.Fulfilled;
            await _dbContext.SaveChangesAsync(ct);
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "INVENTORY",
            "REQUISITION_ISSUED",
            "StockRequisition",
            requisitionId.ToString(),
            $"Issued stock for requisition {preview.RequisitionNumber}",
            AuditActionStatus.Success,
            hospitalId: preview.HospitalId,
            branchId: preview.BranchId,
            cancellationToken: cancellationToken);

        var updated = await _dbContext.StockRequisitions.AsNoTracking()
            .Include(r => r.Branch).Include(r => r.Department).Include(r => r.Items).ThenInclude(i => i.InventoryItem)
            .FirstAsync(r => r.Id == requisitionId, cancellationToken);
        return MapRequisitionDto(updated);
    }

    public async Task<IReadOnlyList<PurchaseOrderDto>> GetPurchaseOrdersAsync(Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.PurchaseOrders.AsNoTracking()
            .Include(p => p.Branch)
            .Include(p => p.Supplier)
            .Include(p => p.Items).ThenInclude(i => i.InventoryItem)
            .AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(p => allowed.Contains(p.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListPurchaseOrders", cancellationToken);
            q = q.Where(p => p.HospitalId == hospitalId.Value);
        }

        if (branchId.HasValue) q = q.Where(p => p.BranchId == branchId.Value);

        var rows = await q.OrderByDescending(p => p.OrderDateUtc).ToListAsync(cancellationToken);
        return rows.Select(MapPurchaseOrderDto).ToList();
    }

    public async Task<PurchaseOrderDto> CreatePurchaseOrderAsync(CreatePurchaseOrderRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreatePurchaseOrder", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "CreatePurchaseOrder", cancellationToken);

        var poId = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var hospital = await _dbContext.Hospitals.AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == request.HospitalId && h.IsActive, ct)
                ?? throw new NotFoundException("Hospital", request.HospitalId);

            if (!await _dbContext.HospitalBranches.AnyAsync(b => b.Id == request.BranchId && b.HospitalId == request.HospitalId && b.IsActive, ct))
                throw new ValidationAppException(["Invalid or inactive branch."]);

            if (!await _dbContext.Suppliers.AnyAsync(s => s.Id == request.SupplierId && s.HospitalId == request.HospitalId && s.IsActive, ct))
                throw new ValidationAppException(["Supplier not found or inactive."]);

            var itemIds = request.Items.Select(i => i.InventoryItemId).Distinct().ToList();
            if (await _dbContext.InventoryItems.CountAsync(i => i.HospitalId == request.HospitalId && itemIds.Contains(i.Id) && i.IsActive, ct) != itemIds.Count)
                throw new ValidationAppException(["One or more selected inventory items are invalid or inactive."]);

            var now = _dateTime.UtcNow;
            var dateScope = now.ToString("yyyyMMdd");
            var poNumber = await _sequenceService.NextFormattedNumberAsync(
                request.HospitalId, "INV_PO_NO", $"{hospital.Code}-PO-{dateScope}", dateScope, padWidth: 5, ct);

            var po = new PurchaseOrder
            {
                HospitalId = request.HospitalId,
                BranchId = request.BranchId,
                SupplierId = request.SupplierId,
                StockRequisitionId = request.StockRequisitionId,
                OrderNumber = poNumber,
                Status = PurchaseOrderStatus.Draft,
                OrderDateUtc = now,
                ExpectedDeliveryDate = request.ExpectedDeliveryDate,
                Notes = request.Notes?.Trim()
            };

            decimal total = 0m;
            foreach (var line in request.Items)
            {
                var lineTotal = line.OrderedQuantity * line.UnitCost;
                total += lineTotal;
                po.Items.Add(new PurchaseOrderItem
                {
                    InventoryItemId = line.InventoryItemId,
                    OrderedQuantity = line.OrderedQuantity,
                    UnitCost = line.UnitCost,
                    LineTotal = lineTotal
                });
            }

            po.TotalAmount = total;
            _dbContext.PurchaseOrders.Add(po);
            await _dbContext.SaveChangesAsync(ct);
            return po.Id;
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "INVENTORY",
            "PURCHASE_ORDER_CREATE",
            "PurchaseOrder",
            poId.ToString(),
            "Created draft supplier Purchase Order",
            AuditActionStatus.Success,
            hospitalId: request.HospitalId,
            branchId: request.BranchId,
            cancellationToken: cancellationToken);

        var saved = await _dbContext.PurchaseOrders.AsNoTracking()
            .Include(p => p.Branch).Include(p => p.Supplier).Include(p => p.Items).ThenInclude(i => i.InventoryItem)
            .FirstAsync(p => p.Id == poId, cancellationToken);
        return MapPurchaseOrderDto(saved);
    }

    public async Task<PurchaseOrderDto> ApprovePurchaseOrderAsync(Guid purchaseOrderId, CancellationToken cancellationToken = default)
    {
        var po = await _dbContext.PurchaseOrders
            .Include(p => p.Branch).Include(p => p.Supplier).Include(p => p.Items).ThenInclude(i => i.InventoryItem)
            .FirstOrDefaultAsync(p => p.Id == purchaseOrderId, cancellationToken)
            ?? throw new NotFoundException("PurchaseOrder", purchaseOrderId);

        await _tenantScope.EnsureHospitalAccessAsync(po.HospitalId, "ApprovePurchaseOrder", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(po.HospitalId, po.BranchId, "ApprovePurchaseOrder", cancellationToken);

        if (po.Status != PurchaseOrderStatus.Draft)
            throw new ConflictException($"Purchase order '{po.OrderNumber}' is already '{po.Status}'.");

        po.Status = PurchaseOrderStatus.Approved;
        po.ApprovedAtUtc = _dateTime.UtcNow;
        po.ApprovedBy = _currentUser.UserName ?? _currentUser.UserId ?? "system";

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "INVENTORY",
            "PURCHASE_ORDER_APPROVED",
            "PurchaseOrder",
            po.Id.ToString(),
            $"Approved PO {po.OrderNumber} (Total: {po.TotalAmount:N2})",
            AuditActionStatus.Success,
            hospitalId: po.HospitalId,
            branchId: po.BranchId,
            cancellationToken: cancellationToken);

        return MapPurchaseOrderDto(po);
    }

    public async Task<GoodsReceiptDto> ReceiveGoodsAsync(
        Guid purchaseOrderId,
        CreateGoodsReceiptRequest request,
        CancellationToken cancellationToken = default)
    {
        var preview = await _dbContext.PurchaseOrders.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == purchaseOrderId, cancellationToken)
            ?? throw new NotFoundException("PurchaseOrder", purchaseOrderId);

        await _tenantScope.EnsureHospitalAccessAsync(preview.HospitalId, "ReceiveGoods", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(preview.HospitalId, preview.BranchId, "ReceiveGoods", cancellationToken);

        var grnId = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var po = await _dbContext.PurchaseOrders
                .Include(p => p.Hospital)
                .Include(p => p.Supplier)
                .Include(p => p.Items)
                .FirstOrDefaultAsync(p => p.Id == purchaseOrderId, ct)
                ?? throw new NotFoundException("PurchaseOrder", purchaseOrderId);

            if (po.Status is not PurchaseOrderStatus.Approved and not PurchaseOrderStatus.PartiallyReceived)
                throw new ConflictException($"Purchase order '{po.OrderNumber}' must be Approved before receiving goods (current: {po.Status}).", "PO_NOT_APPROVED");

            var now = _dateTime.UtcNow;
            var dateScope = now.ToString("yyyyMMdd");
            var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
            var grnNumber = await _sequenceService.NextFormattedNumberAsync(
                po.HospitalId, "INV_GRN_NO", $"{po.Hospital.Code}-GRN-{dateScope}", dateScope, padWidth: 5, ct);

            var grn = new GoodsReceiptNote
            {
                HospitalId = po.HospitalId,
                BranchId = po.BranchId,
                PurchaseOrderId = po.Id,
                SupplierId = po.SupplierId,
                GrnNumber = grnNumber,
                SupplierInvoiceNumber = request.SupplierInvoiceNumber?.Trim(),
                ReceivedAtUtc = now,
                ReceivedBy = actor,
                Notes = request.Notes?.Trim()
            };

            foreach (var line in request.Items)
            {
                var poItem = po.Items.FirstOrDefault(i => i.Id == line.PurchaseOrderItemId)
                    ?? throw new ValidationAppException([$"PO item '{line.PurchaseOrderItemId}' does not belong to PO {po.OrderNumber}."]);

                var remaining = poItem.OrderedQuantity - poItem.ReceivedQuantity;
                if (line.ReceivedQuantity > remaining)
                    throw new ConflictException($"Cannot receive {line.ReceivedQuantity}; only {remaining} unit(s) remaining on PO item.");

                poItem.ReceivedQuantity += line.ReceivedQuantity;

                grn.Items.Add(new GoodsReceiptItem
                {
                    PurchaseOrderItemId = poItem.Id,
                    InventoryItemId = poItem.InventoryItemId,
                    ReceivedQuantity = line.ReceivedQuantity,
                    UnitCost = poItem.UnitCost,
                    LotNumber = line.LotNumber?.Trim(),
                    ExpiryDate = line.ExpiryDate
                });

                await UpdateStockBalanceAndPostLedgerAsync(
                    po.HospitalId, po.BranchId, null, poItem.InventoryItemId,
                    line.ReceivedQuantity, StockMovementType.GoodsReceipt, grnNumber,
                    $"GRN from {po.Supplier.Name} ({po.OrderNumber})", now, actor, ct);
            }

            po.Status = po.Items.All(i => i.ReceivedQuantity >= i.OrderedQuantity)
                ? PurchaseOrderStatus.Received
                : PurchaseOrderStatus.PartiallyReceived;

            _dbContext.GoodsReceiptNotes.Add(grn);
            await _dbContext.SaveChangesAsync(ct);
            return grn.Id;
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "INVENTORY",
            "GOODS_RECEIPT_POSTED",
            "GoodsReceiptNote",
            grnId.ToString(),
            $"Posted GRN against PO {preview.OrderNumber}",
            AuditActionStatus.Success,
            hospitalId: preview.HospitalId,
            branchId: preview.BranchId,
            cancellationToken: cancellationToken);

        var saved = await _dbContext.GoodsReceiptNotes.AsNoTracking()
            .Include(g => g.PurchaseOrder)
            .Include(g => g.Supplier)
            .FirstAsync(g => g.Id == grnId, cancellationToken);

        return new GoodsReceiptDto
        {
            Id = saved.Id,
            PurchaseOrderId = saved.PurchaseOrderId,
            GrnNumber = saved.GrnNumber,
            OrderNumber = saved.PurchaseOrder.OrderNumber,
            SupplierName = saved.Supplier.Name,
            SupplierInvoiceNumber = saved.SupplierInvoiceNumber,
            ReceivedAtUtc = saved.ReceivedAtUtc,
            ReceivedBy = saved.ReceivedBy
        };
    }

    public async Task<StockMovementLedgerDto> AdjustStockAsync(AdjustInventoryStockRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "AdjustStock", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "AdjustStock", cancellationToken);

        var ledgerId = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var now = _dateTime.UtcNow;
            var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
            var movement = request.QuantityDelta > 0 ? StockMovementType.AdjustmentIncrease : StockMovementType.AdjustmentDecrease;

            var entry = await UpdateStockBalanceAndPostLedgerAsync(
                request.HospitalId, request.BranchId, null, request.InventoryItemId,
                request.QuantityDelta, movement, "MANUAL-ADJ", request.Notes.Trim(), now, actor, ct);

            await _dbContext.SaveChangesAsync(ct);
            return entry.Id;
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "INVENTORY",
            "INVENTORY_STOCK_ADJUSTED",
            "StockMovementLedger",
            ledgerId.ToString(),
            $"Adjusted stock by {request.QuantityDelta}: {request.Notes}",
            AuditActionStatus.Success,
            hospitalId: request.HospitalId,
            branchId: request.BranchId,
            cancellationToken: cancellationToken);

        var saved = await _dbContext.StockMovementLedgers.AsNoTracking()
            .Include(l => l.Branch)
            .Include(l => l.InventoryItem)
            .FirstAsync(l => l.Id == ledgerId, cancellationToken);
        return MapLedgerDto(saved);
    }

    public async Task<IReadOnlyList<StockMovementLedgerDto>> GetStockLedgerAsync(Guid? hospitalId, Guid? inventoryItemId, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.StockMovementLedgers.AsNoTracking()
            .Include(l => l.Branch)
            .Include(l => l.InventoryItem)
            .AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(l => allowed.Contains(l.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ViewStockLedger", cancellationToken);
            q = q.Where(l => l.HospitalId == hospitalId.Value);
        }

        if (inventoryItemId.HasValue) q = q.Where(l => l.InventoryItemId == inventoryItemId.Value);

        var rows = await q.OrderByDescending(l => l.OccurredAtUtc).Take(200).ToListAsync(cancellationToken);
        return rows.Select(MapLedgerDto).ToList();
    }

    private async Task<StockMovementLedger> UpdateStockBalanceAndPostLedgerAsync(
        Guid hospitalId,
        Guid branchId,
        Guid? departmentId,
        Guid inventoryItemId,
        int quantityDelta,
        StockMovementType movementType,
        string referenceNumber,
        string notes,
        DateTime now,
        string actor,
        CancellationToken ct)
    {
        var item = await _dbContext.InventoryItems.AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == inventoryItemId && i.HospitalId == hospitalId && i.IsActive, ct)
            ?? throw new ValidationAppException([$"Inventory item '{inventoryItemId}' not found or inactive."]);

        var balance = await _dbContext.InventoryStockBalances
            .FirstOrDefaultAsync(b => b.HospitalId == hospitalId && b.BranchId == branchId && b.InventoryItemId == inventoryItemId, ct);

        if (balance is null)
        {
            if (quantityDelta < 0)
                throw new ConflictException($"Insufficient stock for '{item.Name}'. Available: 0, requested deduction: {Math.Abs(quantityDelta)}.", "INSUFFICIENT_INVENTORY_STOCK");

            balance = new InventoryStockBalance
            {
                HospitalId = hospitalId,
                BranchId = branchId,
                InventoryItemId = inventoryItemId,
                QuantityOnHand = quantityDelta,
                LastUpdatedAtUtc = now
            };
            _dbContext.InventoryStockBalances.Add(balance);
        }
        else
        {
            var newBalance = balance.QuantityOnHand + quantityDelta;
            if (newBalance < 0)
                throw new ConflictException($"Insufficient stock for '{item.Name}'. Available: {balance.QuantityOnHand}, requested deduction: {Math.Abs(quantityDelta)}.", "INSUFFICIENT_INVENTORY_STOCK");

            balance.QuantityOnHand = newBalance;
            balance.LastUpdatedAtUtc = now;
        }

        var ledger = new StockMovementLedger
        {
            HospitalId = hospitalId,
            BranchId = branchId,
            DepartmentId = departmentId,
            InventoryItemId = inventoryItemId,
            MovementType = movementType,
            QuantityDelta = quantityDelta,
            BalanceAfter = balance.QuantityOnHand,
            ReferenceNumber = referenceNumber,
            Notes = notes,
            OccurredAtUtc = now,
            PerformedBy = actor
        };

        _dbContext.StockMovementLedgers.Add(ledger);
        return ledger;
    }

    private static StockRequisitionDto MapRequisitionDto(StockRequisition r) => new()
    {
        Id = r.Id,
        HospitalId = r.HospitalId,
        BranchId = r.BranchId,
        BranchName = r.Branch.Name,
        DepartmentId = r.DepartmentId,
        DepartmentName = r.Department.Name,
        RequisitionNumber = r.RequisitionNumber,
        Status = r.Status,
        RequestedAtUtc = r.RequestedAtUtc,
        RequestedBy = r.RequestedBy,
        ApprovedBy = r.ApprovedBy,
        RejectionReason = r.RejectionReason,
        Items = r.Items.Select(i => new StockRequisitionItemDto
        {
            Id = i.Id,
            InventoryItemId = i.InventoryItemId,
            ItemCode = i.InventoryItem.Code,
            ItemName = i.InventoryItem.Name,
            RequestedQuantity = i.RequestedQuantity,
            ApprovedQuantity = i.ApprovedQuantity,
            IssuedQuantity = i.IssuedQuantity
        }).ToList()
    };

    private static PurchaseOrderDto MapPurchaseOrderDto(PurchaseOrder p) => new()
    {
        Id = p.Id,
        HospitalId = p.HospitalId,
        BranchId = p.BranchId,
        BranchName = p.Branch.Name,
        SupplierId = p.SupplierId,
        SupplierName = p.Supplier.Name,
        OrderNumber = p.OrderNumber,
        Status = p.Status,
        OrderDateUtc = p.OrderDateUtc,
        ExpectedDeliveryDate = p.ExpectedDeliveryDate,
        TotalAmount = p.TotalAmount,
        ApprovedBy = p.ApprovedBy,
        Items = p.Items.Select(i => new PurchaseOrderItemDto
        {
            Id = i.Id,
            InventoryItemId = i.InventoryItemId,
            ItemCode = i.InventoryItem.Code,
            ItemName = i.InventoryItem.Name,
            OrderedQuantity = i.OrderedQuantity,
            ReceivedQuantity = i.ReceivedQuantity,
            UnitCost = i.UnitCost,
            LineTotal = i.LineTotal
        }).ToList()
    };

    private static StockMovementLedgerDto MapLedgerDto(StockMovementLedger l) => new()
    {
        Id = l.Id,
        BranchId = l.BranchId,
        BranchName = l.Branch.Name,
        InventoryItemId = l.InventoryItemId,
        ItemCode = l.InventoryItem.Code,
        ItemName = l.InventoryItem.Name,
        MovementType = l.MovementType,
        QuantityDelta = l.QuantityDelta,
        BalanceAfter = l.BalanceAfter,
        ReferenceNumber = l.ReferenceNumber,
        Notes = l.Notes,
        OccurredAtUtc = l.OccurredAtUtc,
        PerformedBy = l.PerformedBy
    };
}

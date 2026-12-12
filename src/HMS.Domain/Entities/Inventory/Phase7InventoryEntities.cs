using HMS.Domain.Common;
using HMS.Domain.Entities.Organization;
using HMS.Domain.Enums;

namespace HMS.Domain.Entities.Inventory;

/// <summary>
/// Approved pharmaceutical and medical supplies vendor/supplier.
/// </summary>
public sealed class Supplier : HospitalScopedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? ContactPerson { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? TaxNumber { get; set; }
    public string? Address { get; set; }
    public string? PaymentTerms { get; set; }
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
}

/// <summary>
/// General hospital inventory and consumable item definition with reorder point tracking.
/// </summary>
public sealed class InventoryItem : HospitalScopedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = "Consumables";
    public string UnitOfMeasure { get; set; } = "Box";
    public int ReorderLevel { get; set; } = 20;
    public decimal StandardCost { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
    public ICollection<InventoryStockBalance> StockBalances { get; set; } = [];
}

/// <summary>
/// Branch-level live stock balance for an InventoryItem.
/// </summary>
public sealed class InventoryStockBalance : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid InventoryItemId { get; set; }
    public int QuantityOnHand { get; set; }
    public DateTime LastUpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public InventoryItem InventoryItem { get; set; } = null!;
}

/// <summary>
/// Departmental inventory requisition requiring Inventory Manager approval before fulfillment.
/// </summary>
public sealed class StockRequisition : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid DepartmentId { get; set; }
    public string RequisitionNumber { get; set; } = string.Empty;
    public RequisitionStatus Status { get; set; } = RequisitionStatus.Submitted;
    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;
    public string? RequestedBy { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public string? ApprovedBy { get; set; }
    public string? RejectionReason { get; set; }
    public string? Notes { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Department Department { get; set; } = null!;
    public ICollection<StockRequisitionItem> Items { get; set; } = [];
}

/// <summary>
/// Line item in a department stock requisition.
/// </summary>
public sealed class StockRequisitionItem : BaseEntity
{
    public Guid StockRequisitionId { get; set; }
    public Guid InventoryItemId { get; set; }
    public int RequestedQuantity { get; set; }
    public int ApprovedQuantity { get; set; }
    public int IssuedQuantity { get; set; }

    public StockRequisition StockRequisition { get; set; } = null!;
    public InventoryItem InventoryItem { get; set; } = null!;
}

/// <summary>
/// Formal procurement purchase order placed with an approved supplier.
/// </summary>
public sealed class PurchaseOrder : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid SupplierId { get; set; }
    public Guid? StockRequisitionId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public PurchaseOrderStatus Status { get; set; } = PurchaseOrderStatus.Draft;
    public DateTime OrderDateUtc { get; set; } = DateTime.UtcNow;
    public DateOnly? ExpectedDeliveryDate { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public string? ApprovedBy { get; set; }
    public string? Notes { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Supplier Supplier { get; set; } = null!;
    public ICollection<PurchaseOrderItem> Items { get; set; } = [];
    public ICollection<GoodsReceiptNote> GoodsReceipts { get; set; } = [];
}

/// <summary>
/// Line item ordered on a PurchaseOrder.
/// </summary>
public sealed class PurchaseOrderItem : BaseEntity
{
    public Guid PurchaseOrderId { get; set; }
    public Guid InventoryItemId { get; set; }
    public int OrderedQuantity { get; set; }
    public int ReceivedQuantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal LineTotal { get; set; }

    public PurchaseOrder PurchaseOrder { get; set; } = null!;
    public InventoryItem InventoryItem { get; set; } = null!;
}

/// <summary>
/// Goods Receipt Note (GRN) recording physical inspection and intake against an approved PurchaseOrder.
/// </summary>
public sealed class GoodsReceiptNote : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid PurchaseOrderId { get; set; }
    public Guid SupplierId { get; set; }
    public string GrnNumber { get; set; } = string.Empty;
    public string? SupplierInvoiceNumber { get; set; }
    public DateTime ReceivedAtUtc { get; set; } = DateTime.UtcNow;
    public string? ReceivedBy { get; set; }
    public string? Notes { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public PurchaseOrder PurchaseOrder { get; set; } = null!;
    public Supplier Supplier { get; set; } = null!;
    public ICollection<GoodsReceiptItem> Items { get; set; } = [];
}

/// <summary>
/// Received item quantity and cost posted by a GoodsReceiptNote.
/// </summary>
public sealed class GoodsReceiptItem : BaseEntity
{
    public Guid GoodsReceiptNoteId { get; set; }
    public Guid PurchaseOrderItemId { get; set; }
    public Guid InventoryItemId { get; set; }
    public int ReceivedQuantity { get; set; }
    public decimal UnitCost { get; set; }
    public string? LotNumber { get; set; }
    public DateOnly? ExpiryDate { get; set; }

    public GoodsReceiptNote GoodsReceiptNote { get; set; } = null!;
    public PurchaseOrderItem PurchaseOrderItem { get; set; } = null!;
    public InventoryItem InventoryItem { get; set; } = null!;
}

/// <summary>
/// Immutable stock movement audit ledger for every receipt, issue, transfer, and adjustment.
/// </summary>
public sealed class StockMovementLedger : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid InventoryItemId { get; set; }
    public StockMovementType MovementType { get; set; }
    public int QuantityDelta { get; set; }
    public int BalanceAfter { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public string? PerformedBy { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Department? Department { get; set; }
    public InventoryItem InventoryItem { get; set; } = null!;
}

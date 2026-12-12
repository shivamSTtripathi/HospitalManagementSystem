using HMS.Application.Common.Models;
using HMS.Domain.Enums;

namespace HMS.Application.DTOs;

// ==================== Pharmacy ====================

public sealed class MedicineDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string GenericName { get; init; } = string.Empty;
    public string? Manufacturer { get; init; }
    public string Category { get; init; } = string.Empty;
    public string DosageForm { get; init; } = string.Empty;
    public string Strength { get; init; } = string.Empty;
    public string UnitOfMeasure { get; init; } = string.Empty;
    public int ReorderLevel { get; init; }
    public decimal DefaultMrp { get; init; }
    public bool RequiresPrescription { get; init; }
    public bool IsNarcotic { get; init; }
    public bool IsActive { get; init; }
    public int NonExpiredAvailableStock { get; init; }
    public bool IsLowStock { get; init; }
}

public sealed class CreateMedicineRequest
{
    public Guid HospitalId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string GenericName { get; set; } = string.Empty;
    public string? Manufacturer { get; set; }
    public string Category { get; set; } = "Antibiotic";
    public string DosageForm { get; set; } = "Tablet";
    public string Strength { get; set; } = string.Empty;
    public string UnitOfMeasure { get; set; } = "Tablet";
    public int ReorderLevel { get; set; } = 50;
    public decimal DefaultMrp { get; set; }
    public bool RequiresPrescription { get; set; } = true;
    public bool IsNarcotic { get; set; }
}

public sealed class MedicineBatchDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public Guid BranchId { get; init; }
    public string BranchName { get; init; } = string.Empty;
    public Guid MedicineId { get; init; }
    public string MedicineName { get; init; } = string.Empty;
    public Guid? SupplierId { get; init; }
    public string BatchNumber { get; init; } = string.Empty;
    public DateOnly? ManufacturedDate { get; init; }
    public DateOnly ExpiryDate { get; init; }
    public DateTime ReceivedAtUtc { get; init; }
    public int InitialQuantity { get; init; }
    public int AvailableQuantity { get; init; }
    public decimal PurchasePrice { get; init; }
    public decimal SellingPrice { get; init; }
    public bool IsExpired { get; init; }
    public bool IsActive { get; init; }
}

public sealed class ReceiveMedicineBatchRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid MedicineId { get; set; }
    public Guid? SupplierId { get; set; }
    public string BatchNumber { get; set; } = string.Empty;
    public DateOnly? ManufacturedDate { get; set; }
    public DateOnly ExpiryDate { get; set; }
    public int Quantity { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal SellingPrice { get; set; }
}

public sealed class PharmacySaleItemDto
{
    public Guid Id { get; init; }
    public Guid MedicineId { get; init; }
    public Guid MedicineBatchId { get; init; }
    public Guid? PrescriptionItemId { get; init; }
    public string MedicineName { get; init; } = string.Empty;
    public string BatchNumber { get; init; } = string.Empty;
    public DateOnly ExpiryDate { get; init; }
    public int Quantity { get; init; }
    public int ReturnedQuantity { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal LineTotal { get; init; }
}

public sealed class PharmacySaleDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public Guid BranchId { get; init; }
    public string BranchName { get; init; } = string.Empty;
    public string SaleNumber { get; init; } = string.Empty;
    public PharmacySaleType SaleType { get; init; }
    public Guid? PatientId { get; init; }
    public string? PatientName { get; init; }
    public Guid? PrescriptionId { get; init; }
    public string? CustomerName { get; init; }
    public decimal TotalAmount { get; init; }
    public decimal DiscountAmount { get; init; }
    public decimal NetAmount { get; init; }
    public StockAllocationStrategy AllocationStrategy { get; init; }
    public PharmacySaleStatus Status { get; init; }
    public DateTime DispensedAtUtc { get; init; }
    public string? DispensedBy { get; init; }
    public IReadOnlyList<PharmacySaleItemDto> Items { get; init; } = [];
}

public sealed class DispensePrescriptionLineInput
{
    public Guid PrescriptionItemId { get; set; }
    public Guid MedicineId { get; set; }
    public int Quantity { get; set; }
}

public sealed class DispensePrescriptionRequest
{
    public StockAllocationStrategy Strategy { get; set; } = StockAllocationStrategy.FEFO;
    public decimal DiscountAmount { get; set; }
    public string? Notes { get; set; }
    public List<DispensePrescriptionLineInput> Items { get; set; } = [];
}

public sealed class OtcSaleLineInput
{
    public Guid MedicineId { get; set; }
    public int Quantity { get; set; }
}

public sealed class CreateOtcSaleRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? PatientId { get; set; }
    public string? CustomerName { get; set; }
    public StockAllocationStrategy Strategy { get; set; } = StockAllocationStrategy.FEFO;
    public decimal DiscountAmount { get; set; }
    public string? Notes { get; set; }
    public List<OtcSaleLineInput> Items { get; set; } = [];
}

public sealed class ReturnSaleLineInput
{
    public Guid PharmacySaleItemId { get; set; }
    public int QuantityToReturn { get; set; }
}

public sealed class CreatePharmacyReturnRequest
{
    public string Reason { get; set; } = string.Empty;
    public bool RestockToBatch { get; set; } = true;
    public List<ReturnSaleLineInput> Items { get; set; } = [];
}

public sealed class PharmacyReturnDto
{
    public Guid Id { get; init; }
    public Guid PharmacySaleId { get; init; }
    public string ReturnNumber { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public decimal TotalRefundAmount { get; init; }
    public bool RestockToBatch { get; init; }
    public DateTime ReturnedAtUtc { get; init; }
    public string? ProcessedBy { get; init; }
}

public sealed class PharmacyAlertsDto
{
    public IReadOnlyList<MedicineDto> LowStockMedicines { get; init; } = [];
    public IReadOnlyList<MedicineBatchDto> ExpiringSoonBatches { get; init; } = [];
    public IReadOnlyList<MedicineBatchDto> ExpiredBatchesWithStock { get; init; } = [];
}

// ==================== Inventory & Procurement ====================

public sealed class SupplierDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? ContactPerson { get; init; }
    public string? Phone { get; init; }
    public string? Email { get; init; }
    public string? TaxNumber { get; init; }
    public string? PaymentTerms { get; init; }
    public bool IsActive { get; init; }
}

public sealed class CreateSupplierRequest
{
    public Guid HospitalId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? ContactPerson { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? TaxNumber { get; set; }
    public string? Address { get; set; }
    public string? PaymentTerms { get; set; }
}

public sealed class InventoryItemDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string UnitOfMeasure { get; init; } = string.Empty;
    public int ReorderLevel { get; init; }
    public decimal StandardCost { get; init; }
    public int TotalQuantityOnHand { get; init; }
    public bool IsLowStock { get; init; }
    public bool IsActive { get; init; }
}

public sealed class CreateInventoryItemRequest
{
    public Guid HospitalId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = "Surgical Consumables";
    public string UnitOfMeasure { get; set; } = "Box";
    public int ReorderLevel { get; set; } = 20;
    public decimal StandardCost { get; set; }
    public string? Description { get; set; }
}

public sealed class RequisitionLineInput
{
    public Guid InventoryItemId { get; set; }
    public int RequestedQuantity { get; set; }
}

public sealed class CreateStockRequisitionRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid DepartmentId { get; set; }
    public string? Notes { get; set; }
    public List<RequisitionLineInput> Items { get; set; } = [];
}

public sealed class StockRequisitionItemDto
{
    public Guid Id { get; init; }
    public Guid InventoryItemId { get; init; }
    public string ItemCode { get; init; } = string.Empty;
    public string ItemName { get; init; } = string.Empty;
    public int RequestedQuantity { get; init; }
    public int ApprovedQuantity { get; init; }
    public int IssuedQuantity { get; init; }
}

public sealed class StockRequisitionDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public Guid BranchId { get; init; }
    public string BranchName { get; init; } = string.Empty;
    public Guid DepartmentId { get; init; }
    public string DepartmentName { get; init; } = string.Empty;
    public string RequisitionNumber { get; init; } = string.Empty;
    public RequisitionStatus Status { get; init; }
    public DateTime RequestedAtUtc { get; init; }
    public string? RequestedBy { get; init; }
    public string? ApprovedBy { get; init; }
    public string? RejectionReason { get; init; }
    public IReadOnlyList<StockRequisitionItemDto> Items { get; init; } = [];
}

public sealed class ApproveRequisitionRequest
{
    public bool Approve { get; set; } = true;
    public string? RejectionReason { get; set; }
}

public sealed class PurchaseOrderLineInput
{
    public Guid InventoryItemId { get; set; }
    public int OrderedQuantity { get; set; }
    public decimal UnitCost { get; set; }
}

public sealed class CreatePurchaseOrderRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid SupplierId { get; set; }
    public Guid? StockRequisitionId { get; set; }
    public DateOnly? ExpectedDeliveryDate { get; set; }
    public string? Notes { get; set; }
    public List<PurchaseOrderLineInput> Items { get; set; } = [];
}

public sealed class PurchaseOrderItemDto
{
    public Guid Id { get; init; }
    public Guid InventoryItemId { get; init; }
    public string ItemCode { get; init; } = string.Empty;
    public string ItemName { get; init; } = string.Empty;
    public int OrderedQuantity { get; init; }
    public int ReceivedQuantity { get; init; }
    public decimal UnitCost { get; init; }
    public decimal LineTotal { get; init; }
}

public sealed class PurchaseOrderDto
{
    public Guid Id { get; init; }
    public Guid HospitalId { get; init; }
    public Guid BranchId { get; init; }
    public string BranchName { get; init; } = string.Empty;
    public Guid SupplierId { get; init; }
    public string SupplierName { get; init; } = string.Empty;
    public string OrderNumber { get; init; } = string.Empty;
    public PurchaseOrderStatus Status { get; init; }
    public DateTime OrderDateUtc { get; init; }
    public DateOnly? ExpectedDeliveryDate { get; init; }
    public decimal TotalAmount { get; init; }
    public string? ApprovedBy { get; init; }
    public IReadOnlyList<PurchaseOrderItemDto> Items { get; init; } = [];
}

public sealed class GoodsReceiptLineInput
{
    public Guid PurchaseOrderItemId { get; set; }
    public int ReceivedQuantity { get; set; }
    public string? LotNumber { get; set; }
    public DateOnly? ExpiryDate { get; set; }
}

public sealed class CreateGoodsReceiptRequest
{
    public string? SupplierInvoiceNumber { get; set; }
    public string? Notes { get; set; }
    public List<GoodsReceiptLineInput> Items { get; set; } = [];
}

public sealed class GoodsReceiptDto
{
    public Guid Id { get; init; }
    public Guid PurchaseOrderId { get; init; }
    public string GrnNumber { get; init; } = string.Empty;
    public string OrderNumber { get; init; } = string.Empty;
    public string SupplierName { get; init; } = string.Empty;
    public string? SupplierInvoiceNumber { get; init; }
    public DateTime ReceivedAtUtc { get; init; }
    public string? ReceivedBy { get; init; }
}

public sealed class AdjustInventoryStockRequest
{
    public Guid HospitalId { get; set; }
    public Guid BranchId { get; set; }
    public Guid InventoryItemId { get; set; }
    public int QuantityDelta { get; set; }
    public string Notes { get; set; } = string.Empty;
}

public sealed class StockMovementLedgerDto
{
    public Guid Id { get; init; }
    public Guid BranchId { get; init; }
    public string BranchName { get; init; } = string.Empty;
    public Guid InventoryItemId { get; init; }
    public string ItemCode { get; init; } = string.Empty;
    public string ItemName { get; init; } = string.Empty;
    public StockMovementType MovementType { get; init; }
    public int QuantityDelta { get; init; }
    public int BalanceAfter { get; init; }
    public string? ReferenceNumber { get; init; }
    public string? Notes { get; init; }
    public DateTime OccurredAtUtc { get; init; }
    public string? PerformedBy { get; init; }
}

public sealed class PharmacyListQuery : PagedRequest
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
}

using HMS.Domain.Common;
using HMS.Domain.Entities.Clinical;
using HMS.Domain.Entities.Inventory;
using HMS.Domain.Entities.Organization;
using HMS.Domain.Entities.Patients;
using HMS.Domain.Enums;

namespace HMS.Domain.Entities.Pharmacy;

/// <summary>
/// Hospital medicine master catalog entry with reorder threshold and regulatory classification.
/// </summary>
public sealed class Medicine : HospitalScopedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string GenericName { get; set; } = string.Empty;
    public string? Manufacturer { get; set; }
    public string Category { get; set; } = "Antibiotic";
    public string DosageForm { get; set; } = "Tablet";
    public string Strength { get; set; } = string.Empty;
    public string UnitOfMeasure { get; set; } = "Unit";
    public int ReorderLevel { get; set; } = 50;
    public decimal DefaultMrp { get; set; }
    public bool RequiresPrescription { get; set; } = true;
    public bool IsNarcotic { get; set; }
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
    public ICollection<MedicineBatch> Batches { get; set; } = [];
}

/// <summary>
/// Physical pharmacy inventory lot with batch number, expiry date, and remaining sellable quantity.
/// Expired batches are automatically blocked from dispensing and OTC sales.
/// </summary>
public sealed class MedicineBatch : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid MedicineId { get; set; }
    public Guid? SupplierId { get; set; }
    public string BatchNumber { get; set; } = string.Empty;
    public DateOnly? ManufacturedDate { get; set; }
    public DateOnly ExpiryDate { get; set; }
    public DateTime ReceivedAtUtc { get; set; } = DateTime.UtcNow;
    public int InitialQuantity { get; set; }
    public int AvailableQuantity { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal SellingPrice { get; set; }
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Medicine Medicine { get; set; } = null!;
    public Supplier? Supplier { get; set; }
}

/// <summary>
/// Pharmacy prescription dispense or OTC sale header.
/// </summary>
public sealed class PharmacySale : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public string SaleNumber { get; set; } = string.Empty;
    public PharmacySaleType SaleType { get; set; } = PharmacySaleType.PrescriptionDispense;
    public Guid? PatientId { get; set; }
    public Guid? PrescriptionId { get; set; }
    public string? CustomerName { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal NetAmount { get; set; }
    public StockAllocationStrategy AllocationStrategy { get; set; } = StockAllocationStrategy.FEFO;
    public PharmacySaleStatus Status { get; set; } = PharmacySaleStatus.Completed;
    public DateTime DispensedAtUtc { get; set; } = DateTime.UtcNow;
    public string? DispensedBy { get; set; }
    public string? Notes { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Patient? Patient { get; set; }
    public Prescription? Prescription { get; set; }
    public ICollection<PharmacySaleItem> Items { get; set; } = [];
}

/// <summary>
/// Batch-level pharmacy dispensed/sold line item.
/// </summary>
public sealed class PharmacySaleItem : BaseEntity
{
    public Guid PharmacySaleId { get; set; }
    public Guid MedicineId { get; set; }
    public Guid MedicineBatchId { get; set; }
    public Guid? PrescriptionItemId { get; set; }
    public string MedicineName { get; set; } = string.Empty;
    public string BatchNumber { get; set; } = string.Empty;
    public DateOnly ExpiryDate { get; set; }
    public int Quantity { get; set; }
    public int ReturnedQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }

    public PharmacySale PharmacySale { get; set; } = null!;
    public Medicine Medicine { get; set; } = null!;
    public MedicineBatch MedicineBatch { get; set; } = null!;
}

/// <summary>
/// Audited pharmacy patient return transaction optionally restocking unopened batches.
/// </summary>
public sealed class PharmacyReturn : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid PharmacySaleId { get; set; }
    public string ReturnNumber { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public decimal TotalRefundAmount { get; set; }
    public bool RestockToBatch { get; set; } = true;
    public DateTime ReturnedAtUtc { get; set; } = DateTime.UtcNow;
    public string? ProcessedBy { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public PharmacySale PharmacySale { get; set; } = null!;
    public ICollection<PharmacyReturnItem> Items { get; set; } = [];
}

/// <summary>
/// Line item returned from a prior pharmacy sale/dispense.
/// </summary>
public sealed class PharmacyReturnItem : BaseEntity
{
    public Guid PharmacyReturnId { get; set; }
    public Guid PharmacySaleItemId { get; set; }
    public Guid MedicineId { get; set; }
    public Guid MedicineBatchId { get; set; }
    public int QuantityReturned { get; set; }
    public decimal RefundAmount { get; set; }

    public PharmacyReturn PharmacyReturn { get; set; } = null!;
    public PharmacySaleItem PharmacySaleItem { get; set; } = null!;
}

/// <summary>
/// Immutable pharmacy batch stock movement ledger.
/// </summary>
public sealed class PharmacyStockLedger : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid MedicineId { get; set; }
    public Guid MedicineBatchId { get; set; }
    public PharmacyLedgerType MovementType { get; set; }
    public int QuantityDelta { get; set; }
    public int BalanceAfter { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public string? PerformedBy { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public Medicine Medicine { get; set; } = null!;
    public MedicineBatch MedicineBatch { get; set; } = null!;
}

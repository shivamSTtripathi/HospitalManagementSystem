namespace HMS.Domain.Enums;

/// <summary>
/// Batch dispensing selection algorithm defaulting to First-Expired, First-Out (FEFO).
/// </summary>
public enum StockAllocationStrategy
{
    FEFO = 1,
    FIFO = 2
}

/// <summary>
/// Origin channel for a pharmacy medication dispensing/sale transaction.
/// </summary>
public enum PharmacySaleType
{
    PrescriptionDispense = 1,
    OtcSale = 2
}

/// <summary>
/// Lifecycle status for a pharmacy dispensing or OTC sale record.
/// </summary>
public enum PharmacySaleStatus
{
    Completed = 1,
    PartiallyReturned = 2,
    Returned = 3
}

/// <summary>
/// Immutable stock ledger entry category for pharmacy medicine batches.
/// </summary>
public enum PharmacyLedgerType
{
    BatchReceipt = 1,
    DispenseOut = 2,
    OtcSaleOut = 3,
    PatientReturnIn = 4,
    ExpiredWriteOff = 5,
    AdjustmentIn = 6,
    AdjustmentOut = 7
}

/// <summary>
/// Department inventory requisition approval lifecycle.
/// </summary>
public enum RequisitionStatus
{
    Draft = 1,
    Submitted = 2,
    Approved = 3,
    Rejected = 4,
    Fulfilled = 5
}

/// <summary>
/// Supplier purchase order authorization and goods receipt progression.
/// </summary>
public enum PurchaseOrderStatus
{
    Draft = 1,
    Approved = 2,
    PartiallyReceived = 3,
    Received = 4,
    Cancelled = 5
}

/// <summary>
/// Immutable stock movement ledger classification for general hospital inventory.
/// </summary>
public enum StockMovementType
{
    GoodsReceipt = 1,
    DepartmentIssue = 2,
    TransferOut = 3,
    TransferIn = 4,
    AdjustmentIncrease = 5,
    AdjustmentDecrease = 6
}

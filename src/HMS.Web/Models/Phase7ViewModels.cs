using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Domain.Enums;

namespace HMS.Web.Models;

public sealed class PharmacyIndexViewModel
{
    public PharmacyListQuery Query { get; set; } = new();
    public PagedResult<PharmacySaleDto> Sales { get; set; } = new();
    public PharmacyAlertsDto Alerts { get; set; } = new();
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<MedicineDto> Medicines { get; set; } = [];
    public IReadOnlyList<MedicineBatchDto> Batches { get; set; } = [];
    public IReadOnlyList<PatientDto> Patients { get; set; } = [];
    public IReadOnlyList<PrescriptionDto> ApprovedPrescriptions { get; set; } = [];
    public CreateOtcSaleRequest CreateOtcSale { get; set; } = new();
    public ReceiveMedicineBatchRequest ReceiveBatch { get; set; } = new();
}

public sealed class PharmacyCatalogViewModel
{
    public Guid? HospitalId { get; set; }
    public string? Search { get; set; }
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<SupplierDto> Suppliers { get; set; } = [];
    public IReadOnlyList<MedicineDto> Medicines { get; set; } = [];
    public IReadOnlyList<MedicineBatchDto> Batches { get; set; } = [];
    public CreateMedicineRequest CreateMedicine { get; set; } = new();
    public ReceiveMedicineBatchRequest ReceiveBatch { get; set; } = new();
}

public sealed class PharmacyDispenseViewModel
{
    public PrescriptionDto Prescription { get; set; } = new();
    public IReadOnlyList<MedicineDto> Medicines { get; set; } = [];
    public StockAllocationStrategy Strategy { get; set; } = StockAllocationStrategy.FEFO;
}

public sealed class InventoryIndexViewModel
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<SupplierDto> Suppliers { get; set; } = [];
    public IReadOnlyList<InventoryItemDto> Items { get; set; } = [];
    public IReadOnlyList<StockMovementLedgerDto> Ledger { get; set; } = [];
    public CreateSupplierRequest CreateSupplier { get; set; } = new();
    public CreateInventoryItemRequest CreateItem { get; set; } = new();
    public AdjustInventoryStockRequest AdjustStock { get; set; } = new();
}

public sealed class InventoryProcurementViewModel
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<SupplierDto> Suppliers { get; set; } = [];
    public IReadOnlyList<InventoryItemDto> Items { get; set; } = [];
    public IReadOnlyList<PurchaseOrderDto> PurchaseOrders { get; set; } = [];
    public CreatePurchaseOrderRequest CreatePurchaseOrder { get; set; } = new();
}

public sealed class InventoryRequisitionsViewModel
{
    public Guid? HospitalId { get; set; }
    public Guid? BranchId { get; set; }
    public IReadOnlyList<HospitalDto> Hospitals { get; set; } = [];
    public IReadOnlyList<BranchDto> Branches { get; set; } = [];
    public IReadOnlyList<DepartmentDto> Departments { get; set; } = [];
    public IReadOnlyList<InventoryItemDto> Items { get; set; } = [];
    public IReadOnlyList<StockRequisitionDto> Requisitions { get; set; } = [];
    public CreateStockRequisitionRequest CreateRequisition { get; set; } = new();
}

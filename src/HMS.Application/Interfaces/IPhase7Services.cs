using HMS.Application.Common.Models;
using HMS.Application.DTOs;

namespace HMS.Application.Interfaces;

public interface IPharmacyService
{
    Task<IReadOnlyList<MedicineDto>> GetMedicinesAsync(Guid? hospitalId, string? search, CancellationToken cancellationToken = default);
    Task<MedicineDto> CreateMedicineAsync(CreateMedicineRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MedicineBatchDto>> GetBatchesAsync(Guid? hospitalId, Guid? branchId, Guid? medicineId, bool includeExpired, CancellationToken cancellationToken = default);
    Task<MedicineBatchDto> ReceiveBatchAsync(ReceiveMedicineBatchRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<PharmacySaleDto>> GetSalesAsync(PharmacyListQuery query, CancellationToken cancellationToken = default);
    Task<PharmacySaleDto> GetSaleByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PharmacySaleDto> DispensePrescriptionAsync(Guid prescriptionId, DispensePrescriptionRequest request, CancellationToken cancellationToken = default);
    Task<PharmacySaleDto> CreateOtcSaleAsync(CreateOtcSaleRequest request, CancellationToken cancellationToken = default);
    Task<PharmacyReturnDto> ProcessReturnAsync(Guid pharmacySaleId, CreatePharmacyReturnRequest request, CancellationToken cancellationToken = default);
    Task<PharmacyAlertsDto> GetAlertsAsync(Guid? hospitalId, int expiryDaysThreshold = 30, CancellationToken cancellationToken = default);
}

public interface IInventoryService
{
    Task<IReadOnlyList<SupplierDto>> GetSuppliersAsync(Guid? hospitalId, CancellationToken cancellationToken = default);
    Task<SupplierDto> CreateSupplierAsync(CreateSupplierRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InventoryItemDto>> GetItemsAsync(Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken = default);
    Task<InventoryItemDto> CreateItemAsync(CreateInventoryItemRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StockRequisitionDto>> GetRequisitionsAsync(Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken = default);
    Task<StockRequisitionDto> CreateRequisitionAsync(CreateStockRequisitionRequest request, CancellationToken cancellationToken = default);
    Task<StockRequisitionDto> DecideRequisitionAsync(Guid requisitionId, ApproveRequisitionRequest request, CancellationToken cancellationToken = default);
    Task<StockRequisitionDto> IssueRequisitionAsync(Guid requisitionId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PurchaseOrderDto>> GetPurchaseOrdersAsync(Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken = default);
    Task<PurchaseOrderDto> CreatePurchaseOrderAsync(CreatePurchaseOrderRequest request, CancellationToken cancellationToken = default);
    Task<PurchaseOrderDto> ApprovePurchaseOrderAsync(Guid purchaseOrderId, CancellationToken cancellationToken = default);
    Task<GoodsReceiptDto> ReceiveGoodsAsync(Guid purchaseOrderId, CreateGoodsReceiptRequest request, CancellationToken cancellationToken = default);
    Task<StockMovementLedgerDto> AdjustStockAsync(AdjustInventoryStockRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StockMovementLedgerDto>> GetStockLedgerAsync(Guid? hospitalId, Guid? inventoryItemId, CancellationToken cancellationToken = default);
}

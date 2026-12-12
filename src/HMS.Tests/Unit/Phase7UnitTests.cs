using FluentAssertions;
using HMS.Application.DTOs;
using HMS.Application.Validators;
using HMS.Domain.Constants;

namespace HMS.Tests.Unit;

public sealed class Phase7UnitTests
{
    [Fact]
    public void PermissionCatalog_ShouldContainAllPhase7PharmacyAndInventoryPermissions()
    {
        var expected = new[]
        {
            "Pharmacy.Medicine.View",
            "Pharmacy.Medicine.Create",
            "Pharmacy.Medicine.Edit",
            "Pharmacy.Stock.Manage",
            "Pharmacy.Prescription.Dispense",
            "Pharmacy.Sale.Create",
            "Pharmacy.Return.Process",
            "Inventory.Item.View",
            "Inventory.Item.Create",
            "Inventory.Item.Edit",
            "Inventory.Supplier.Manage",
            "Inventory.Requisition.Approve",
            "Inventory.PurchaseOrder.Approve",
            "Inventory.Stock.Adjust"
        };

        var codes = PermissionCatalog.All.Select(p => p.Code).ToHashSet(StringComparer.Ordinal);
        foreach (var code in expected)
        {
            codes.Should().Contain(code);
        }
    }

    [Fact]
    public void Phase7Validators_ShouldRejectInvalidBatchReturnPoAndStockAdjustmentRequests()
    {
        new ReceiveMedicineBatchValidator().Validate(new ReceiveMedicineBatchRequest
        {
            HospitalId = Guid.NewGuid(),
            BranchId = Guid.NewGuid(),
            MedicineId = Guid.NewGuid(),
            BatchNumber = "B1",
            ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
            Quantity = 0,
            PurchasePrice = 10m,
            SellingPrice = 15m
        }).IsValid.Should().BeFalse();

        new CreatePharmacyReturnValidator().Validate(new CreatePharmacyReturnRequest
        {
            Reason = "Bad",
            Items = [new ReturnSaleLineInput { PharmacySaleItemId = Guid.NewGuid(), QuantityToReturn = 1 }]
        }).IsValid.Should().BeFalse();

        new CreatePurchaseOrderValidator().Validate(new CreatePurchaseOrderRequest
        {
            HospitalId = Guid.NewGuid(),
            BranchId = Guid.NewGuid(),
            SupplierId = Guid.NewGuid(),
            Items = []
        }).IsValid.Should().BeFalse();

        new AdjustInventoryStockValidator().Validate(new AdjustInventoryStockRequest
        {
            HospitalId = Guid.NewGuid(),
            BranchId = Guid.NewGuid(),
            InventoryItemId = Guid.NewGuid(),
            QuantityDelta = 0,
            Notes = "Zero delta invalid"
        }).IsValid.Should().BeFalse();
    }
}

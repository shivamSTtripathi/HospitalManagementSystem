using FluentValidation;
using HMS.Application.DTOs;

namespace HMS.Application.Validators;

public sealed class CreateMedicineValidator : AbstractValidator<CreateMedicineRequest>
{
    public CreateMedicineValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(40).Matches("^[A-Za-z0-9_-]+$");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.GenericName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(80);
        RuleFor(x => x.DosageForm).NotEmpty().MaximumLength(60);
        RuleFor(x => x.ReorderLevel).GreaterThanOrEqualTo(0);
        RuleFor(x => x.DefaultMrp).GreaterThanOrEqualTo(0);
    }
}

public sealed class ReceiveMedicineBatchValidator : AbstractValidator<ReceiveMedicineBatchRequest>
{
    public ReceiveMedicineBatchValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.MedicineId).NotEmpty();
        RuleFor(x => x.BatchNumber).NotEmpty().MaximumLength(60);
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.PurchasePrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.SellingPrice).GreaterThanOrEqualTo(0);
    }
}

public sealed class DispensePrescriptionValidator : AbstractValidator<DispensePrescriptionRequest>
{
    public DispensePrescriptionValidator()
    {
        RuleFor(x => x.Strategy).IsInEnum();
        RuleFor(x => x.DiscountAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Items).NotEmpty();
        RuleForEach(x => x.Items).ChildRules(i =>
        {
            i.RuleFor(x => x.PrescriptionItemId).NotEmpty();
            i.RuleFor(x => x.MedicineId).NotEmpty();
            i.RuleFor(x => x.Quantity).GreaterThan(0);
        });
    }
}

public sealed class CreateOtcSaleValidator : AbstractValidator<CreateOtcSaleRequest>
{
    public CreateOtcSaleValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.Strategy).IsInEnum();
        RuleFor(x => x.DiscountAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Items).NotEmpty();
        RuleForEach(x => x.Items).ChildRules(i =>
        {
            i.RuleFor(x => x.MedicineId).NotEmpty();
            i.RuleFor(x => x.Quantity).GreaterThan(0);
        });
    }
}

public sealed class CreatePharmacyReturnValidator : AbstractValidator<CreatePharmacyReturnRequest>
{
    public CreatePharmacyReturnValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MinimumLength(4).MaximumLength(500);
        RuleFor(x => x.Items).NotEmpty();
        RuleForEach(x => x.Items).ChildRules(i =>
        {
            i.RuleFor(x => x.PharmacySaleItemId).NotEmpty();
            i.RuleFor(x => x.QuantityToReturn).GreaterThan(0);
        });
    }
}

public sealed class CreateSupplierValidator : AbstractValidator<CreateSupplierRequest>
{
    public CreateSupplierValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(40).Matches("^[A-Za-z0-9_-]+$");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
    }
}

public sealed class CreateInventoryItemValidator : AbstractValidator<CreateInventoryItemRequest>
{
    public CreateInventoryItemValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(40).Matches("^[A-Za-z0-9_-]+$");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(80);
        RuleFor(x => x.UnitOfMeasure).NotEmpty().MaximumLength(40);
        RuleFor(x => x.ReorderLevel).GreaterThanOrEqualTo(0);
        RuleFor(x => x.StandardCost).GreaterThanOrEqualTo(0);
    }
}

public sealed class CreateStockRequisitionValidator : AbstractValidator<CreateStockRequisitionRequest>
{
    public CreateStockRequisitionValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.DepartmentId).NotEmpty();
        RuleFor(x => x.Items).NotEmpty();
        RuleForEach(x => x.Items).ChildRules(i =>
        {
            i.RuleFor(x => x.InventoryItemId).NotEmpty();
            i.RuleFor(x => x.RequestedQuantity).GreaterThan(0);
        });
    }
}

public sealed class CreatePurchaseOrderValidator : AbstractValidator<CreatePurchaseOrderRequest>
{
    public CreatePurchaseOrderValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.Items).NotEmpty();
        RuleForEach(x => x.Items).ChildRules(i =>
        {
            i.RuleFor(x => x.InventoryItemId).NotEmpty();
            i.RuleFor(x => x.OrderedQuantity).GreaterThan(0);
            i.RuleFor(x => x.UnitCost).GreaterThanOrEqualTo(0);
        });
    }
}

public sealed class CreateGoodsReceiptValidator : AbstractValidator<CreateGoodsReceiptRequest>
{
    public CreateGoodsReceiptValidator()
    {
        RuleFor(x => x.Items).NotEmpty();
        RuleForEach(x => x.Items).ChildRules(i =>
        {
            i.RuleFor(x => x.PurchaseOrderItemId).NotEmpty();
            i.RuleFor(x => x.ReceivedQuantity).GreaterThan(0);
        });
    }
}

public sealed class AdjustInventoryStockValidator : AbstractValidator<AdjustInventoryStockRequest>
{
    public AdjustInventoryStockValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.InventoryItemId).NotEmpty();
        RuleFor(x => x.QuantityDelta).NotEqual(0);
        RuleFor(x => x.Notes).NotEmpty().MaximumLength(500);
    }
}

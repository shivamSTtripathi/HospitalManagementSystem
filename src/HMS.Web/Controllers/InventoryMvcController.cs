using FluentValidation;
using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Infrastructure.Security;
using HMS.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.Web.Controllers;

[Authorize]
public sealed class InventoryController : Controller
{
    private readonly IInventoryService _inventoryService;
    private readonly IHospitalService _hospitalService;
    private readonly IBranchService _branchService;
    private readonly IDepartmentService _departmentService;
    private readonly IValidator<CreateSupplierRequest> _supplierValidator;
    private readonly IValidator<CreateInventoryItemRequest> _itemValidator;
    private readonly IValidator<CreateStockRequisitionRequest> _requisitionValidator;
    private readonly IValidator<CreatePurchaseOrderRequest> _poValidator;
    private readonly IValidator<CreateGoodsReceiptRequest> _grnValidator;
    private readonly IValidator<AdjustInventoryStockRequest> _adjustValidator;

    public InventoryController(
        IInventoryService inventoryService,
        IHospitalService hospitalService,
        IBranchService branchService,
        IDepartmentService departmentService,
        IValidator<CreateSupplierRequest> supplierValidator,
        IValidator<CreateInventoryItemRequest> itemValidator,
        IValidator<CreateStockRequisitionRequest> requisitionValidator,
        IValidator<CreatePurchaseOrderRequest> poValidator,
        IValidator<CreateGoodsReceiptRequest> grnValidator,
        IValidator<AdjustInventoryStockRequest> adjustValidator)
    {
        _inventoryService = inventoryService;
        _hospitalService = hospitalService;
        _branchService = branchService;
        _departmentService = departmentService;
        _supplierValidator = supplierValidator;
        _itemValidator = itemValidator;
        _requisitionValidator = requisitionValidator;
        _poValidator = poValidator;
        _grnValidator = grnValidator;
        _adjustValidator = adjustValidator;
    }

    [HttpGet]
    [HasPermission("Inventory.Item.View")]
    public async Task<IActionResult> Index(Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken)
    {
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var selectedHospitalId = hospitalId ?? hospitals.FirstOrDefault()?.Id;
        var branches = selectedHospitalId.HasValue
            ? (await _branchService.GetBranchesAsync(new BranchListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 100 }, cancellationToken)).Items
            : [];
        var selectedBranchId = branchId ?? branches.FirstOrDefault()?.Id;

        var suppliers = await _inventoryService.GetSuppliersAsync(selectedHospitalId, cancellationToken);
        var items = await _inventoryService.GetItemsAsync(selectedHospitalId, selectedBranchId, cancellationToken);
        var ledger = await _inventoryService.GetStockLedgerAsync(selectedHospitalId, null, cancellationToken);

        return View(new InventoryIndexViewModel
        {
            HospitalId = selectedHospitalId,
            BranchId = selectedBranchId,
            Hospitals = hospitals,
            Branches = branches,
            Suppliers = suppliers,
            Items = items,
            Ledger = ledger,
            CreateSupplier = new CreateSupplierRequest { HospitalId = selectedHospitalId ?? Guid.Empty },
            CreateItem = new CreateInventoryItemRequest { HospitalId = selectedHospitalId ?? Guid.Empty },
            AdjustStock = new AdjustInventoryStockRequest
            {
                HospitalId = selectedHospitalId ?? Guid.Empty,
                BranchId = selectedBranchId ?? Guid.Empty
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Inventory.Supplier.Manage")]
    public async Task<IActionResult> CreateSupplier(CreateSupplierRequest request, CancellationToken cancellationToken)
    {
        var val = await _supplierValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId });
        }

        try
        {
            var created = await _inventoryService.CreateSupplierAsync(request, cancellationToken);
            TempData["Success"] = $"Supplier {created.Code} ({created.Name}) registered.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Inventory.Item.Create")]
    public async Task<IActionResult> CreateItem(CreateInventoryItemRequest request, CancellationToken cancellationToken)
    {
        var val = await _itemValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId });
        }

        try
        {
            var created = await _inventoryService.CreateItemAsync(request, cancellationToken);
            TempData["Success"] = $"Inventory item {created.Code} ({created.Name}) added.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Inventory.Stock.Adjust")]
    public async Task<IActionResult> AdjustStock(AdjustInventoryStockRequest request, CancellationToken cancellationToken)
    {
        var val = await _adjustValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId = request.BranchId });
        }

        try
        {
            var entry = await _inventoryService.AdjustStockAsync(request, cancellationToken);
            TempData["Success"] = $"Stock adjusted ({entry.QuantityDelta:+0;-0;0}); new balance: {entry.BalanceAfter}.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId, branchId = request.BranchId });
    }

    [HttpGet]
    [HasPermission("Inventory.Item.View")]
    public async Task<IActionResult> Procurement(Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken)
    {
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var selectedHospitalId = hospitalId ?? hospitals.FirstOrDefault()?.Id;
        var branches = selectedHospitalId.HasValue
            ? (await _branchService.GetBranchesAsync(new BranchListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 100 }, cancellationToken)).Items
            : [];
        var selectedBranchId = branchId ?? branches.FirstOrDefault()?.Id;

        var suppliers = await _inventoryService.GetSuppliersAsync(selectedHospitalId, cancellationToken);
        var items = await _inventoryService.GetItemsAsync(selectedHospitalId, selectedBranchId, cancellationToken);
        var pos = await _inventoryService.GetPurchaseOrdersAsync(selectedHospitalId, selectedBranchId, cancellationToken);

        return View(new InventoryProcurementViewModel
        {
            HospitalId = selectedHospitalId,
            BranchId = selectedBranchId,
            Hospitals = hospitals,
            Branches = branches,
            Suppliers = suppliers,
            Items = items,
            PurchaseOrders = pos,
            CreatePurchaseOrder = new CreatePurchaseOrderRequest
            {
                HospitalId = selectedHospitalId ?? Guid.Empty,
                BranchId = selectedBranchId ?? Guid.Empty
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Inventory.Item.Create")]
    public async Task<IActionResult> CreatePurchaseOrder(CreatePurchaseOrderRequest request, CancellationToken cancellationToken)
    {
        request.Items = request.Items.Where(i => i.InventoryItemId != Guid.Empty && i.OrderedQuantity > 0).ToList();
        var val = await _poValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Procurement), new { hospitalId = request.HospitalId, branchId = request.BranchId });
        }

        try
        {
            var created = await _inventoryService.CreatePurchaseOrderAsync(request, cancellationToken);
            TempData["Success"] = $"Purchase Order {created.OrderNumber} drafted.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Procurement), new { hospitalId = request.HospitalId, branchId = request.BranchId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Inventory.PurchaseOrder.Approve")]
    public async Task<IActionResult> ApprovePurchaseOrder(Guid id, Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken)
    {
        try
        {
            var approved = await _inventoryService.ApprovePurchaseOrderAsync(id, cancellationToken);
            TempData["Success"] = $"Purchase Order {approved.OrderNumber} approved.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Procurement), new { hospitalId, branchId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Inventory.Item.Edit")]
    public async Task<IActionResult> ReceiveGoods(Guid id, CreateGoodsReceiptRequest request, Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken)
    {
        request.Items = request.Items.Where(i => i.PurchaseOrderItemId != Guid.Empty && i.ReceivedQuantity > 0).ToList();
        var val = await _grnValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Procurement), new { hospitalId, branchId });
        }

        try
        {
            var grn = await _inventoryService.ReceiveGoodsAsync(id, request, cancellationToken);
            TempData["Success"] = $"Goods Receipt Note {grn.GrnNumber} posted.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Procurement), new { hospitalId, branchId });
    }

    [HttpGet]
    [HasPermission("Inventory.Item.View")]
    public async Task<IActionResult> Requisitions(Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken)
    {
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var selectedHospitalId = hospitalId ?? hospitals.FirstOrDefault()?.Id;
        var branches = selectedHospitalId.HasValue
            ? (await _branchService.GetBranchesAsync(new BranchListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 100 }, cancellationToken)).Items
            : [];
        var selectedBranchId = branchId ?? branches.FirstOrDefault()?.Id;
        var departments = selectedHospitalId.HasValue
            ? (await _departmentService.GetDepartmentsAsync(new DepartmentListQuery { HospitalId = selectedHospitalId, IsActive = true, PageSize = 200 }, cancellationToken)).Items
            : [];
        var items = await _inventoryService.GetItemsAsync(selectedHospitalId, selectedBranchId, cancellationToken);
        var requisitions = await _inventoryService.GetRequisitionsAsync(selectedHospitalId, selectedBranchId, cancellationToken);

        return View(new InventoryRequisitionsViewModel
        {
            HospitalId = selectedHospitalId,
            BranchId = selectedBranchId,
            Hospitals = hospitals,
            Branches = branches,
            Departments = departments,
            Items = items,
            Requisitions = requisitions,
            CreateRequisition = new CreateStockRequisitionRequest
            {
                HospitalId = selectedHospitalId ?? Guid.Empty,
                BranchId = selectedBranchId ?? Guid.Empty,
                DepartmentId = departments.FirstOrDefault()?.Id ?? Guid.Empty
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Inventory.Item.Create")]
    public async Task<IActionResult> CreateRequisition(CreateStockRequisitionRequest request, CancellationToken cancellationToken)
    {
        request.Items = request.Items.Where(i => i.InventoryItemId != Guid.Empty && i.RequestedQuantity > 0).ToList();
        var val = await _requisitionValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Requisitions), new { hospitalId = request.HospitalId, branchId = request.BranchId });
        }

        try
        {
            var created = await _inventoryService.CreateRequisitionAsync(request, cancellationToken);
            TempData["Success"] = $"Requisition {created.RequisitionNumber} submitted.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Requisitions), new { hospitalId = request.HospitalId, branchId = request.BranchId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Inventory.Requisition.Approve")]
    public async Task<IActionResult> DecideRequisition(Guid id, ApproveRequisitionRequest request, Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken)
    {
        try
        {
            var decided = await _inventoryService.DecideRequisitionAsync(id, request, cancellationToken);
            TempData["Success"] = $"Requisition {decided.RequisitionNumber} marked {decided.Status}.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Requisitions), new { hospitalId, branchId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Inventory.Stock.Adjust")]
    public async Task<IActionResult> IssueRequisition(Guid id, Guid? hospitalId, Guid? branchId, CancellationToken cancellationToken)
    {
        try
        {
            var issued = await _inventoryService.IssueRequisitionAsync(id, cancellationToken);
            TempData["Success"] = $"Stock issued for Requisition {issued.RequisitionNumber}.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Requisitions), new { hospitalId, branchId });
    }
}

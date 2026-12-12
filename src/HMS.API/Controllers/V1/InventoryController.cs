using Asp.Versioning;
using FluentValidation;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.API.Controllers.V1;

[ApiVersion("1.0")]
[Authorize]
public sealed class InventoryController : BaseApiController
{
    private readonly IInventoryService _inventoryService;
    private readonly IValidator<CreateSupplierRequest> _supplierValidator;
    private readonly IValidator<CreateInventoryItemRequest> _itemValidator;
    private readonly IValidator<CreateStockRequisitionRequest> _requisitionValidator;
    private readonly IValidator<CreatePurchaseOrderRequest> _poValidator;
    private readonly IValidator<CreateGoodsReceiptRequest> _grnValidator;
    private readonly IValidator<AdjustInventoryStockRequest> _adjustValidator;

    public InventoryController(
        IInventoryService inventoryService,
        IValidator<CreateSupplierRequest> supplierValidator,
        IValidator<CreateInventoryItemRequest> itemValidator,
        IValidator<CreateStockRequisitionRequest> requisitionValidator,
        IValidator<CreatePurchaseOrderRequest> poValidator,
        IValidator<CreateGoodsReceiptRequest> grnValidator,
        IValidator<AdjustInventoryStockRequest> adjustValidator)
    {
        _inventoryService = inventoryService;
        _supplierValidator = supplierValidator;
        _itemValidator = itemValidator;
        _requisitionValidator = requisitionValidator;
        _poValidator = poValidator;
        _grnValidator = grnValidator;
        _adjustValidator = adjustValidator;
    }

    [HttpGet("suppliers")]
    [HasPermission("Inventory.Item.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<SupplierDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SupplierDto>>>> GetSuppliers(
        [FromQuery] Guid? hospitalId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _inventoryService.GetSuppliersAsync(hospitalId, cancellationToken), "Suppliers retrieved.");
    }

    [HttpPost("suppliers")]
    [HasPermission("Inventory.Supplier.Manage")]
    [ProducesResponseType(typeof(ApiResponse<SupplierDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<SupplierDto>>> CreateSupplier(
        [FromBody] CreateSupplierRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_supplierValidator, request, cancellationToken);
        var created = await _inventoryService.CreateSupplierAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetSuppliers), new { hospitalId = created.HospitalId }, created, "Supplier created.");
    }

    [HttpGet("items")]
    [HasPermission("Inventory.Item.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<InventoryItemDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<InventoryItemDto>>>> GetItems(
        [FromQuery] Guid? hospitalId,
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _inventoryService.GetItemsAsync(hospitalId, branchId, cancellationToken), "Inventory items retrieved.");
    }

    [HttpPost("items")]
    [HasPermission("Inventory.Item.Create")]
    [ProducesResponseType(typeof(ApiResponse<InventoryItemDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<InventoryItemDto>>> CreateItem(
        [FromBody] CreateInventoryItemRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_itemValidator, request, cancellationToken);
        var created = await _inventoryService.CreateItemAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetItems), new { hospitalId = created.HospitalId }, created, "Inventory item created.");
    }

    [HttpGet("requisitions")]
    [HasPermission("Inventory.Item.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<StockRequisitionDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<StockRequisitionDto>>>> GetRequisitions(
        [FromQuery] Guid? hospitalId,
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _inventoryService.GetRequisitionsAsync(hospitalId, branchId, cancellationToken), "Stock requisitions retrieved.");
    }

    [HttpPost("requisitions")]
    [HasPermission("Inventory.Item.Create")]
    [ProducesResponseType(typeof(ApiResponse<StockRequisitionDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<StockRequisitionDto>>> CreateRequisition(
        [FromBody] CreateStockRequisitionRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_requisitionValidator, request, cancellationToken);
        var created = await _inventoryService.CreateRequisitionAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetRequisitions), new { hospitalId = created.HospitalId, branchId = created.BranchId }, created, "Stock requisition submitted.");
    }

    [HttpPost("requisitions/{id:guid}/decide")]
    [HasPermission("Inventory.Requisition.Approve")]
    [ProducesResponseType(typeof(ApiResponse<StockRequisitionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<StockRequisitionDto>>> DecideRequisition(
        Guid id,
        [FromBody] ApproveRequisitionRequest request,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _inventoryService.DecideRequisitionAsync(id, request, cancellationToken), "Requisition decision recorded.");
    }

    [HttpPost("requisitions/{id:guid}/issue")]
    [HasPermission("Inventory.Stock.Adjust")]
    [ProducesResponseType(typeof(ApiResponse<StockRequisitionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<StockRequisitionDto>>> IssueRequisition(
        Guid id,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _inventoryService.IssueRequisitionAsync(id, cancellationToken), "Stock issued against requisition.");
    }

    [HttpGet("purchase-orders")]
    [HasPermission("Inventory.Item.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PurchaseOrderDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PurchaseOrderDto>>>> GetPurchaseOrders(
        [FromQuery] Guid? hospitalId,
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _inventoryService.GetPurchaseOrdersAsync(hospitalId, branchId, cancellationToken), "Purchase orders retrieved.");
    }

    [HttpPost("purchase-orders")]
    [HasPermission("Inventory.Item.Create")]
    [ProducesResponseType(typeof(ApiResponse<PurchaseOrderDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<PurchaseOrderDto>>> CreatePurchaseOrder(
        [FromBody] CreatePurchaseOrderRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_poValidator, request, cancellationToken);
        var created = await _inventoryService.CreatePurchaseOrderAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetPurchaseOrders), new { hospitalId = created.HospitalId, branchId = created.BranchId }, created, "Purchase order drafted.");
    }

    [HttpPost("purchase-orders/{id:guid}/approve")]
    [HasPermission("Inventory.PurchaseOrder.Approve")]
    [ProducesResponseType(typeof(ApiResponse<PurchaseOrderDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PurchaseOrderDto>>> ApprovePurchaseOrder(
        Guid id,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _inventoryService.ApprovePurchaseOrderAsync(id, cancellationToken), "Purchase order approved.");
    }

    [HttpPost("purchase-orders/{id:guid}/receive-goods")]
    [HasPermission("Inventory.Item.Edit")]
    [ProducesResponseType(typeof(ApiResponse<GoodsReceiptDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<GoodsReceiptDto>>> ReceiveGoods(
        Guid id,
        [FromBody] CreateGoodsReceiptRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_grnValidator, request, cancellationToken);
        var created = await _inventoryService.ReceiveGoodsAsync(id, request, cancellationToken);
        return CreatedResponse(nameof(GetPurchaseOrders), new { }, created, "Goods receipt note posted.");
    }

    [HttpPost("stock/adjust")]
    [HasPermission("Inventory.Stock.Adjust")]
    [ProducesResponseType(typeof(ApiResponse<StockMovementLedgerDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<StockMovementLedgerDto>>> AdjustStock(
        [FromBody] AdjustInventoryStockRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_adjustValidator, request, cancellationToken);
        return SuccessResponse(await _inventoryService.AdjustStockAsync(request, cancellationToken), "Stock balance adjusted.");
    }

    [HttpGet("ledger")]
    [HasPermission("Inventory.Item.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<StockMovementLedgerDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<StockMovementLedgerDto>>>> GetStockLedger(
        [FromQuery] Guid? hospitalId,
        [FromQuery] Guid? inventoryItemId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _inventoryService.GetStockLedgerAsync(hospitalId, inventoryItemId, cancellationToken), "Stock movement ledger retrieved.");
    }
}

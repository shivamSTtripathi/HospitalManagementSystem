using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Domain.Entities.Pharmacy;
using HMS.Domain.Enums;
using HMS.Infrastructure.Persistence;
using HMS.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HMS.Tests.Integration;

[Collection(HmsIntegrationCollection.Name)]
public sealed class Phase7PharmacyAndInventoryTests
{
    private readonly IsolatedHmsWebApplicationFactory _factory;

    public Phase7PharmacyAndInventoryTests(IsolatedHmsWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Phase7_PharmacyFefoOtcReturnsAndInventoryProcurementRequisitions_EndToEnd_ShouldWork()
    {
        using var superClient = _factory.CreateClient();
        var superAuth = await LoginAsync(superClient, "/api/v1/auth/login/super-admin", "superadmin_test", "SuperAdmin@2026!");
        superClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", superAuth.AccessToken);

        var h1 = await CreateHospitalAsync(superClient, "Phase7 Pharmacy Hospital", "P7HOSP1");
        var h2 = await CreateHospitalAsync(superClient, "Phase7 Remote Hospital", "P7HOSP2");

        var b1 = await CreateBranchAsync(superClient, h1.Id, "Main Stores & Pharmacy", "P7B1A");
        var b2 = await CreateBranchAsync(superClient, h2.Id, "Remote Stores", "P7B2A");

        var deptMed = await CreateDepartmentAsync(superClient, h1.Id, b1.Id, "General Medicine", "P7MED");
        _ = await CreateDepartmentAsync(superClient, h2.Id, b2.Id, "Medicine", "P7RMED");

        var hospAdminRoleId = await GetRoleIdAsync("Hospital Administrator");
        var recepRoleId = await GetRoleIdAsync("Receptionist");
        var patRegRoleId = await GetRoleIdAsync("Patient Registration Officer");
        var doctorRoleId = await GetRoleIdAsync("Doctor");
        var pharmRoleId = await GetRoleIdAsync("Pharmacist");
        var srPharmRoleId = await GetRoleIdAsync("Senior Pharmacist");
        var pharmMgrRoleId = await GetRoleIdAsync("Pharmacy Manager");
        var storeRoleId = await GetRoleIdAsync("Storekeeper");
        var invMgrRoleId = await GetRoleIdAsync("Inventory Manager");

        _ = await CreateUserAsync(superClient, "p7_admin_h1", "p7.admin1@hms.local", "P7 H1 Admin", UserPortalType.HospitalAdmin, [hospAdminRoleId], h1.Id, null);
        _ = await CreateUserAsync(superClient, "p7_admin_h2", "p7.admin2@hms.local", "P7 H2 Admin", UserPortalType.HospitalAdmin, [hospAdminRoleId], h2.Id, null);
        _ = await CreateUserAsync(superClient, "p7_recep_h1", "p7.recep1@hms.local", "P7 Recep", UserPortalType.Staff, [recepRoleId, patRegRoleId], h1.Id, b1.Id);
        _ = await CreateUserAsync(superClient, "p7_doc_h1", "p7.doc1@hms.local", "Dr. Vikram Joshi", UserPortalType.Staff, [doctorRoleId], h1.Id, b1.Id);
        _ = await CreateUserAsync(superClient, "p7_pharm_h1", "p7.pharm1@hms.local", "Pharmacist Riya", UserPortalType.Staff, [pharmRoleId], h1.Id, b1.Id);
        _ = await CreateUserAsync(superClient, "p7_srpharm_h1", "p7.srpharm1@hms.local", "Senior Pharmacist Kabir", UserPortalType.Staff, [srPharmRoleId], h1.Id, b1.Id);
        _ = await CreateUserAsync(superClient, "p7_pharmmgr_h1", "p7.pharmmgr1@hms.local", "Pharm Mgr Suresh", UserPortalType.Staff, [pharmMgrRoleId], h1.Id, b1.Id);
        _ = await CreateUserAsync(superClient, "p7_store_h1", "p7.store1@hms.local", "Storekeeper Karan", UserPortalType.Staff, [storeRoleId], h1.Id, b1.Id);
        _ = await CreateUserAsync(superClient, "p7_invmgr_h1", "p7.invmgr1@hms.local", "Inv Mgr Meera", UserPortalType.Staff, [invMgrRoleId], h1.Id, b1.Id);

        var admin1Client = await CreateAuthedClientAsync("/api/v1/auth/login/hospital-admin", "p7_admin_h1", "StrongPass@2026!");
        var admin2Client = await CreateAuthedClientAsync("/api/v1/auth/login/hospital-admin", "p7_admin_h2", "StrongPass@2026!");
        var recepClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p7_recep_h1", "StrongPass@2026!");
        var docClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p7_doc_h1", "StrongPass@2026!");
        var pharmClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p7_pharm_h1", "StrongPass@2026!");
        var srPharmClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p7_srpharm_h1", "StrongPass@2026!");
        var pharmMgrClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p7_pharmmgr_h1", "StrongPass@2026!");
        var storeClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p7_store_h1", "StrongPass@2026!");
        var invMgrClient = await CreateAuthedClientAsync("/api/v1/auth/login/staff", "p7_invmgr_h1", "StrongPass@2026!");

        var doc1 = await CreateDoctorAsync(admin1Client, h1.Id, b1.Id, deptMed.Id, "P7-MCI-001", "Dr. Vikram Joshi", "vikram@p7.hms.local");
        var p1 = await CreatePatientAsync(recepClient, h1.Id, b1.Id, "Ananya Deshmukh", "9823300001");

        // 1. SUPPLIER REGISTRATION & PHARMACY MEDICINE MASTER RBAC
        var supResp = await invMgrClient.PostAsJsonAsync("/api/v1/inventory/suppliers", new CreateSupplierRequest
        {
            HospitalId = h1.Id,
            Code = "SUP-PHM-01",
            Name = "Apex MedTech & Pharma",
            ContactPerson = "Rajesh Verma",
            Email = "orders@apexmed.example.com",
            PaymentTerms = "Net 30"
        });
        supResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var supplier = (await supResp.Content.ReadFromJsonAsync<ApiResponse<SupplierDto>>())!.Data!;

        // Ordinary Pharmacist cannot add medicines (403); Pharmacy Manager can (201)
        (await pharmClient.PostAsJsonAsync("/api/v1/pharmacy/medicines", new CreateMedicineRequest
        {
            HospitalId = h1.Id, Code = "UNAUTH", Name = "Blocked Med", GenericName = "None"
        })).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var amoxResp = await pharmMgrClient.PostAsJsonAsync("/api/v1/pharmacy/medicines", new CreateMedicineRequest
        {
            HospitalId = h1.Id,
            Code = "AMOX500",
            Name = "Amoxicillin 500mg Cap",
            GenericName = "Amoxicillin",
            Category = "Antibiotic",
            DosageForm = "Capsule",
            Strength = "500mg",
            UnitOfMeasure = "Capsule",
            ReorderLevel = 25,
            DefaultMrp = 15.00m,
            RequiresPrescription = true
        });
        amoxResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var amox = (await amoxResp.Content.ReadFromJsonAsync<ApiResponse<MedicineDto>>())!.Data!;

        var paraResp = await pharmMgrClient.PostAsJsonAsync("/api/v1/pharmacy/medicines", new CreateMedicineRequest
        {
            HospitalId = h1.Id,
            Code = "PARA500",
            Name = "Paracetamol 500mg Tab",
            GenericName = "Paracetamol",
            Category = "Analgesic",
            DosageForm = "Tablet",
            Strength = "500mg",
            UnitOfMeasure = "Tablet",
            ReorderLevel = 50,
            DefaultMrp = 4.00m,
            RequiresPrescription = false
        });
        paraResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var para = (await paraResp.Content.ReadFromJsonAsync<ApiResponse<MedicineDto>>())!.Data!;

        // 2. BATCH INTAKE, EXPIRED-BATCH GUARD & FEFO ORDERING
        // Ordinary Pharmacist cannot manage batch stock (403); Senior Pharmacist cannot receive an already-expired batch (400)
        (await pharmClient.PostAsJsonAsync("/api/v1/pharmacy/batches", new ReceiveMedicineBatchRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            MedicineId = amox.Id,
            SupplierId = supplier.Id,
            BatchNumber = "BATCH-NOAUTH",
            ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
            Quantity = 10,
            PurchasePrice = 8m,
            SellingPrice = 15m
        })).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        (await srPharmClient.PostAsJsonAsync("/api/v1/pharmacy/batches", new ReceiveMedicineBatchRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            MedicineId = amox.Id,
            SupplierId = supplier.Id,
            BatchNumber = "BATCH-DEAD",
            ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-5)),
            Quantity = 20,
            PurchasePrice = 8m,
            SellingPrice = 15m
        })).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Insert a historical expired batch directly in DB to verify FEFO skips expired batches and alerts flag it
        using (var seedScope = _factory.Services.CreateScope())
        {
            var dbSeed = seedScope.ServiceProvider.GetRequiredService<HmsDbContext>();
            dbSeed.MedicineBatches.Add(new MedicineBatch
            {
                HospitalId = h1.Id,
                BranchId = b1.Id,
                MedicineId = amox.Id,
                SupplierId = supplier.Id,
                BatchNumber = "BATCH-EXPIRED-00",
                ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-10)),
                InitialQuantity = 10,
                AvailableQuantity = 10,
                PurchasePrice = 8m,
                SellingPrice = 15m,
                IsActive = true
            });
            await dbSeed.SaveChangesAsync();
        }

        // Receive Later-expiring batch first, then Sooner-expiring batch (expiring in 15 days) to verify strict FEFO selection!
        (await srPharmClient.PostAsJsonAsync("/api/v1/pharmacy/batches", new ReceiveMedicineBatchRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            MedicineId = amox.Id,
            SupplierId = supplier.Id,
            BatchNumber = "BATCH-LATER",
            ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(180)),
            Quantity = 20,
            PurchasePrice = 9m,
            SellingPrice = 15m
        })).StatusCode.Should().Be(HttpStatusCode.Created);

        (await srPharmClient.PostAsJsonAsync("/api/v1/pharmacy/batches", new ReceiveMedicineBatchRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            MedicineId = amox.Id,
            SupplierId = supplier.Id,
            BatchNumber = "BATCH-SOON",
            ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(15)),
            Quantity = 6,
            PurchasePrice = 8.5m,
            SellingPrice = 15m
        })).StatusCode.Should().Be(HttpStatusCode.Created);

        (await srPharmClient.PostAsJsonAsync("/api/v1/pharmacy/batches", new ReceiveMedicineBatchRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            MedicineId = para.Id,
            SupplierId = supplier.Id,
            BatchNumber = "PARA-B1",
            ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(365)),
            Quantity = 30,
            PurchasePrice = 2m,
            SellingPrice = 4m
        })).StatusCode.Should().Be(HttpStatusCode.Created);

        // 3. PRESCRIPTION CREATE -> APPROVE -> FEFO DISPENSE -> PARTIAL RETURN & RESTOCK
        var rxCreateResp = await docClient.PostAsJsonAsync("/api/v1/prescriptions", new CreatePrescriptionRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            DepartmentId = deptMed.Id,
            PatientId = p1.Id,
            DoctorId = doc1.Id,
            Items =
            [
                new PrescriptionItemInput
                {
                    MedicineName = "Amoxicillin 500mg",
                    GenericName = "Amoxicillin",
                    Strength = "500mg",
                    DosageForm = "Capsule",
                    Dosage = "1 cap",
                    Route = "Oral",
                    Frequency = "TID",
                    DurationDays = 5,
                    Quantity = 10
                }
            ]
        });
        rxCreateResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var rx = (await rxCreateResp.Content.ReadFromJsonAsync<ApiResponse<PrescriptionDto>>())!.Data!;
        var rxItem = rx.Items.Single();

        // Draft Rx cannot be dispensed (409)
        (await pharmClient.PostAsJsonAsync($"/api/v1/pharmacy/prescriptions/{rx.Id}/dispense", new DispensePrescriptionRequest
        {
            Strategy = StockAllocationStrategy.FEFO,
            Items = [new DispensePrescriptionLineInput { PrescriptionItemId = rxItem.Id, MedicineId = amox.Id, Quantity = 10 }]
        })).StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Doctor approves Rx, then Pharmacist dispenses 10 caps via FEFO (should consume 6 from BATCH-SOON and 4 from BATCH-LATER, skipping BATCH-EXPIRED-00)
        (await docClient.PostAsJsonAsync($"/api/v1/prescriptions/{rx.Id}/approve", new ApprovePrescriptionRequest()))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var dispenseResp = await pharmClient.PostAsJsonAsync($"/api/v1/pharmacy/prescriptions/{rx.Id}/dispense", new DispensePrescriptionRequest
        {
            Strategy = StockAllocationStrategy.FEFO,
            Items = [new DispensePrescriptionLineInput { PrescriptionItemId = rxItem.Id, MedicineId = amox.Id, Quantity = 10 }]
        });
        dispenseResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var dispenseSale = (await dispenseResp.Content.ReadFromJsonAsync<ApiResponse<PharmacySaleDto>>())!.Data!;
        dispenseSale.Items.Should().HaveCount(2);
        dispenseSale.Items.Should().ContainSingle(i => i.BatchNumber == "BATCH-SOON" && i.Quantity == 6);
        dispenseSale.Items.Should().ContainSingle(i => i.BatchNumber == "BATCH-LATER" && i.Quantity == 4);
        dispenseSale.Items.Should().NotContain(i => i.BatchNumber == "BATCH-EXPIRED-00");
        dispenseSale.NetAmount.Should().Be(150.00m);

        var rxAfterDispense = (await (await docClient.GetAsync($"/api/v1/prescriptions/{rx.Id}")).Content.ReadFromJsonAsync<ApiResponse<PrescriptionDto>>())!.Data!;
        rxAfterDispense.Status.Should().Be(PrescriptionStatus.Dispensed);

        // OTC sale must reject Rx-required Amoxicillin (409), and succeed for Paracetamol (201)
        (await pharmClient.PostAsJsonAsync("/api/v1/pharmacy/otc-sales", new CreateOtcSaleRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            CustomerName = "Walk-in Patient",
            Items = [new OtcSaleLineInput { MedicineId = amox.Id, Quantity = 2 }]
        })).StatusCode.Should().Be(HttpStatusCode.Conflict);

        var otcResp = await pharmClient.PostAsJsonAsync("/api/v1/pharmacy/otc-sales", new CreateOtcSaleRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            CustomerName = "Walk-in Customer",
            DiscountAmount = 2.00m,
            Items = [new OtcSaleLineInput { MedicineId = para.Id, Quantity = 5 }]
        });
        otcResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var otcSale = (await otcResp.Content.ReadFromJsonAsync<ApiResponse<PharmacySaleDto>>())!.Data!;
        otcSale.NetAmount.Should().Be(18.00m);

        // Audited Return with batch restocking (ordinary Pharmacist blocked 403; Senior Pharmacist allowed 201)
        var laterSaleItem = dispenseSale.Items.Single(i => i.BatchNumber == "BATCH-LATER");
        (await pharmClient.PostAsJsonAsync($"/api/v1/pharmacy/sales/{dispenseSale.Id}/returns", new CreatePharmacyReturnRequest
        {
            Reason = "Unauthorized return attempt",
            RestockToBatch = true,
            Items = [new ReturnSaleLineInput { PharmacySaleItemId = laterSaleItem.Id, QuantityToReturn = 1 }]
        })).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var returnResp = await srPharmClient.PostAsJsonAsync($"/api/v1/pharmacy/sales/{dispenseSale.Id}/returns", new CreatePharmacyReturnRequest
        {
            Reason = "Doctor reduced duration after lab review",
            RestockToBatch = true,
            Items = [new ReturnSaleLineInput { PharmacySaleItemId = laterSaleItem.Id, QuantityToReturn = 2 }]
        });
        returnResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var retDto = (await returnResp.Content.ReadFromJsonAsync<ApiResponse<PharmacyReturnDto>>())!.Data!;
        retDto.TotalRefundAmount.Should().Be(30.00m);

        // Alerts check: Low stock (<25 for Amox: 18 non-expired remaining! <50 for Para: 25 remaining), expiring soon, and expired stock batch!
        var alertsResp = await pharmClient.GetAsync($"/api/v1/pharmacy/alerts?hospitalId={h1.Id}&expiryDaysThreshold=30");
        alertsResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var alerts = (await alertsResp.Content.ReadFromJsonAsync<ApiResponse<PharmacyAlertsDto>>())!.Data!;
        alerts.LowStockMedicines.Should().Contain(m => m.Code == "AMOX500" && m.NonExpiredAvailableStock == 18);
        alerts.LowStockMedicines.Should().Contain(m => m.Code == "PARA500" && m.NonExpiredAvailableStock == 25);
        alerts.ExpiredBatchesWithStock.Should().ContainSingle(b => b.BatchNumber == "BATCH-EXPIRED-00");

        // 4. INVENTORY: ITEM -> REQUISITION APPROVAL & ISSUE BLOCKING -> PO -> APPROVE -> PARTIAL/FULL GRN -> ISSUE -> LEDGER
        var itemResp = await storeClient.PostAsJsonAsync("/api/v1/inventory/items", new CreateInventoryItemRequest
        {
            HospitalId = h1.Id,
            Code = "GLV-SRG",
            Name = "Sterile Latex Gloves",
            Category = "Surgical Consumables",
            UnitOfMeasure = "Box",
            ReorderLevel = 15,
            StandardCost = 120.00m
        });
        itemResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var invItem = (await itemResp.Content.ReadFromJsonAsync<ApiResponse<InventoryItemDto>>())!.Data!;

        var reqResp = await storeClient.PostAsJsonAsync("/api/v1/inventory/requisitions", new CreateStockRequisitionRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            DepartmentId = deptMed.Id,
            Notes = "OPD weekly gloves",
            Items = [new RequisitionLineInput { InventoryItemId = invItem.Id, RequestedQuantity = 10 }]
        });
        reqResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var reqDto = (await reqResp.Content.ReadFromJsonAsync<ApiResponse<StockRequisitionDto>>())!.Data!;

        // Storekeeper CANNOT approve requisition (403); Inventory Manager CAN (200)
        (await storeClient.PostAsJsonAsync($"/api/v1/inventory/requisitions/{reqDto.Id}/decide", new ApproveRequisitionRequest { Approve = true }))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);

        (await invMgrClient.PostAsJsonAsync($"/api/v1/inventory/requisitions/{reqDto.Id}/decide", new ApproveRequisitionRequest { Approve = true }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        // Issuing while branch stock is 0 must fail with 409 Conflict
        (await storeClient.PostAsync($"/api/v1/inventory/requisitions/{reqDto.Id}/issue", null))
            .StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Create Draft PO -> Storekeeper cannot approve (403) & cannot receive Draft PO (409) -> InvMgr approves -> Storekeeper receives partial & final GRN
        var poResp = await storeClient.PostAsJsonAsync("/api/v1/inventory/purchase-orders", new CreatePurchaseOrderRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            SupplierId = supplier.Id,
            StockRequisitionId = reqDto.Id,
            Items = [new PurchaseOrderLineInput { InventoryItemId = invItem.Id, OrderedQuantity = 30, UnitCost = 115.00m }]
        });
        poResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var po = (await poResp.Content.ReadFromJsonAsync<ApiResponse<PurchaseOrderDto>>())!.Data!;
        var poItem = po.Items.Single();

        (await storeClient.PostAsync($"/api/v1/inventory/purchase-orders/{po.Id}/approve", null))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);

        (await storeClient.PostAsJsonAsync($"/api/v1/inventory/purchase-orders/{po.Id}/receive-goods", new CreateGoodsReceiptRequest
        {
            Items = [new GoodsReceiptLineInput { PurchaseOrderItemId = poItem.Id, ReceivedQuantity = 10 }]
        })).StatusCode.Should().Be(HttpStatusCode.Conflict);

        (await invMgrClient.PostAsync($"/api/v1/inventory/purchase-orders/{po.Id}/approve", null))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var grn1Resp = await storeClient.PostAsJsonAsync($"/api/v1/inventory/purchase-orders/{po.Id}/receive-goods", new CreateGoodsReceiptRequest
        {
            SupplierInvoiceNumber = "INV-APEX-101",
            Items = [new GoodsReceiptLineInput { PurchaseOrderItemId = poItem.Id, ReceivedQuantity = 12, LotNumber = "LOT-G1" }]
        });
        grn1Resp.StatusCode.Should().Be(HttpStatusCode.Created);

        var grn2Resp = await storeClient.PostAsJsonAsync($"/api/v1/inventory/purchase-orders/{po.Id}/receive-goods", new CreateGoodsReceiptRequest
        {
            SupplierInvoiceNumber = "INV-APEX-102",
            Items = [new GoodsReceiptLineInput { PurchaseOrderItemId = poItem.Id, ReceivedQuantity = 18, LotNumber = "LOT-G2" }]
        });
        grn2Resp.StatusCode.Should().Be(HttpStatusCode.Created);

        var poListResp = await invMgrClient.GetAsync($"/api/v1/inventory/purchase-orders?hospitalId={h1.Id}");
        poListResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var poFinal = (await poListResp.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<PurchaseOrderDto>>>())!.Data!
            .Single(p => p.Id == po.Id);
        poFinal.Status.Should().Be(PurchaseOrderStatus.Received);

        // Now Issue the approved requisition of 10 boxes (30 -> 20)
        var issueResp = await storeClient.PostAsync($"/api/v1/inventory/requisitions/{reqDto.Id}/issue", null);
        issueResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var issuedReq = (await issueResp.Content.ReadFromJsonAsync<ApiResponse<StockRequisitionDto>>())!.Data!;
        issuedReq.Status.Should().Be(RequisitionStatus.Fulfilled);

        // Adjust stock -2 (20 -> 18) and verify ledger & live stock balance
        var adjResp = await storeClient.PostAsJsonAsync("/api/v1/inventory/stock/adjust", new AdjustInventoryStockRequest
        {
            HospitalId = h1.Id,
            BranchId = b1.Id,
            InventoryItemId = invItem.Id,
            QuantityDelta = -2,
            Notes = "Damaged outer carton write-off"
        });
        adjResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var adjEntry = (await adjResp.Content.ReadFromJsonAsync<ApiResponse<StockMovementLedgerDto>>())!.Data!;
        adjEntry.BalanceAfter.Should().Be(18);

        var itemsList = (await (await invMgrClient.GetAsync($"/api/v1/inventory/items?hospitalId={h1.Id}&branchId={b1.Id}"))
            .Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<InventoryItemDto>>>())!.Data!;
        itemsList.Single(x => x.Id == invItem.Id).TotalQuantityOnHand.Should().Be(18);

        // 5. CROSS-HOSPITAL ISOLATION & AUDIT LOGS
        (await admin2Client.GetAsync($"/api/v1/pharmacy/sales/{dispenseSale.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await admin2Client.GetAsync($"/api/v1/pharmacy/medicines?hospitalId={h1.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await admin2Client.GetAsync($"/api/v1/inventory/purchase-orders?hospitalId={h1.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HmsDbContext>();
        (await db.AuditLogs.AnyAsync(a => a.Action == "PRESCRIPTION_DISPENSED")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "PHARMACY_OTC_SALE")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "PHARMACY_RETURN_PROCESSED")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "PURCHASE_ORDER_APPROVED")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "GOODS_RECEIPT_POSTED")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "REQUISITION_ISSUED")).Should().BeTrue();
        (await db.AuditLogs.AnyAsync(a => a.Action == "INVENTORY_STOCK_ADJUSTED")).Should().BeTrue();
    }

    private async Task<HttpClient> CreateAuthedClientAsync(string loginRoute, string username, string password)
    {
        var client = _factory.CreateClient();
        var auth = await LoginAsync(client, loginRoute, username, password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return client;
    }

    private static async Task<HospitalDto> CreateHospitalAsync(HttpClient superClient, string name, string code)
    {
        var resp = await superClient.PostAsJsonAsync("/api/v1/hospitals", new CreateHospitalRequest(
            name, code, $"REG-{code}", $"LIC-{code}", "Multi-Specialty",
            "500 Pharma Rd", null, "Pune", "Maharashtra", "411001", "India",
            "9820000071", $"info@{code.ToLowerInvariant()}.hms.local"));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<HospitalDto>>())!.Data!;
    }

    private static async Task<BranchDto> CreateBranchAsync(HttpClient superClient, Guid hospitalId, string name, string code)
    {
        var resp = await superClient.PostAsJsonAsync("/api/v1/branches", new CreateBranchRequest(
            hospitalId, name, code, "500 Pharma Rd", null, "Pune", "Maharashtra", "411001", "India",
            "9820000072", $"branch@{code.ToLowerInvariant()}.hms.local", true));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<BranchDto>>())!.Data!;
    }

    private static async Task<DepartmentDto> CreateDepartmentAsync(HttpClient superClient, Guid hospitalId, Guid branchId, string name, string code)
    {
        var resp = await superClient.PostAsJsonAsync("/api/v1/departments", new CreateDepartmentRequest(
            hospitalId, branchId, name, code, "Clinical"));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<DepartmentDto>>())!.Data!;
    }

    private static async Task<DoctorDto> CreateDoctorAsync(
        HttpClient client, Guid hospitalId, Guid branchId, Guid departmentId,
        string regNo, string fullName, string email)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/doctors", new CreateDoctorRequest(
            hospitalId, branchId, null, null, fullName, "Male", new DateOnly(1980, 4, 15),
            "9833000071", email, regNo, "MBBS, MD", "General Medicine", 14, 700m, 20, null,
            [new DoctorDepartmentAssignmentInput(departmentId, branchId, true)]));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<DoctorDto>>())!.Data!;
    }

    private static async Task<PatientDto> CreatePatientAsync(
        HttpClient client, Guid hospitalId, Guid branchId, string fullName, string contact)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/patients", new CreatePatientRequest(
            hospitalId, branchId, fullName, new DateOnly(1992, 6, 20), null, "Female", "B+",
            contact, $"{fullName.Replace(" ", ".").ToLowerInvariant()}@p7example.com", "General", "Walk-In",
            null, true, "12 FC Road", null, "Pune", "Maharashtra", "411004", "India",
            "Kin", "Spouse", "9899000071"));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<PatientRegistrationResultDto>>())!.Data!.Patient;
    }

    private static async Task<UserDetailDto> CreateUserAsync(
        HttpClient superClient, string userName, string email, string fullName,
        UserPortalType portalType, List<Guid> roleIds, Guid hospitalId, Guid? branchId)
    {
        var resp = await superClient.PostAsJsonAsync("/api/v1/users", new CreateUserRequest(
            userName, email, fullName, "StrongPass@2026!", portalType,
            MustChangePassword: false,
            RoleIds: roleIds,
            Hospitals: [new HospitalScopeInput(hospitalId, null, null, true)],
            Branches: branchId.HasValue ? [new BranchScopeInput(hospitalId, branchId.Value, null, null, true)] : null,
            Departments: null));
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<UserDetailDto>>())!.Data!;
    }

    private static async Task<AuthTokenResponse> LoginAsync(HttpClient client, string route, string identifier, string password)
    {
        var resp = await client.PostAsJsonAsync(route, new LoginRequest(identifier, password));
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<AuthTokenResponse>>())!.Data!;
    }

    private async Task<Guid> GetRoleIdAsync(string roleName)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HmsDbContext>();
        return (await db.Roles.FirstAsync(r => r.NormalizedName == roleName.ToUpperInvariant())).Id;
    }
}

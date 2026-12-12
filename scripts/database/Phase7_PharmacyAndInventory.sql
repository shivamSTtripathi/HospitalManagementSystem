BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE TABLE [InventoryItems] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(40) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Category] nvarchar(80) NOT NULL,
        [UnitOfMeasure] nvarchar(40) NOT NULL,
        [ReorderLevel] int NOT NULL,
        [StandardCost] decimal(18,2) NOT NULL,
        [Description] nvarchar(500) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_InventoryItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_InventoryItems_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE TABLE [Medicines] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(40) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [GenericName] nvarchar(200) NOT NULL,
        [Manufacturer] nvarchar(150) NULL,
        [Category] nvarchar(80) NOT NULL,
        [DosageForm] nvarchar(60) NOT NULL,
        [Strength] nvarchar(80) NOT NULL,
        [UnitOfMeasure] nvarchar(40) NOT NULL,
        [ReorderLevel] int NOT NULL,
        [DefaultMrp] decimal(18,2) NOT NULL,
        [RequiresPrescription] bit NOT NULL,
        [IsNarcotic] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Medicines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Medicines_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE TABLE [PharmacySales] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [SaleNumber] nvarchar(64) NOT NULL,
        [SaleType] int NOT NULL,
        [PatientId] uniqueidentifier NULL,
        [PrescriptionId] uniqueidentifier NULL,
        [CustomerName] nvarchar(200) NULL,
        [TotalAmount] decimal(18,2) NOT NULL,
        [DiscountAmount] decimal(18,2) NOT NULL,
        [NetAmount] decimal(18,2) NOT NULL,
        [AllocationStrategy] int NOT NULL,
        [Status] int NOT NULL,
        [DispensedAtUtc] datetime2 NOT NULL,
        [DispensedBy] nvarchar(128) NULL,
        [Notes] nvarchar(1000) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_PharmacySales] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PharmacySales_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PharmacySales_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PharmacySales_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PharmacySales_Prescriptions_PrescriptionId] FOREIGN KEY ([PrescriptionId]) REFERENCES [Prescriptions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE TABLE [StockRequisitions] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [DepartmentId] uniqueidentifier NOT NULL,
        [RequisitionNumber] nvarchar(64) NOT NULL,
        [Status] int NOT NULL,
        [RequestedAtUtc] datetime2 NOT NULL,
        [RequestedBy] nvarchar(128) NULL,
        [ApprovedAtUtc] datetime2 NULL,
        [ApprovedBy] nvarchar(128) NULL,
        [RejectionReason] nvarchar(500) NULL,
        [Notes] nvarchar(1000) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_StockRequisitions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StockRequisitions_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StockRequisitions_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StockRequisitions_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE TABLE [Suppliers] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(40) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [ContactPerson] nvarchar(150) NULL,
        [Phone] nvarchar(32) NULL,
        [Email] nvarchar(200) NULL,
        [TaxNumber] nvarchar(64) NULL,
        [Address] nvarchar(500) NULL,
        [PaymentTerms] nvarchar(100) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Suppliers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Suppliers_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE TABLE [InventoryStockBalances] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [InventoryItemId] uniqueidentifier NOT NULL,
        [QuantityOnHand] int NOT NULL,
        [LastUpdatedAtUtc] datetime2 NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_InventoryStockBalances] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_InventoryStockBalances_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_InventoryStockBalances_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_InventoryStockBalances_InventoryItems_InventoryItemId] FOREIGN KEY ([InventoryItemId]) REFERENCES [InventoryItems] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE TABLE [StockMovementLedgers] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [DepartmentId] uniqueidentifier NULL,
        [InventoryItemId] uniqueidentifier NOT NULL,
        [MovementType] int NOT NULL,
        [QuantityDelta] int NOT NULL,
        [BalanceAfter] int NOT NULL,
        [ReferenceNumber] nvarchar(80) NULL,
        [Notes] nvarchar(500) NULL,
        [OccurredAtUtc] datetime2 NOT NULL,
        [PerformedBy] nvarchar(128) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_StockMovementLedgers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StockMovementLedgers_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StockMovementLedgers_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StockMovementLedgers_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StockMovementLedgers_InventoryItems_InventoryItemId] FOREIGN KEY ([InventoryItemId]) REFERENCES [InventoryItems] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE TABLE [PharmacyReturns] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [PharmacySaleId] uniqueidentifier NOT NULL,
        [ReturnNumber] nvarchar(64) NOT NULL,
        [Reason] nvarchar(500) NOT NULL,
        [TotalRefundAmount] decimal(18,2) NOT NULL,
        [RestockToBatch] bit NOT NULL,
        [ReturnedAtUtc] datetime2 NOT NULL,
        [ProcessedBy] nvarchar(128) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_PharmacyReturns] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PharmacyReturns_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PharmacyReturns_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PharmacyReturns_PharmacySales_PharmacySaleId] FOREIGN KEY ([PharmacySaleId]) REFERENCES [PharmacySales] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE TABLE [StockRequisitionItems] (
        [Id] uniqueidentifier NOT NULL,
        [StockRequisitionId] uniqueidentifier NOT NULL,
        [InventoryItemId] uniqueidentifier NOT NULL,
        [RequestedQuantity] int NOT NULL,
        [ApprovedQuantity] int NOT NULL,
        [IssuedQuantity] int NOT NULL,
        CONSTRAINT [PK_StockRequisitionItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StockRequisitionItems_InventoryItems_InventoryItemId] FOREIGN KEY ([InventoryItemId]) REFERENCES [InventoryItems] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StockRequisitionItems_StockRequisitions_StockRequisitionId] FOREIGN KEY ([StockRequisitionId]) REFERENCES [StockRequisitions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE TABLE [MedicineBatches] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [MedicineId] uniqueidentifier NOT NULL,
        [SupplierId] uniqueidentifier NULL,
        [BatchNumber] nvarchar(60) NOT NULL,
        [ManufacturedDate] date NULL,
        [ExpiryDate] date NOT NULL,
        [ReceivedAtUtc] datetime2 NOT NULL,
        [InitialQuantity] int NOT NULL,
        [AvailableQuantity] int NOT NULL,
        [PurchasePrice] decimal(18,2) NOT NULL,
        [SellingPrice] decimal(18,2) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_MedicineBatches] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MedicineBatches_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MedicineBatches_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MedicineBatches_Medicines_MedicineId] FOREIGN KEY ([MedicineId]) REFERENCES [Medicines] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MedicineBatches_Suppliers_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [Suppliers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE TABLE [PurchaseOrders] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [SupplierId] uniqueidentifier NOT NULL,
        [StockRequisitionId] uniqueidentifier NULL,
        [OrderNumber] nvarchar(64) NOT NULL,
        [Status] int NOT NULL,
        [OrderDateUtc] datetime2 NOT NULL,
        [ExpectedDeliveryDate] date NULL,
        [TotalAmount] decimal(18,2) NOT NULL,
        [ApprovedAtUtc] datetime2 NULL,
        [ApprovedBy] nvarchar(128) NULL,
        [Notes] nvarchar(1000) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_PurchaseOrders] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PurchaseOrders_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PurchaseOrders_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PurchaseOrders_Suppliers_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [Suppliers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE TABLE [PharmacySaleItems] (
        [Id] uniqueidentifier NOT NULL,
        [PharmacySaleId] uniqueidentifier NOT NULL,
        [MedicineId] uniqueidentifier NOT NULL,
        [MedicineBatchId] uniqueidentifier NOT NULL,
        [PrescriptionItemId] uniqueidentifier NULL,
        [MedicineName] nvarchar(200) NOT NULL,
        [BatchNumber] nvarchar(60) NOT NULL,
        [ExpiryDate] date NOT NULL,
        [Quantity] int NOT NULL,
        [ReturnedQuantity] int NOT NULL,
        [UnitPrice] decimal(18,2) NOT NULL,
        [LineTotal] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_PharmacySaleItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PharmacySaleItems_MedicineBatches_MedicineBatchId] FOREIGN KEY ([MedicineBatchId]) REFERENCES [MedicineBatches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PharmacySaleItems_Medicines_MedicineId] FOREIGN KEY ([MedicineId]) REFERENCES [Medicines] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PharmacySaleItems_PharmacySales_PharmacySaleId] FOREIGN KEY ([PharmacySaleId]) REFERENCES [PharmacySales] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE TABLE [PharmacyStockLedgers] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [MedicineId] uniqueidentifier NOT NULL,
        [MedicineBatchId] uniqueidentifier NOT NULL,
        [MovementType] int NOT NULL,
        [QuantityDelta] int NOT NULL,
        [BalanceAfter] int NOT NULL,
        [ReferenceNumber] nvarchar(80) NULL,
        [Notes] nvarchar(500) NULL,
        [OccurredAtUtc] datetime2 NOT NULL,
        [PerformedBy] nvarchar(128) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_PharmacyStockLedgers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PharmacyStockLedgers_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PharmacyStockLedgers_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PharmacyStockLedgers_MedicineBatches_MedicineBatchId] FOREIGN KEY ([MedicineBatchId]) REFERENCES [MedicineBatches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PharmacyStockLedgers_Medicines_MedicineId] FOREIGN KEY ([MedicineId]) REFERENCES [Medicines] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE TABLE [GoodsReceiptNotes] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [PurchaseOrderId] uniqueidentifier NOT NULL,
        [SupplierId] uniqueidentifier NOT NULL,
        [GrnNumber] nvarchar(64) NOT NULL,
        [SupplierInvoiceNumber] nvarchar(80) NULL,
        [ReceivedAtUtc] datetime2 NOT NULL,
        [ReceivedBy] nvarchar(128) NULL,
        [Notes] nvarchar(1000) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_GoodsReceiptNotes] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_GoodsReceiptNotes_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_GoodsReceiptNotes_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_GoodsReceiptNotes_PurchaseOrders_PurchaseOrderId] FOREIGN KEY ([PurchaseOrderId]) REFERENCES [PurchaseOrders] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_GoodsReceiptNotes_Suppliers_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [Suppliers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE TABLE [PurchaseOrderItems] (
        [Id] uniqueidentifier NOT NULL,
        [PurchaseOrderId] uniqueidentifier NOT NULL,
        [InventoryItemId] uniqueidentifier NOT NULL,
        [OrderedQuantity] int NOT NULL,
        [ReceivedQuantity] int NOT NULL,
        [UnitCost] decimal(18,2) NOT NULL,
        [LineTotal] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_PurchaseOrderItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PurchaseOrderItems_InventoryItems_InventoryItemId] FOREIGN KEY ([InventoryItemId]) REFERENCES [InventoryItems] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PurchaseOrderItems_PurchaseOrders_PurchaseOrderId] FOREIGN KEY ([PurchaseOrderId]) REFERENCES [PurchaseOrders] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE TABLE [PharmacyReturnItems] (
        [Id] uniqueidentifier NOT NULL,
        [PharmacyReturnId] uniqueidentifier NOT NULL,
        [PharmacySaleItemId] uniqueidentifier NOT NULL,
        [MedicineId] uniqueidentifier NOT NULL,
        [MedicineBatchId] uniqueidentifier NOT NULL,
        [QuantityReturned] int NOT NULL,
        [RefundAmount] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_PharmacyReturnItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PharmacyReturnItems_PharmacyReturns_PharmacyReturnId] FOREIGN KEY ([PharmacyReturnId]) REFERENCES [PharmacyReturns] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PharmacyReturnItems_PharmacySaleItems_PharmacySaleItemId] FOREIGN KEY ([PharmacySaleItemId]) REFERENCES [PharmacySaleItems] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE TABLE [GoodsReceiptItems] (
        [Id] uniqueidentifier NOT NULL,
        [GoodsReceiptNoteId] uniqueidentifier NOT NULL,
        [PurchaseOrderItemId] uniqueidentifier NOT NULL,
        [InventoryItemId] uniqueidentifier NOT NULL,
        [ReceivedQuantity] int NOT NULL,
        [UnitCost] decimal(18,2) NOT NULL,
        [LotNumber] nvarchar(80) NULL,
        [ExpiryDate] date NULL,
        CONSTRAINT [PK_GoodsReceiptItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_GoodsReceiptItems_GoodsReceiptNotes_GoodsReceiptNoteId] FOREIGN KEY ([GoodsReceiptNoteId]) REFERENCES [GoodsReceiptNotes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_GoodsReceiptItems_InventoryItems_InventoryItemId] FOREIGN KEY ([InventoryItemId]) REFERENCES [InventoryItems] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_GoodsReceiptItems_PurchaseOrderItems_PurchaseOrderItemId] FOREIGN KEY ([PurchaseOrderItemId]) REFERENCES [PurchaseOrderItems] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_GoodsReceiptItems_GoodsReceiptNoteId] ON [GoodsReceiptItems] ([GoodsReceiptNoteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_GoodsReceiptItems_InventoryItemId] ON [GoodsReceiptItems] ([InventoryItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_GoodsReceiptItems_PurchaseOrderItemId] ON [GoodsReceiptItems] ([PurchaseOrderItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_GoodsReceiptNotes_BranchId] ON [GoodsReceiptNotes] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_GoodsReceiptNotes_HospitalId_GrnNumber] ON [GoodsReceiptNotes] ([HospitalId], [GrnNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_GoodsReceiptNotes_PurchaseOrderId] ON [GoodsReceiptNotes] ([PurchaseOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_GoodsReceiptNotes_SupplierId] ON [GoodsReceiptNotes] ([SupplierId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_InventoryItems_HospitalId_Code] ON [InventoryItems] ([HospitalId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_InventoryStockBalances_BranchId] ON [InventoryStockBalances] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_InventoryStockBalances_HospitalId_BranchId_InventoryItemId] ON [InventoryStockBalances] ([HospitalId], [BranchId], [InventoryItemId]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_InventoryStockBalances_InventoryItemId] ON [InventoryStockBalances] ([InventoryItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_MedicineBatches_BranchId_MedicineId_BatchNumber] ON [MedicineBatches] ([BranchId], [MedicineId], [BatchNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_MedicineBatches_HospitalId_BranchId_MedicineId_ExpiryDate_AvailableQuantity] ON [MedicineBatches] ([HospitalId], [BranchId], [MedicineId], [ExpiryDate], [AvailableQuantity]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_MedicineBatches_MedicineId] ON [MedicineBatches] ([MedicineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_MedicineBatches_SupplierId] ON [MedicineBatches] ([SupplierId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Medicines_HospitalId_Code] ON [Medicines] ([HospitalId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_PharmacyReturnItems_PharmacyReturnId] ON [PharmacyReturnItems] ([PharmacyReturnId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_PharmacyReturnItems_PharmacySaleItemId] ON [PharmacyReturnItems] ([PharmacySaleItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_PharmacyReturns_BranchId] ON [PharmacyReturns] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_PharmacyReturns_HospitalId_ReturnNumber] ON [PharmacyReturns] ([HospitalId], [ReturnNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_PharmacyReturns_PharmacySaleId] ON [PharmacyReturns] ([PharmacySaleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_PharmacySaleItems_MedicineBatchId] ON [PharmacySaleItems] ([MedicineBatchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_PharmacySaleItems_MedicineId] ON [PharmacySaleItems] ([MedicineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_PharmacySaleItems_PharmacySaleId] ON [PharmacySaleItems] ([PharmacySaleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_PharmacySales_BranchId] ON [PharmacySales] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_PharmacySales_HospitalId_BranchId_DispensedAtUtc] ON [PharmacySales] ([HospitalId], [BranchId], [DispensedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_PharmacySales_HospitalId_SaleNumber] ON [PharmacySales] ([HospitalId], [SaleNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_PharmacySales_PatientId] ON [PharmacySales] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_PharmacySales_PrescriptionId] ON [PharmacySales] ([PrescriptionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_PharmacyStockLedgers_BranchId] ON [PharmacyStockLedgers] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_PharmacyStockLedgers_HospitalId_MedicineId_OccurredAtUtc] ON [PharmacyStockLedgers] ([HospitalId], [MedicineId], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_PharmacyStockLedgers_MedicineBatchId] ON [PharmacyStockLedgers] ([MedicineBatchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_PharmacyStockLedgers_MedicineId] ON [PharmacyStockLedgers] ([MedicineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_PurchaseOrderItems_InventoryItemId] ON [PurchaseOrderItems] ([InventoryItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_PurchaseOrderItems_PurchaseOrderId] ON [PurchaseOrderItems] ([PurchaseOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_PurchaseOrders_BranchId] ON [PurchaseOrders] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_PurchaseOrders_HospitalId_OrderNumber] ON [PurchaseOrders] ([HospitalId], [OrderNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_PurchaseOrders_SupplierId] ON [PurchaseOrders] ([SupplierId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_StockMovementLedgers_BranchId] ON [StockMovementLedgers] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_StockMovementLedgers_DepartmentId] ON [StockMovementLedgers] ([DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_StockMovementLedgers_HospitalId_InventoryItemId_OccurredAtUtc] ON [StockMovementLedgers] ([HospitalId], [InventoryItemId], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_StockMovementLedgers_InventoryItemId] ON [StockMovementLedgers] ([InventoryItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_StockRequisitionItems_InventoryItemId] ON [StockRequisitionItems] ([InventoryItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_StockRequisitionItems_StockRequisitionId] ON [StockRequisitionItems] ([StockRequisitionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_StockRequisitions_BranchId] ON [StockRequisitions] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    CREATE INDEX [IX_StockRequisitions_DepartmentId] ON [StockRequisitions] ([DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_StockRequisitions_HospitalId_RequisitionNumber] ON [StockRequisitions] ([HospitalId], [RequisitionNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Suppliers_HospitalId_Code] ON [Suppliers] ([HospitalId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212055544_Phase7_PharmacyAndInventory'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212055544_Phase7_PharmacyAndInventory', N'10.0.16');
END;

COMMIT;
GO


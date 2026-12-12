BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE TABLE [Accounts] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(40) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [AccountType] int NOT NULL,
        [ParentAccountId] uniqueidentifier NULL,
        [IsSystemAccount] bit NOT NULL,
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
        CONSTRAINT [PK_Accounts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Accounts_Accounts_ParentAccountId] FOREIGN KEY ([ParentAccountId]) REFERENCES [Accounts] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Accounts_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE TABLE [InsuranceProviders] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(40) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [ProviderType] nvarchar(80) NOT NULL,
        [ContactPerson] nvarchar(150) NULL,
        [Phone] nvarchar(40) NULL,
        [Email] nvarchar(200) NULL,
        [PolicyTerms] nvarchar(500) NULL,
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
        CONSTRAINT [PK_InsuranceProviders] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_InsuranceProviders_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE TABLE [JournalEntries] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NULL,
        [JournalNumber] nvarchar(64) NOT NULL,
        [EntryDateUtc] datetime2 NOT NULL,
        [ReferenceType] nvarchar(60) NULL,
        [ReferenceId] uniqueidentifier NULL,
        [ReferenceNumber] nvarchar(64) NULL,
        [Description] nvarchar(500) NOT NULL,
        [Status] int NOT NULL,
        [TotalDebit] decimal(18,2) NOT NULL,
        [TotalCredit] decimal(18,2) NOT NULL,
        [PostedAtUtc] datetime2 NULL,
        [PostedBy] nvarchar(128) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_JournalEntries] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_JournalEntries_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_JournalEntries_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE TABLE [PatientDeposits] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [AdmissionId] uniqueidentifier NULL,
        [DepositNumber] nvarchar(64) NOT NULL,
        [InitialAmount] decimal(18,2) NOT NULL,
        [RemainingBalance] decimal(18,2) NOT NULL,
        [PaymentMethod] int NOT NULL,
        [ReferenceNumber] nvarchar(128) NULL,
        [ReceivedAtUtc] datetime2 NOT NULL,
        [ReceivedBy] nvarchar(128) NULL,
        [Notes] nvarchar(500) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_PatientDeposits] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PatientDeposits_Admissions_AdmissionId] FOREIGN KEY ([AdmissionId]) REFERENCES [Admissions] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PatientDeposits_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PatientDeposits_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PatientDeposits_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE TABLE [TaxConfigurations] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(40) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [RatePercentage] decimal(6,3) NOT NULL,
        [AppliesToCategory] int NULL,
        [IsDefault] bit NOT NULL,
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
        CONSTRAINT [PK_TaxConfigurations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TaxConfigurations_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE TABLE [PatientInsurancePolicies] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [InsuranceProviderId] uniqueidentifier NOT NULL,
        [PolicyNumber] nvarchar(80) NOT NULL,
        [GroupNumber] nvarchar(80) NULL,
        [MemberId] nvarchar(80) NULL,
        [CoverageLimit] decimal(18,2) NOT NULL,
        [CopayPercentage] decimal(5,2) NOT NULL,
        [ValidFrom] date NOT NULL,
        [ValidTo] date NOT NULL,
        [IsVerified] bit NOT NULL,
        [VerifiedAtUtc] datetime2 NULL,
        [VerifiedBy] nvarchar(128) NULL,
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
        CONSTRAINT [PK_PatientInsurancePolicies] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PatientInsurancePolicies_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PatientInsurancePolicies_InsuranceProviders_InsuranceProviderId] FOREIGN KEY ([InsuranceProviderId]) REFERENCES [InsuranceProviders] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PatientInsurancePolicies_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE TABLE [JournalEntryLines] (
        [Id] uniqueidentifier NOT NULL,
        [JournalEntryId] uniqueidentifier NOT NULL,
        [AccountId] uniqueidentifier NOT NULL,
        [DebitAmount] decimal(18,2) NOT NULL,
        [CreditAmount] decimal(18,2) NOT NULL,
        [Description] nvarchar(300) NULL,
        CONSTRAINT [PK_JournalEntryLines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_JournalEntryLines_Accounts_AccountId] FOREIGN KEY ([AccountId]) REFERENCES [Accounts] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_JournalEntryLines_JournalEntries_JournalEntryId] FOREIGN KEY ([JournalEntryId]) REFERENCES [JournalEntries] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE TABLE [BillingPackages] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(40) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Category] int NOT NULL,
        [PackagePrice] decimal(18,2) NOT NULL,
        [TaxConfigurationId] uniqueidentifier NULL,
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
        CONSTRAINT [PK_BillingPackages] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BillingPackages_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BillingPackages_TaxConfigurations_TaxConfigurationId] FOREIGN KEY ([TaxConfigurationId]) REFERENCES [TaxConfigurations] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE TABLE [BillingPackageItems] (
        [Id] uniqueidentifier NOT NULL,
        [BillingPackageId] uniqueidentifier NOT NULL,
        [ServiceCode] nvarchar(40) NOT NULL,
        [Description] nvarchar(250) NOT NULL,
        [DefaultQuantity] int NOT NULL,
        [AllocatedAmount] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_BillingPackageItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BillingPackageItems_BillingPackages_BillingPackageId] FOREIGN KEY ([BillingPackageId]) REFERENCES [BillingPackages] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE TABLE [Invoices] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [InvoiceNumber] nvarchar(64) NOT NULL,
        [Category] int NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [OpdRegistrationId] uniqueidentifier NULL,
        [AdmissionId] uniqueidentifier NULL,
        [PharmacySaleId] uniqueidentifier NULL,
        [LabOrderId] uniqueidentifier NULL,
        [RadiologyOrderId] uniqueidentifier NULL,
        [BillingPackageId] uniqueidentifier NULL,
        [Status] int NOT NULL,
        [InvoiceDateUtc] datetime2 NOT NULL,
        [DueDateUtc] datetime2 NULL,
        [SubTotal] decimal(18,2) NOT NULL,
        [DiscountAmount] decimal(18,2) NOT NULL,
        [TaxAmount] decimal(18,2) NOT NULL,
        [TotalAmount] decimal(18,2) NOT NULL,
        [PaidAmount] decimal(18,2) NOT NULL,
        [RefundedAmount] decimal(18,2) NOT NULL,
        [BalanceDue] decimal(18,2) NOT NULL,
        [ApprovedAtUtc] datetime2 NULL,
        [ApprovedBy] nvarchar(128) NULL,
        [DiscountApprovedBy] nvarchar(128) NULL,
        [CancelledAtUtc] datetime2 NULL,
        [CancellationReason] nvarchar(500) NULL,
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
        CONSTRAINT [PK_Invoices] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Invoices_Admissions_AdmissionId] FOREIGN KEY ([AdmissionId]) REFERENCES [Admissions] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Invoices_BillingPackages_BillingPackageId] FOREIGN KEY ([BillingPackageId]) REFERENCES [BillingPackages] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Invoices_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Invoices_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Invoices_LabOrders_LabOrderId] FOREIGN KEY ([LabOrderId]) REFERENCES [LabOrders] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Invoices_OpdRegistrations_OpdRegistrationId] FOREIGN KEY ([OpdRegistrationId]) REFERENCES [OpdRegistrations] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Invoices_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Invoices_PharmacySales_PharmacySaleId] FOREIGN KEY ([PharmacySaleId]) REFERENCES [PharmacySales] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Invoices_RadiologyOrders_RadiologyOrderId] FOREIGN KEY ([RadiologyOrderId]) REFERENCES [RadiologyOrders] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE TABLE [InsuranceClaims] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [ClaimNumber] nvarchar(64) NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [PatientInsurancePolicyId] uniqueidentifier NOT NULL,
        [InvoiceId] uniqueidentifier NULL,
        [AdmissionId] uniqueidentifier NULL,
        [Status] int NOT NULL,
        [RequestedAmount] decimal(18,2) NOT NULL,
        [ApprovedAmount] decimal(18,2) NOT NULL,
        [SettledAmount] decimal(18,2) NOT NULL,
        [PreAuthCode] nvarchar(80) NULL,
        [QueryNotes] nvarchar(500) NULL,
        [DenialReason] nvarchar(500) NULL,
        [SubmittedAtUtc] datetime2 NOT NULL,
        [ApprovedAtUtc] datetime2 NULL,
        [ApprovedBy] nvarchar(128) NULL,
        [SettledAtUtc] datetime2 NULL,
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
        CONSTRAINT [PK_InsuranceClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_InsuranceClaims_Admissions_AdmissionId] FOREIGN KEY ([AdmissionId]) REFERENCES [Admissions] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_InsuranceClaims_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_InsuranceClaims_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_InsuranceClaims_Invoices_InvoiceId] FOREIGN KEY ([InvoiceId]) REFERENCES [Invoices] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_InsuranceClaims_PatientInsurancePolicies_PatientInsurancePolicyId] FOREIGN KEY ([PatientInsurancePolicyId]) REFERENCES [PatientInsurancePolicies] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_InsuranceClaims_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE TABLE [InvoiceItems] (
        [Id] uniqueidentifier NOT NULL,
        [InvoiceId] uniqueidentifier NOT NULL,
        [ServiceType] nvarchar(60) NOT NULL,
        [ReferenceEntityId] uniqueidentifier NULL,
        [ServiceCode] nvarchar(64) NOT NULL,
        [Description] nvarchar(250) NOT NULL,
        [Quantity] decimal(18,2) NOT NULL,
        [UnitPrice] decimal(18,2) NOT NULL,
        [TaxRatePercentage] decimal(6,3) NOT NULL,
        [TaxAmount] decimal(18,2) NOT NULL,
        [DiscountAmount] decimal(18,2) NOT NULL,
        [LineTotal] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_InvoiceItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_InvoiceItems_Invoices_InvoiceId] FOREIGN KEY ([InvoiceId]) REFERENCES [Invoices] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE TABLE [PaymentTransactions] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [InvoiceId] uniqueidentifier NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [PatientDepositId] uniqueidentifier NULL,
        [ReceiptNumber] nvarchar(64) NOT NULL,
        [TransactionType] int NOT NULL,
        [PaymentMethod] int NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [TransactionDateUtc] datetime2 NOT NULL,
        [ReferenceNumber] nvarchar(128) NULL,
        [Notes] nvarchar(500) NULL,
        [ProcessedBy] nvarchar(128) NULL,
        [ApprovedBy] nvarchar(128) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_PaymentTransactions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PaymentTransactions_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PaymentTransactions_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PaymentTransactions_Invoices_InvoiceId] FOREIGN KEY ([InvoiceId]) REFERENCES [Invoices] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PaymentTransactions_PatientDeposits_PatientDepositId] FOREIGN KEY ([PatientDepositId]) REFERENCES [PatientDeposits] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PaymentTransactions_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Accounts_HospitalId_Code] ON [Accounts] ([HospitalId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_Accounts_ParentAccountId] ON [Accounts] ([ParentAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_BillingPackageItems_BillingPackageId] ON [BillingPackageItems] ([BillingPackageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_BillingPackages_HospitalId_Code] ON [BillingPackages] ([HospitalId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_BillingPackages_TaxConfigurationId] ON [BillingPackages] ([TaxConfigurationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_InsuranceClaims_AdmissionId] ON [InsuranceClaims] ([AdmissionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_InsuranceClaims_BranchId] ON [InsuranceClaims] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_InsuranceClaims_HospitalId_BranchId_Status_SubmittedAtUtc] ON [InsuranceClaims] ([HospitalId], [BranchId], [Status], [SubmittedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_InsuranceClaims_HospitalId_ClaimNumber] ON [InsuranceClaims] ([HospitalId], [ClaimNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_InsuranceClaims_InvoiceId] ON [InsuranceClaims] ([InvoiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_InsuranceClaims_PatientId] ON [InsuranceClaims] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_InsuranceClaims_PatientInsurancePolicyId] ON [InsuranceClaims] ([PatientInsurancePolicyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_InsuranceProviders_HospitalId_Code] ON [InsuranceProviders] ([HospitalId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_InvoiceItems_InvoiceId] ON [InvoiceItems] ([InvoiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_Invoices_AdmissionId] ON [Invoices] ([AdmissionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_Invoices_BillingPackageId] ON [Invoices] ([BillingPackageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_Invoices_BranchId] ON [Invoices] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_Invoices_HospitalId_BranchId_PatientId_Status_InvoiceDateUtc] ON [Invoices] ([HospitalId], [BranchId], [PatientId], [Status], [InvoiceDateUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Invoices_HospitalId_InvoiceNumber] ON [Invoices] ([HospitalId], [InvoiceNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_Invoices_LabOrderId] ON [Invoices] ([LabOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_Invoices_OpdRegistrationId] ON [Invoices] ([OpdRegistrationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_Invoices_PatientId] ON [Invoices] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_Invoices_PharmacySaleId] ON [Invoices] ([PharmacySaleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_Invoices_RadiologyOrderId] ON [Invoices] ([RadiologyOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_JournalEntries_BranchId] ON [JournalEntries] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_JournalEntries_HospitalId_EntryDateUtc_ReferenceType] ON [JournalEntries] ([HospitalId], [EntryDateUtc], [ReferenceType]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_JournalEntries_HospitalId_JournalNumber] ON [JournalEntries] ([HospitalId], [JournalNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_JournalEntryLines_AccountId] ON [JournalEntryLines] ([AccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_JournalEntryLines_JournalEntryId] ON [JournalEntryLines] ([JournalEntryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_PatientDeposits_AdmissionId] ON [PatientDeposits] ([AdmissionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_PatientDeposits_BranchId] ON [PatientDeposits] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_PatientDeposits_HospitalId_DepositNumber] ON [PatientDeposits] ([HospitalId], [DepositNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_PatientDeposits_HospitalId_PatientId_RemainingBalance] ON [PatientDeposits] ([HospitalId], [PatientId], [RemainingBalance]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_PatientDeposits_PatientId] ON [PatientDeposits] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_PatientInsurancePolicies_HospitalId_PatientId_PolicyNumber] ON [PatientInsurancePolicies] ([HospitalId], [PatientId], [PolicyNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_PatientInsurancePolicies_InsuranceProviderId] ON [PatientInsurancePolicies] ([InsuranceProviderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_PatientInsurancePolicies_PatientId] ON [PatientInsurancePolicies] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_PaymentTransactions_BranchId] ON [PaymentTransactions] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_PaymentTransactions_HospitalId_InvoiceId_TransactionDateUtc] ON [PaymentTransactions] ([HospitalId], [InvoiceId], [TransactionDateUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_PaymentTransactions_HospitalId_ReceiptNumber] ON [PaymentTransactions] ([HospitalId], [ReceiptNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_PaymentTransactions_InvoiceId] ON [PaymentTransactions] ([InvoiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_PaymentTransactions_PatientDepositId] ON [PaymentTransactions] ([PatientDepositId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    CREATE INDEX [IX_PaymentTransactions_PatientId] ON [PaymentTransactions] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_TaxConfigurations_HospitalId_Code] ON [TaxConfigurations] ([HospitalId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212063731_Phase8_BillingInsuranceAndAccounts'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212063731_Phase8_BillingInsuranceAndAccounts', N'10.0.16');
END;

COMMIT;
GO


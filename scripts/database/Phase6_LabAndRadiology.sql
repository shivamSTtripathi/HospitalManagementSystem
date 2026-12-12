BEGIN TRANSACTION;
CREATE TABLE [LabOrders] (
    [Id] uniqueidentifier NOT NULL,
    [BranchId] uniqueidentifier NOT NULL,
    [DepartmentId] uniqueidentifier NOT NULL,
    [PatientId] uniqueidentifier NOT NULL,
    [DoctorId] uniqueidentifier NOT NULL,
    [ConsultationId] uniqueidentifier NULL,
    [AdmissionId] uniqueidentifier NULL,
    [EmergencyCaseId] uniqueidentifier NULL,
    [OrderNumber] nvarchar(64) NOT NULL,
    [Priority] int NOT NULL,
    [ClinicalNotes] nvarchar(1000) NULL,
    [Status] int NOT NULL,
    [OrderedAtUtc] datetime2 NOT NULL,
    [CollectedAtUtc] datetime2 NULL,
    [VerifiedAtUtc] datetime2 NULL,
    [ApprovedAtUtc] datetime2 NULL,
    [ApprovedBy] nvarchar(128) NULL,
    [CancellationReason] nvarchar(500) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedBy] nvarchar(128) NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedBy] nvarchar(128) NULL,
    [IsDeleted] bit NOT NULL,
    [DeletedAtUtc] datetime2 NULL,
    [DeletedBy] nvarchar(128) NULL,
    [RowVersion] rowversion NOT NULL,
    [HospitalId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_LabOrders] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_LabOrders_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_LabOrders_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_LabOrders_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_LabOrders_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_LabOrders_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [LabTestMasters] (
    [Id] uniqueidentifier NOT NULL,
    [Code] nvarchar(40) NOT NULL,
    [Name] nvarchar(200) NOT NULL,
    [Category] nvarchar(80) NOT NULL,
    [SampleType] nvarchar(80) NOT NULL,
    [ContainerType] nvarchar(80) NULL,
    [Methodology] nvarchar(150) NULL,
    [Price] decimal(18,2) NOT NULL,
    [TurnaroundHours] int NOT NULL,
    [Unit] nvarchar(40) NULL,
    [NormalRangeLow] decimal(12,3) NULL,
    [NormalRangeHigh] decimal(12,3) NULL,
    [CriticalLow] decimal(12,3) NULL,
    [CriticalHigh] decimal(12,3) NULL,
    [ReferenceRangeText] nvarchar(500) NULL,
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
    CONSTRAINT [PK_LabTestMasters] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_LabTestMasters_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [LabTestProfiles] (
    [Id] uniqueidentifier NOT NULL,
    [ProfileCode] nvarchar(40) NOT NULL,
    [Name] nvarchar(200) NOT NULL,
    [Category] nvarchar(80) NOT NULL,
    [Price] decimal(18,2) NOT NULL,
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
    CONSTRAINT [PK_LabTestProfiles] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_LabTestProfiles_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [RadiologyServiceMasters] (
    [Id] uniqueidentifier NOT NULL,
    [Code] nvarchar(40) NOT NULL,
    [Name] nvarchar(200) NOT NULL,
    [Modality] nvarchar(80) NOT NULL,
    [BodyPart] nvarchar(100) NULL,
    [Price] decimal(18,2) NOT NULL,
    [ContrastRequired] bit NOT NULL,
    [PreparationInstructions] nvarchar(1000) NULL,
    [EstimatedMinutes] int NOT NULL,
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
    CONSTRAINT [PK_RadiologyServiceMasters] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_RadiologyServiceMasters_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [LabOrderItems] (
    [Id] uniqueidentifier NOT NULL,
    [LabOrderId] uniqueidentifier NOT NULL,
    [LabTestMasterId] uniqueidentifier NOT NULL,
    [TestCode] nvarchar(40) NOT NULL,
    [TestName] nvarchar(200) NOT NULL,
    [SampleType] nvarchar(80) NOT NULL,
    [Barcode] nvarchar(64) NULL,
    [UnitPrice] decimal(18,2) NOT NULL,
    [Unit] nvarchar(40) NULL,
    [NormalRangeLow] decimal(12,3) NULL,
    [NormalRangeHigh] decimal(12,3) NULL,
    [CriticalLow] decimal(12,3) NULL,
    [CriticalHigh] decimal(12,3) NULL,
    [ReferenceRangeText] nvarchar(500) NULL,
    [SampleStatus] int NOT NULL,
    [SampleCollectedAtUtc] datetime2 NULL,
    [SampleCollectedBy] nvarchar(128) NULL,
    [RejectionReason] nvarchar(500) NULL,
    [NumericResult] decimal(12,3) NULL,
    [ResultValue] nvarchar(500) NULL,
    [AbnormalFlag] int NOT NULL,
    [Remarks] nvarchar(1000) NULL,
    [ResultStatus] int NOT NULL,
    [ProcessedAtUtc] datetime2 NULL,
    [ProcessedBy] nvarchar(128) NULL,
    [IsVerified] bit NOT NULL,
    [VerifiedAtUtc] datetime2 NULL,
    [VerifiedBy] nvarchar(128) NULL,
    [IsApproved] bit NOT NULL,
    [ApprovedAtUtc] datetime2 NULL,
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
    CONSTRAINT [PK_LabOrderItems] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_LabOrderItems_LabOrders_LabOrderId] FOREIGN KEY ([LabOrderId]) REFERENCES [LabOrders] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_LabOrderItems_LabTestMasters_LabTestMasterId] FOREIGN KEY ([LabTestMasterId]) REFERENCES [LabTestMasters] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [LabTestProfileItems] (
    [Id] uniqueidentifier NOT NULL,
    [LabTestProfileId] uniqueidentifier NOT NULL,
    [LabTestMasterId] uniqueidentifier NOT NULL,
    [DisplayOrder] int NOT NULL,
    CONSTRAINT [PK_LabTestProfileItems] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_LabTestProfileItems_LabTestMasters_LabTestMasterId] FOREIGN KEY ([LabTestMasterId]) REFERENCES [LabTestMasters] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_LabTestProfileItems_LabTestProfiles_LabTestProfileId] FOREIGN KEY ([LabTestProfileId]) REFERENCES [LabTestProfiles] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [RadiologyOrders] (
    [Id] uniqueidentifier NOT NULL,
    [BranchId] uniqueidentifier NOT NULL,
    [DepartmentId] uniqueidentifier NOT NULL,
    [PatientId] uniqueidentifier NOT NULL,
    [DoctorId] uniqueidentifier NOT NULL,
    [RadiologyServiceMasterId] uniqueidentifier NOT NULL,
    [ConsultationId] uniqueidentifier NULL,
    [AdmissionId] uniqueidentifier NULL,
    [EmergencyCaseId] uniqueidentifier NULL,
    [OrderNumber] nvarchar(64) NOT NULL,
    [AccessionNumber] nvarchar(64) NOT NULL,
    [Modality] nvarchar(80) NOT NULL,
    [ProcedureName] nvarchar(200) NOT NULL,
    [Price] decimal(18,2) NOT NULL,
    [Priority] int NOT NULL,
    [ClinicalIndication] nvarchar(1000) NULL,
    [Status] int NOT NULL,
    [OrderedAtUtc] datetime2 NOT NULL,
    [ScheduledAtUtc] datetime2 NULL,
    [ScheduledBy] nvarchar(128) NULL,
    [PerformingTechnicianUserId] uniqueidentifier NULL,
    [AssignedRadiologistUserId] uniqueidentifier NULL,
    [StudyInstanceUid] nvarchar(128) NULL,
    [PacsStudyUrl] nvarchar(500) NULL,
    [AcquiredAtUtc] datetime2 NULL,
    [AcquiredBy] nvarchar(128) NULL,
    [CancellationReason] nvarchar(500) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedBy] nvarchar(128) NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedBy] nvarchar(128) NULL,
    [IsDeleted] bit NOT NULL,
    [DeletedAtUtc] datetime2 NULL,
    [DeletedBy] nvarchar(128) NULL,
    [RowVersion] rowversion NOT NULL,
    [HospitalId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_RadiologyOrders] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_RadiologyOrders_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RadiologyOrders_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RadiologyOrders_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RadiologyOrders_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RadiologyOrders_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RadiologyOrders_RadiologyServiceMasters_RadiologyServiceMasterId] FOREIGN KEY ([RadiologyServiceMasterId]) REFERENCES [RadiologyServiceMasters] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [LabCriticalAlerts] (
    [Id] uniqueidentifier NOT NULL,
    [LabOrderId] uniqueidentifier NOT NULL,
    [LabOrderItemId] uniqueidentifier NOT NULL,
    [PatientId] uniqueidentifier NOT NULL,
    [TestName] nvarchar(200) NOT NULL,
    [CriticalValue] nvarchar(200) NOT NULL,
    [ReferenceSummary] nvarchar(500) NULL,
    [Severity] int NOT NULL,
    [TriggeredAtUtc] datetime2 NOT NULL,
    [IsAcknowledged] bit NOT NULL,
    [AcknowledgedAtUtc] datetime2 NULL,
    [AcknowledgedBy] nvarchar(128) NULL,
    [AcknowledgmentNotes] nvarchar(1000) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedBy] nvarchar(128) NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedBy] nvarchar(128) NULL,
    [IsDeleted] bit NOT NULL,
    [DeletedAtUtc] datetime2 NULL,
    [DeletedBy] nvarchar(128) NULL,
    [RowVersion] rowversion NOT NULL,
    [HospitalId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_LabCriticalAlerts] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_LabCriticalAlerts_LabOrderItems_LabOrderItemId] FOREIGN KEY ([LabOrderItemId]) REFERENCES [LabOrderItems] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_LabCriticalAlerts_LabOrders_LabOrderId] FOREIGN KEY ([LabOrderId]) REFERENCES [LabOrders] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_LabCriticalAlerts_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [RadiologyReports] (
    [Id] uniqueidentifier NOT NULL,
    [RadiologyOrderId] uniqueidentifier NOT NULL,
    [ReportNumber] nvarchar(64) NOT NULL,
    [Technique] nvarchar(500) NULL,
    [Findings] nvarchar(4000) NOT NULL,
    [Impression] nvarchar(2000) NOT NULL,
    [Recommendations] nvarchar(2000) NULL,
    [CriticalFindingFlag] bit NOT NULL,
    [Status] int NOT NULL,
    [VersionNumber] int NOT NULL,
    [DraftedAtUtc] datetime2 NULL,
    [DraftedBy] nvarchar(128) NULL,
    [VerifiedAtUtc] datetime2 NULL,
    [VerifiedBy] nvarchar(128) NULL,
    [ApprovedAtUtc] datetime2 NULL,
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
    CONSTRAINT [PK_RadiologyReports] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_RadiologyReports_RadiologyOrders_RadiologyOrderId] FOREIGN KEY ([RadiologyOrderId]) REFERENCES [RadiologyOrders] ([Id]) ON DELETE NO ACTION
);

CREATE INDEX [IX_LabCriticalAlerts_HospitalId_IsAcknowledged_TriggeredAtUtc] ON [LabCriticalAlerts] ([HospitalId], [IsAcknowledged], [TriggeredAtUtc]);

CREATE INDEX [IX_LabCriticalAlerts_LabOrderId] ON [LabCriticalAlerts] ([LabOrderId]);

CREATE INDEX [IX_LabCriticalAlerts_LabOrderItemId] ON [LabCriticalAlerts] ([LabOrderItemId]);

CREATE INDEX [IX_LabCriticalAlerts_PatientId] ON [LabCriticalAlerts] ([PatientId]);

CREATE UNIQUE INDEX [IX_LabOrderItems_HospitalId_Barcode] ON [LabOrderItems] ([HospitalId], [Barcode]) WHERE [IsDeleted] = 0 AND [Barcode] IS NOT NULL;

CREATE INDEX [IX_LabOrderItems_LabOrderId_SampleStatus_ResultStatus] ON [LabOrderItems] ([LabOrderId], [SampleStatus], [ResultStatus]);

CREATE INDEX [IX_LabOrderItems_LabTestMasterId] ON [LabOrderItems] ([LabTestMasterId]);

CREATE INDEX [IX_LabOrders_BranchId] ON [LabOrders] ([BranchId]);

CREATE INDEX [IX_LabOrders_DepartmentId] ON [LabOrders] ([DepartmentId]);

CREATE INDEX [IX_LabOrders_DoctorId] ON [LabOrders] ([DoctorId]);

CREATE INDEX [IX_LabOrders_HospitalId_BranchId_Status_Priority] ON [LabOrders] ([HospitalId], [BranchId], [Status], [Priority]);

CREATE UNIQUE INDEX [IX_LabOrders_HospitalId_OrderNumber] ON [LabOrders] ([HospitalId], [OrderNumber]) WHERE [IsDeleted] = 0;

CREATE INDEX [IX_LabOrders_HospitalId_PatientId_OrderedAtUtc] ON [LabOrders] ([HospitalId], [PatientId], [OrderedAtUtc]);

CREATE INDEX [IX_LabOrders_PatientId] ON [LabOrders] ([PatientId]);

CREATE INDEX [IX_LabTestMasters_HospitalId_Category_IsActive] ON [LabTestMasters] ([HospitalId], [Category], [IsActive]);

CREATE UNIQUE INDEX [IX_LabTestMasters_HospitalId_Code] ON [LabTestMasters] ([HospitalId], [Code]) WHERE [IsDeleted] = 0;

CREATE INDEX [IX_LabTestProfileItems_LabTestMasterId] ON [LabTestProfileItems] ([LabTestMasterId]);

CREATE UNIQUE INDEX [IX_LabTestProfileItems_LabTestProfileId_LabTestMasterId] ON [LabTestProfileItems] ([LabTestProfileId], [LabTestMasterId]);

CREATE UNIQUE INDEX [IX_LabTestProfiles_HospitalId_ProfileCode] ON [LabTestProfiles] ([HospitalId], [ProfileCode]) WHERE [IsDeleted] = 0;

CREATE INDEX [IX_RadiologyOrders_BranchId] ON [RadiologyOrders] ([BranchId]);

CREATE INDEX [IX_RadiologyOrders_DepartmentId] ON [RadiologyOrders] ([DepartmentId]);

CREATE INDEX [IX_RadiologyOrders_DoctorId] ON [RadiologyOrders] ([DoctorId]);

CREATE UNIQUE INDEX [IX_RadiologyOrders_HospitalId_AccessionNumber] ON [RadiologyOrders] ([HospitalId], [AccessionNumber]) WHERE [IsDeleted] = 0;

CREATE INDEX [IX_RadiologyOrders_HospitalId_BranchId_Status_Priority] ON [RadiologyOrders] ([HospitalId], [BranchId], [Status], [Priority]);

CREATE UNIQUE INDEX [IX_RadiologyOrders_HospitalId_OrderNumber] ON [RadiologyOrders] ([HospitalId], [OrderNumber]) WHERE [IsDeleted] = 0;

CREATE INDEX [IX_RadiologyOrders_HospitalId_PatientId_OrderedAtUtc] ON [RadiologyOrders] ([HospitalId], [PatientId], [OrderedAtUtc]);

CREATE INDEX [IX_RadiologyOrders_PatientId] ON [RadiologyOrders] ([PatientId]);

CREATE INDEX [IX_RadiologyOrders_RadiologyServiceMasterId] ON [RadiologyOrders] ([RadiologyServiceMasterId]);

CREATE UNIQUE INDEX [IX_RadiologyReports_HospitalId_ReportNumber] ON [RadiologyReports] ([HospitalId], [ReportNumber]) WHERE [IsDeleted] = 0;

CREATE UNIQUE INDEX [IX_RadiologyReports_RadiologyOrderId] ON [RadiologyReports] ([RadiologyOrderId]) WHERE [IsDeleted] = 0;

CREATE UNIQUE INDEX [IX_RadiologyServiceMasters_HospitalId_Code] ON [RadiologyServiceMasters] ([HospitalId], [Code]) WHERE [IsDeleted] = 0;

CREATE INDEX [IX_RadiologyServiceMasters_HospitalId_Modality_IsActive] ON [RadiologyServiceMasters] ([HospitalId], [Modality], [IsActive]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261211053423_Phase6_LabAndRadiology', N'10.0.16');

COMMIT;
GO


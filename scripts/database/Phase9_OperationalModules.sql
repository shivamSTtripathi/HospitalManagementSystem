BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE TABLE [AmbulanceVehicles] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [VehicleNumber] nvarchar(40) NOT NULL,
        [VehicleType] nvarchar(60) NOT NULL,
        [DriverName] nvarchar(120) NULL,
        [DriverPhone] nvarchar(30) NULL,
        [Status] int NOT NULL,
        [OdometerKm] int NOT NULL,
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
        CONSTRAINT [PK_AmbulanceVehicles] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AmbulanceVehicles_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AmbulanceVehicles_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE TABLE [BiomedicalWasteLogs] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [ManifestNumber] nvarchar(64) NOT NULL,
        [WasteCategory] nvarchar(100) NOT NULL,
        [WeightKg] decimal(10,2) NOT NULL,
        [CollectionDateUtc] datetime2 NOT NULL,
        [DisposedByVendor] nvarchar(200) NOT NULL,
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
        CONSTRAINT [PK_BiomedicalWasteLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BiomedicalWasteLogs_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BiomedicalWasteLogs_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE TABLE [BloodDonors] (
        [Id] uniqueidentifier NOT NULL,
        [DonorNumber] nvarchar(64) NOT NULL,
        [FullName] nvarchar(150) NOT NULL,
        [BloodGroup] nvarchar(10) NOT NULL,
        [DateOfBirth] date NOT NULL,
        [Gender] nvarchar(30) NOT NULL,
        [Phone] nvarchar(30) NOT NULL,
        [Email] nvarchar(200) NULL,
        [LastDonationDate] date NULL,
        [IsEligible] bit NOT NULL,
        [EligibilityNotes] nvarchar(500) NULL,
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
        CONSTRAINT [PK_BloodDonors] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BloodDonors_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE TABLE [FacilityEquipments] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [DepartmentId] uniqueidentifier NULL,
        [AssetCode] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Category] nvarchar(80) NOT NULL,
        [SerialNumber] nvarchar(100) NULL,
        [LastServiceDate] date NULL,
        [NextMaintenanceDate] date NULL,
        [Status] int NOT NULL,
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
        CONSTRAINT [PK_FacilityEquipments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FacilityEquipments_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FacilityEquipments_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FacilityEquipments_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE TABLE [OperatingTheatres] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Code] nvarchar(40) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [TheatreType] nvarchar(80) NOT NULL,
        [Status] int NOT NULL,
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
        CONSTRAINT [PK_OperatingTheatres] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OperatingTheatres_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OperatingTheatres_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE TABLE [PatientFeedbacks] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Rating] int NOT NULL,
        [Category] nvarchar(80) NOT NULL,
        [Comments] nvarchar(1000) NOT NULL,
        [SubmittedAtUtc] datetime2 NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_PatientFeedbacks] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PatientFeedbacks_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PatientFeedbacks_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE TABLE [PayrollRuns] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NULL,
        [PayrollNumber] nvarchar(64) NOT NULL,
        [Year] int NOT NULL,
        [Month] int NOT NULL,
        [Status] int NOT NULL,
        [TotalGrossPay] decimal(18,2) NOT NULL,
        [TotalDeductions] decimal(18,2) NOT NULL,
        [TotalNetPay] decimal(18,2) NOT NULL,
        [ProcessedAtUtc] datetime2 NOT NULL,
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
        CONSTRAINT [PK_PayrollRuns] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PayrollRuns_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PayrollRuns_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE TABLE [SalaryStructures] (
        [Id] uniqueidentifier NOT NULL,
        [StaffMemberId] uniqueidentifier NOT NULL,
        [BasicSalary] decimal(18,2) NOT NULL,
        [HraAllowance] decimal(18,2) NOT NULL,
        [MedicalAllowance] decimal(18,2) NOT NULL,
        [OtherAllowances] decimal(18,2) NOT NULL,
        [TaxDeduction] decimal(18,2) NOT NULL,
        [PfDeduction] decimal(18,2) NOT NULL,
        [NetMonthlyPay] decimal(18,2) NOT NULL,
        [EffectiveFrom] date NOT NULL,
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
        CONSTRAINT [PK_SalaryStructures] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SalaryStructures_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SalaryStructures_Staff_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [Staff] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE TABLE [StaffLeaveRequests] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [StaffMemberId] uniqueidentifier NOT NULL,
        [LeaveType] int NOT NULL,
        [StartDate] date NOT NULL,
        [EndDate] date NOT NULL,
        [DaysCount] int NOT NULL,
        [Reason] nvarchar(500) NOT NULL,
        [Status] int NOT NULL,
        [DecidedBy] nvarchar(128) NULL,
        [DecidedAtUtc] datetime2 NULL,
        [DecisionNotes] nvarchar(500) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_StaffLeaveRequests] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StaffLeaveRequests_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StaffLeaveRequests_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StaffLeaveRequests_Staff_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [Staff] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE TABLE [TelemedicineSessions] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [AppointmentId] uniqueidentifier NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [DoctorId] uniqueidentifier NOT NULL,
        [SessionNumber] nvarchar(64) NOT NULL,
        [ScheduledStartUtc] datetime2 NOT NULL,
        [Status] int NOT NULL,
        [VideoProvider] nvarchar(80) NOT NULL,
        [MeetingJoinUrl] nvarchar(400) NOT NULL,
        [PatientConsentRecorded] bit NOT NULL,
        [ClinicalNotes] nvarchar(2000) NULL,
        [StartedAtUtc] datetime2 NULL,
        [EndedAtUtc] datetime2 NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_TelemedicineSessions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TelemedicineSessions_Appointments_AppointmentId] FOREIGN KEY ([AppointmentId]) REFERENCES [Appointments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TelemedicineSessions_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TelemedicineSessions_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TelemedicineSessions_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TelemedicineSessions_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE TABLE [AmbulanceTrips] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [AmbulanceVehicleId] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NULL,
        [TripNumber] nvarchar(64) NOT NULL,
        [PickupLocation] nvarchar(300) NOT NULL,
        [DropLocation] nvarchar(300) NOT NULL,
        [EmergencyContact] nvarchar(100) NULL,
        [RequestedAtUtc] datetime2 NOT NULL,
        [DispatchedAtUtc] datetime2 NULL,
        [CompletedAtUtc] datetime2 NULL,
        [DistanceKm] int NOT NULL,
        [Status] int NOT NULL,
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
        CONSTRAINT [PK_AmbulanceTrips] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AmbulanceTrips_AmbulanceVehicles_AmbulanceVehicleId] FOREIGN KEY ([AmbulanceVehicleId]) REFERENCES [AmbulanceVehicles] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AmbulanceTrips_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AmbulanceTrips_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AmbulanceTrips_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE TABLE [BloodBagInventories] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [BloodDonorId] uniqueidentifier NULL,
        [BagNumber] nvarchar(50) NOT NULL,
        [BloodGroup] nvarchar(10) NOT NULL,
        [ComponentType] nvarchar(80) NOT NULL,
        [VolumeMl] int NOT NULL,
        [CollectedAtUtc] datetime2 NOT NULL,
        [ExpiryDate] date NOT NULL,
        [ScreeningStatus] int NOT NULL,
        [Status] int NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_BloodBagInventories] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BloodBagInventories_BloodDonors_BloodDonorId] FOREIGN KEY ([BloodDonorId]) REFERENCES [BloodDonors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BloodBagInventories_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BloodBagInventories_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE TABLE [MaintenanceTickets] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [FacilityEquipmentId] uniqueidentifier NULL,
        [TicketNumber] nvarchar(64) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NOT NULL,
        [Priority] nvarchar(40) NOT NULL,
        [Status] int NOT NULL,
        [ReportedAtUtc] datetime2 NOT NULL,
        [ResolvedAtUtc] datetime2 NULL,
        [ResolutionNotes] nvarchar(1000) NULL,
        [AssignedTo] nvarchar(128) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_MaintenanceTickets] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MaintenanceTickets_FacilityEquipments_FacilityEquipmentId] FOREIGN KEY ([FacilityEquipmentId]) REFERENCES [FacilityEquipments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MaintenanceTickets_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MaintenanceTickets_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE TABLE [SurgerySchedules] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [OperatingTheatreId] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [AdmissionId] uniqueidentifier NULL,
        [LeadSurgeonDoctorId] uniqueidentifier NOT NULL,
        [AnesthetistDoctorId] uniqueidentifier NULL,
        [SurgeryNumber] nvarchar(64) NOT NULL,
        [ProcedureName] nvarchar(250) NOT NULL,
        [ScheduledStartUtc] datetime2 NOT NULL,
        [ScheduledEndUtc] datetime2 NOT NULL,
        [Priority] nvarchar(40) NOT NULL,
        [Status] int NOT NULL,
        [PreOpChecklistCompleted] bit NOT NULL,
        [ConsentSigned] bit NOT NULL,
        [AnesthesiaType] nvarchar(100) NULL,
        [AnesthesiaNotes] nvarchar(1000) NULL,
        [OperativeFindings] nvarchar(2000) NULL,
        [PostOpInstructions] nvarchar(1500) NULL,
        [ActualStartUtc] datetime2 NULL,
        [ActualEndUtc] datetime2 NULL,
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
        CONSTRAINT [PK_SurgerySchedules] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SurgerySchedules_Admissions_AdmissionId] FOREIGN KEY ([AdmissionId]) REFERENCES [Admissions] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SurgerySchedules_Doctors_AnesthetistDoctorId] FOREIGN KEY ([AnesthetistDoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SurgerySchedules_Doctors_LeadSurgeonDoctorId] FOREIGN KEY ([LeadSurgeonDoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SurgerySchedules_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SurgerySchedules_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SurgerySchedules_OperatingTheatres_OperatingTheatreId] FOREIGN KEY ([OperatingTheatreId]) REFERENCES [OperatingTheatres] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SurgerySchedules_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE TABLE [Payslips] (
        [Id] uniqueidentifier NOT NULL,
        [PayrollRunId] uniqueidentifier NOT NULL,
        [StaffMemberId] uniqueidentifier NOT NULL,
        [WorkingDays] int NOT NULL,
        [UnpaidLeaveDays] int NOT NULL,
        [GrossEarnings] decimal(18,2) NOT NULL,
        [TotalDeductions] decimal(18,2) NOT NULL,
        [NetPay] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_Payslips] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Payslips_PayrollRuns_PayrollRunId] FOREIGN KEY ([PayrollRunId]) REFERENCES [PayrollRuns] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Payslips_Staff_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [Staff] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE TABLE [BloodTransfusionRecords] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [BloodBagInventoryId] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [AdmissionId] uniqueidentifier NULL,
        [IssueNumber] nvarchar(64) NOT NULL,
        [CrossMatchStatus] nvarchar(40) NOT NULL,
        [CrossMatchVerifiedBy] nvarchar(128) NULL,
        [IssuedAtUtc] datetime2 NOT NULL,
        [TransfusionReactionNotes] nvarchar(1000) NULL,
        [CompletedAtUtc] datetime2 NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_BloodTransfusionRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BloodTransfusionRecords_Admissions_AdmissionId] FOREIGN KEY ([AdmissionId]) REFERENCES [Admissions] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BloodTransfusionRecords_BloodBagInventories_BloodBagInventoryId] FOREIGN KEY ([BloodBagInventoryId]) REFERENCES [BloodBagInventories] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BloodTransfusionRecords_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BloodTransfusionRecords_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BloodTransfusionRecords_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_AmbulanceTrips_AmbulanceVehicleId] ON [AmbulanceTrips] ([AmbulanceVehicleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_AmbulanceTrips_BranchId] ON [AmbulanceTrips] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_AmbulanceTrips_HospitalId_TripNumber] ON [AmbulanceTrips] ([HospitalId], [TripNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_AmbulanceTrips_PatientId] ON [AmbulanceTrips] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_AmbulanceVehicles_BranchId] ON [AmbulanceVehicles] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_AmbulanceVehicles_HospitalId_VehicleNumber] ON [AmbulanceVehicles] ([HospitalId], [VehicleNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_BiomedicalWasteLogs_BranchId] ON [BiomedicalWasteLogs] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_BiomedicalWasteLogs_HospitalId_ManifestNumber] ON [BiomedicalWasteLogs] ([HospitalId], [ManifestNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_BloodBagInventories_BloodDonorId] ON [BloodBagInventories] ([BloodDonorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_BloodBagInventories_BranchId] ON [BloodBagInventories] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_BloodBagInventories_HospitalId_BagNumber] ON [BloodBagInventories] ([HospitalId], [BagNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_BloodBagInventories_HospitalId_BranchId_BloodGroup_Status_ExpiryDate] ON [BloodBagInventories] ([HospitalId], [BranchId], [BloodGroup], [Status], [ExpiryDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_BloodDonors_HospitalId_DonorNumber] ON [BloodDonors] ([HospitalId], [DonorNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_BloodTransfusionRecords_AdmissionId] ON [BloodTransfusionRecords] ([AdmissionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_BloodTransfusionRecords_BloodBagInventoryId] ON [BloodTransfusionRecords] ([BloodBagInventoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_BloodTransfusionRecords_BranchId] ON [BloodTransfusionRecords] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_BloodTransfusionRecords_HospitalId_IssueNumber] ON [BloodTransfusionRecords] ([HospitalId], [IssueNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_BloodTransfusionRecords_PatientId] ON [BloodTransfusionRecords] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_FacilityEquipments_BranchId] ON [FacilityEquipments] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_FacilityEquipments_DepartmentId] ON [FacilityEquipments] ([DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_FacilityEquipments_HospitalId_AssetCode] ON [FacilityEquipments] ([HospitalId], [AssetCode]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_MaintenanceTickets_BranchId] ON [MaintenanceTickets] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_MaintenanceTickets_FacilityEquipmentId] ON [MaintenanceTickets] ([FacilityEquipmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_MaintenanceTickets_HospitalId_TicketNumber] ON [MaintenanceTickets] ([HospitalId], [TicketNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_OperatingTheatres_BranchId_Code] ON [OperatingTheatres] ([BranchId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_OperatingTheatres_HospitalId] ON [OperatingTheatres] ([HospitalId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_PatientFeedbacks_HospitalId_PatientId_SubmittedAtUtc] ON [PatientFeedbacks] ([HospitalId], [PatientId], [SubmittedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_PatientFeedbacks_PatientId] ON [PatientFeedbacks] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_PayrollRuns_BranchId] ON [PayrollRuns] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_PayrollRuns_HospitalId_PayrollNumber] ON [PayrollRuns] ([HospitalId], [PayrollNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_Payslips_PayrollRunId] ON [Payslips] ([PayrollRunId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_Payslips_StaffMemberId] ON [Payslips] ([StaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_SalaryStructures_HospitalId_StaffMemberId] ON [SalaryStructures] ([HospitalId], [StaffMemberId]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_SalaryStructures_StaffMemberId] ON [SalaryStructures] ([StaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_StaffLeaveRequests_BranchId] ON [StaffLeaveRequests] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_StaffLeaveRequests_HospitalId_StaffMemberId_StartDate] ON [StaffLeaveRequests] ([HospitalId], [StaffMemberId], [StartDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_StaffLeaveRequests_StaffMemberId] ON [StaffLeaveRequests] ([StaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_SurgerySchedules_AdmissionId] ON [SurgerySchedules] ([AdmissionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_SurgerySchedules_AnesthetistDoctorId] ON [SurgerySchedules] ([AnesthetistDoctorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_SurgerySchedules_BranchId] ON [SurgerySchedules] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_SurgerySchedules_HospitalId_SurgeryNumber] ON [SurgerySchedules] ([HospitalId], [SurgeryNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_SurgerySchedules_LeadSurgeonDoctorId] ON [SurgerySchedules] ([LeadSurgeonDoctorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_SurgerySchedules_OperatingTheatreId_ScheduledStartUtc_ScheduledEndUtc] ON [SurgerySchedules] ([OperatingTheatreId], [ScheduledStartUtc], [ScheduledEndUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_SurgerySchedules_PatientId] ON [SurgerySchedules] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_TelemedicineSessions_AppointmentId] ON [TelemedicineSessions] ([AppointmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_TelemedicineSessions_BranchId] ON [TelemedicineSessions] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_TelemedicineSessions_DoctorId] ON [TelemedicineSessions] ([DoctorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_TelemedicineSessions_HospitalId_SessionNumber] ON [TelemedicineSessions] ([HospitalId], [SessionNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    CREATE INDEX [IX_TelemedicineSessions_PatientId] ON [TelemedicineSessions] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212065818_Phase9_OperationalModules'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212065818_Phase9_OperationalModules', N'10.0.16');
END;

COMMIT;
GO


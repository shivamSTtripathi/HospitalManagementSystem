BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE TABLE [Appointments] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [DepartmentId] uniqueidentifier NOT NULL,
        [DoctorId] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [AppointmentNumber] nvarchar(64) NOT NULL,
        [AppointmentDate] date NOT NULL,
        [StartTime] time NOT NULL,
        [EndTime] time NOT NULL,
        [StartDateTimeUtc] datetime2 NOT NULL,
        [EndDateTimeUtc] datetime2 NOT NULL,
        [AppointmentType] nvarchar(100) NOT NULL,
        [ConsultationType] nvarchar(100) NOT NULL,
        [BookingSource] nvarchar(64) NOT NULL,
        [Status] int NOT NULL,
        [ReasonForVisit] nvarchar(500) NULL,
        [Notes] nvarchar(1000) NULL,
        [CancellationReason] nvarchar(300) NULL,
        [RescheduledFromAppointmentId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Appointments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Appointments_Appointments_RescheduledFromAppointmentId] FOREIGN KEY ([RescheduledFromAppointmentId]) REFERENCES [Appointments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Appointments_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Appointments_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Appointments_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Appointments_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Appointments_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE TABLE [DoctorAvailabilities] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [DoctorId] uniqueidentifier NOT NULL,
        [DayOfWeek] int NOT NULL,
        [StartTime] time NOT NULL,
        [EndTime] time NOT NULL,
        [BreakStartTime] time NULL,
        [BreakEndTime] time NULL,
        [SlotDurationMinutes] int NOT NULL,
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
        CONSTRAINT [PK_DoctorAvailabilities] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_DoctorAvailabilities_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_DoctorAvailabilities_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_DoctorAvailabilities_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE TABLE [DoctorUnavailablePeriods] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NULL,
        [DoctorId] uniqueidentifier NOT NULL,
        [StartDateTimeUtc] datetime2 NOT NULL,
        [EndDateTimeUtc] datetime2 NOT NULL,
        [PeriodType] int NOT NULL,
        [Reason] nvarchar(300) NOT NULL,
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
        CONSTRAINT [PK_DoctorUnavailablePeriods] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_DoctorUnavailablePeriods_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_DoctorUnavailablePeriods_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_DoctorUnavailablePeriods_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE TABLE [AppointmentStatusHistories] (
        [Id] uniqueidentifier NOT NULL,
        [AppointmentId] uniqueidentifier NOT NULL,
        [FromStatus] int NULL,
        [ToStatus] int NOT NULL,
        [ChangedBy] nvarchar(128) NULL,
        [ChangedAtUtc] datetime2 NOT NULL,
        [Remarks] nvarchar(500) NULL,
        CONSTRAINT [PK_AppointmentStatusHistories] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AppointmentStatusHistories_Appointments_AppointmentId] FOREIGN KEY ([AppointmentId]) REFERENCES [Appointments] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE TABLE [OpdRegistrations] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [DepartmentId] uniqueidentifier NOT NULL,
        [DoctorId] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [AppointmentId] uniqueidentifier NULL,
        [OpdNumber] nvarchar(64) NOT NULL,
        [VisitDate] date NOT NULL,
        [RegistrationDateTimeUtc] datetime2 NOT NULL,
        [IsWalkIn] bit NOT NULL,
        [Status] int NOT NULL,
        [ChiefComplaint] nvarchar(500) NULL,
        [ConsultationFee] decimal(18,2) NOT NULL,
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
        CONSTRAINT [PK_OpdRegistrations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OpdRegistrations_Appointments_AppointmentId] FOREIGN KEY ([AppointmentId]) REFERENCES [Appointments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OpdRegistrations_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OpdRegistrations_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OpdRegistrations_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OpdRegistrations_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OpdRegistrations_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE TABLE [OpdQueues] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [DepartmentId] uniqueidentifier NOT NULL,
        [DoctorId] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [OpdRegistrationId] uniqueidentifier NOT NULL,
        [QueueDate] date NOT NULL,
        [TokenNumber] int NOT NULL,
        [Status] int NOT NULL,
        [PriorityOrder] int NOT NULL,
        [QueuedAtUtc] datetime2 NOT NULL,
        [CalledAtUtc] datetime2 NULL,
        [ConsultationStartedAtUtc] datetime2 NULL,
        [CompletedAtUtc] datetime2 NULL,
        [CurrentRemarks] nvarchar(500) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_OpdQueues] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OpdQueues_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OpdQueues_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OpdQueues_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OpdQueues_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OpdQueues_OpdRegistrations_OpdRegistrationId] FOREIGN KEY ([OpdRegistrationId]) REFERENCES [OpdRegistrations] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OpdQueues_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE TABLE [Consultations] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [DepartmentId] uniqueidentifier NOT NULL,
        [DoctorId] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [OpdRegistrationId] uniqueidentifier NOT NULL,
        [AppointmentId] uniqueidentifier NULL,
        [OpdQueueId] uniqueidentifier NULL,
        [ConsultationNumber] nvarchar(64) NOT NULL,
        [ConsultationDateUtc] datetime2 NOT NULL,
        [ChiefComplaint] nvarchar(1000) NOT NULL,
        [Symptoms] nvarchar(2000) NULL,
        [ClinicalObservations] nvarchar(4000) NULL,
        [ExaminationNotes] nvarchar(4000) NULL,
        [PreliminaryDiagnosis] nvarchar(1000) NULL,
        [DoctorNotes] nvarchar(4000) NULL,
        [Status] int NOT NULL,
        [CompletedAtUtc] datetime2 NULL,
        [CompletedBy] nvarchar(128) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        [HospitalId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Consultations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Consultations_Appointments_AppointmentId] FOREIGN KEY ([AppointmentId]) REFERENCES [Appointments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Consultations_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Consultations_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Consultations_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Consultations_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Consultations_OpdQueues_OpdQueueId] FOREIGN KEY ([OpdQueueId]) REFERENCES [OpdQueues] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Consultations_OpdRegistrations_OpdRegistrationId] FOREIGN KEY ([OpdRegistrationId]) REFERENCES [OpdRegistrations] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Consultations_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE TABLE [OpdQueueHistories] (
        [Id] uniqueidentifier NOT NULL,
        [OpdQueueId] uniqueidentifier NOT NULL,
        [FromStatus] int NULL,
        [ToStatus] int NOT NULL,
        [ChangedBy] nvarchar(128) NULL,
        [ChangedAtUtc] datetime2 NOT NULL,
        [Remarks] nvarchar(500) NULL,
        CONSTRAINT [PK_OpdQueueHistories] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OpdQueueHistories_OpdQueues_OpdQueueId] FOREIGN KEY ([OpdQueueId]) REFERENCES [OpdQueues] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE TABLE [ConsultationVitals] (
        [Id] uniqueidentifier NOT NULL,
        [ConsultationId] uniqueidentifier NOT NULL,
        [TemperatureCelsius] decimal(5,2) NULL,
        [SystolicBp] int NULL,
        [DiastolicBp] int NULL,
        [PulseRate] int NULL,
        [RespiratoryRate] int NULL,
        [SpO2Percent] decimal(5,2) NULL,
        [WeightKg] decimal(6,2) NULL,
        [HeightCm] decimal(6,2) NULL,
        [RecordedAtUtc] datetime2 NOT NULL,
        [RecordedBy] nvarchar(128) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(128) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(128) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetime2 NULL,
        [DeletedBy] nvarchar(128) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ConsultationVitals] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ConsultationVitals_Consultations_ConsultationId] FOREIGN KEY ([ConsultationId]) REFERENCES [Consultations] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_Appointments_BranchId] ON [Appointments] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_Appointments_DepartmentId] ON [Appointments] ([DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Appointments_DoctorId_AppointmentDate_StartTime] ON [Appointments] ([DoctorId], [AppointmentDate], [StartTime]) WHERE [IsDeleted] = 0 AND [Status] <> 6 AND [Status] <> 7');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Appointments_HospitalId_AppointmentNumber] ON [Appointments] ([HospitalId], [AppointmentNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_Appointments_HospitalId_BranchId_AppointmentDate_Status] ON [Appointments] ([HospitalId], [BranchId], [AppointmentDate], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_Appointments_HospitalId_PatientId_AppointmentDate] ON [Appointments] ([HospitalId], [PatientId], [AppointmentDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_Appointments_PatientId] ON [Appointments] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_Appointments_RescheduledFromAppointmentId] ON [Appointments] ([RescheduledFromAppointmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_AppointmentStatusHistories_AppointmentId_ChangedAtUtc] ON [AppointmentStatusHistories] ([AppointmentId], [ChangedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_Consultations_AppointmentId] ON [Consultations] ([AppointmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_Consultations_BranchId] ON [Consultations] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_Consultations_DepartmentId] ON [Consultations] ([DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_Consultations_DoctorId] ON [Consultations] ([DoctorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Consultations_HospitalId_ConsultationNumber] ON [Consultations] ([HospitalId], [ConsultationNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_Consultations_HospitalId_DoctorId_ConsultationDateUtc] ON [Consultations] ([HospitalId], [DoctorId], [ConsultationDateUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_Consultations_HospitalId_PatientId_ConsultationDateUtc] ON [Consultations] ([HospitalId], [PatientId], [ConsultationDateUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_Consultations_OpdQueueId] ON [Consultations] ([OpdQueueId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Consultations_OpdRegistrationId] ON [Consultations] ([OpdRegistrationId]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_Consultations_PatientId] ON [Consultations] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ConsultationVitals_ConsultationId] ON [ConsultationVitals] ([ConsultationId]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_DoctorAvailabilities_BranchId] ON [DoctorAvailabilities] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_DoctorAvailabilities_DoctorId] ON [DoctorAvailabilities] ([DoctorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_DoctorAvailabilities_HospitalId_BranchId_DoctorId_DayOfWeek_IsActive] ON [DoctorAvailabilities] ([HospitalId], [BranchId], [DoctorId], [DayOfWeek], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_DoctorUnavailablePeriods_BranchId] ON [DoctorUnavailablePeriods] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_DoctorUnavailablePeriods_DoctorId] ON [DoctorUnavailablePeriods] ([DoctorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_DoctorUnavailablePeriods_HospitalId_DoctorId_StartDateTimeUtc_EndDateTimeUtc] ON [DoctorUnavailablePeriods] ([HospitalId], [DoctorId], [StartDateTimeUtc], [EndDateTimeUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_OpdQueueHistories_OpdQueueId_ChangedAtUtc] ON [OpdQueueHistories] ([OpdQueueId], [ChangedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_OpdQueues_BranchId] ON [OpdQueues] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_OpdQueues_DepartmentId] ON [OpdQueues] ([DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_OpdQueues_DoctorId] ON [OpdQueues] ([DoctorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_OpdQueues_HospitalId_BranchId_DoctorId_QueueDate_TokenNumber] ON [OpdQueues] ([HospitalId], [BranchId], [DoctorId], [QueueDate], [TokenNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_OpdQueues_HospitalId_QueueDate_Status] ON [OpdQueues] ([HospitalId], [QueueDate], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_OpdQueues_OpdRegistrationId] ON [OpdQueues] ([OpdRegistrationId]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_OpdQueues_PatientId] ON [OpdQueues] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_OpdRegistrations_AppointmentId] ON [OpdRegistrations] ([AppointmentId]) WHERE [IsDeleted] = 0 AND [AppointmentId] IS NOT NULL AND [Status] <> 5');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_OpdRegistrations_BranchId] ON [OpdRegistrations] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_OpdRegistrations_DepartmentId] ON [OpdRegistrations] ([DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_OpdRegistrations_DoctorId] ON [OpdRegistrations] ([DoctorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_OpdRegistrations_HospitalId_BranchId_VisitDate_Status] ON [OpdRegistrations] ([HospitalId], [BranchId], [VisitDate], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_OpdRegistrations_HospitalId_OpdNumber] ON [OpdRegistrations] ([HospitalId], [OpdNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_OpdRegistrations_HospitalId_PatientId_DoctorId_VisitDate] ON [OpdRegistrations] ([HospitalId], [PatientId], [DoctorId], [VisitDate]) WHERE [IsDeleted] = 0 AND [Status] <> 4 AND [Status] <> 5');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    CREATE INDEX [IX_OpdRegistrations_PatientId] ON [OpdRegistrations] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100529_Phase4_OpdAndAppointments'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261210100529_Phase4_OpdAndAppointments', N'10.0.16');
END;

COMMIT;
GO


BEGIN TRANSACTION;
CREATE TABLE [ClinicalRecords] (
    [Id] uniqueidentifier NOT NULL,
    [BranchId] uniqueidentifier NOT NULL,
    [DepartmentId] uniqueidentifier NOT NULL,
    [PatientId] uniqueidentifier NOT NULL,
    [DoctorId] uniqueidentifier NOT NULL,
    [ConsultationId] uniqueidentifier NULL,
    [AdmissionId] uniqueidentifier NULL,
    [EmergencyCaseId] uniqueidentifier NULL,
    [RecordNumber] nvarchar(64) NOT NULL,
    [RecordType] nvarchar(80) NOT NULL,
    [Title] nvarchar(250) NOT NULL,
    [PresentComplaints] nvarchar(4000) NULL,
    [MedicalHistory] nvarchar(4000) NULL,
    [SurgicalHistory] nvarchar(4000) NULL,
    [FamilyHistory] nvarchar(4000) NULL,
    [ExaminationFindings] nvarchar(4000) NULL,
    [Diagnosis] nvarchar(2000) NULL,
    [TreatmentPlan] nvarchar(4000) NULL,
    [CurrentVersionNumber] int NOT NULL,
    [Status] int NOT NULL,
    [SignedAtUtc] datetime2 NULL,
    [SignedBy] nvarchar(128) NULL,
    [LockedAtUtc] datetime2 NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedBy] nvarchar(128) NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedBy] nvarchar(128) NULL,
    [IsDeleted] bit NOT NULL,
    [DeletedAtUtc] datetime2 NULL,
    [DeletedBy] nvarchar(128) NULL,
    [RowVersion] rowversion NOT NULL,
    [HospitalId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_ClinicalRecords] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ClinicalRecords_Consultations_ConsultationId] FOREIGN KEY ([ConsultationId]) REFERENCES [Consultations] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ClinicalRecords_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ClinicalRecords_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ClinicalRecords_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ClinicalRecords_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ClinicalRecords_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [EmergencyCases] (
    [Id] uniqueidentifier NOT NULL,
    [BranchId] uniqueidentifier NOT NULL,
    [DepartmentId] uniqueidentifier NULL,
    [PatientId] uniqueidentifier NULL,
    [PatientName] nvarchar(200) NOT NULL,
    [ContactNumber] nvarchar(32) NULL,
    [EmergencyNumber] nvarchar(64) NOT NULL,
    [ArrivalDateTimeUtc] datetime2 NOT NULL,
    [ArrivalMode] nvarchar(80) NOT NULL,
    [TriageCategory] int NOT NULL,
    [ChiefComplaint] nvarchar(1000) NOT NULL,
    [AssignedDoctorId] uniqueidentifier NULL,
    [AssignedNurseUserId] uniqueidentifier NULL,
    [InitialAssessmentNotes] nvarchar(2000) NULL,
    [TreatmentNotes] nvarchar(4000) NULL,
    [Status] int NOT NULL,
    [LinkedAdmissionId] uniqueidentifier NULL,
    [OutcomeNotes] nvarchar(2000) NULL,
    [ClosedAtUtc] datetime2 NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedBy] nvarchar(128) NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedBy] nvarchar(128) NULL,
    [IsDeleted] bit NOT NULL,
    [DeletedAtUtc] datetime2 NULL,
    [DeletedBy] nvarchar(128) NULL,
    [RowVersion] rowversion NOT NULL,
    [HospitalId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_EmergencyCases] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EmergencyCases_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_EmergencyCases_Doctors_AssignedDoctorId] FOREIGN KEY ([AssignedDoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_EmergencyCases_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_EmergencyCases_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_EmergencyCases_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [PatientAllergies] (
    [Id] uniqueidentifier NOT NULL,
    [PatientId] uniqueidentifier NOT NULL,
    [Allergen] nvarchar(200) NOT NULL,
    [AllergyType] nvarchar(80) NOT NULL,
    [Severity] int NOT NULL,
    [Reaction] nvarchar(500) NULL,
    [IsActive] bit NOT NULL,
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
    [HospitalId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_PatientAllergies] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_PatientAllergies_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_PatientAllergies_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [Prescriptions] (
    [Id] uniqueidentifier NOT NULL,
    [BranchId] uniqueidentifier NOT NULL,
    [DepartmentId] uniqueidentifier NOT NULL,
    [PatientId] uniqueidentifier NOT NULL,
    [DoctorId] uniqueidentifier NOT NULL,
    [ConsultationId] uniqueidentifier NULL,
    [AdmissionId] uniqueidentifier NULL,
    [EmergencyCaseId] uniqueidentifier NULL,
    [PrescriptionNumber] nvarchar(64) NOT NULL,
    [PrescribedAtUtc] datetime2 NOT NULL,
    [Status] int NOT NULL,
    [AllergyWarningAcknowledged] bit NOT NULL,
    [WarningSummary] nvarchar(1000) NULL,
    [Notes] nvarchar(2000) NULL,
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
    CONSTRAINT [PK_Prescriptions] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Prescriptions_Consultations_ConsultationId] FOREIGN KEY ([ConsultationId]) REFERENCES [Consultations] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Prescriptions_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Prescriptions_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Prescriptions_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Prescriptions_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Prescriptions_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [Wards] (
    [Id] uniqueidentifier NOT NULL,
    [BranchId] uniqueidentifier NOT NULL,
    [DepartmentId] uniqueidentifier NULL,
    [Name] nvarchar(150) NOT NULL,
    [Code] nvarchar(40) NOT NULL,
    [WardCategory] nvarchar(80) NOT NULL,
    [Floor] nvarchar(50) NULL,
    [TotalCapacity] int NOT NULL,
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
    CONSTRAINT [PK_Wards] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Wards_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Wards_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Wards_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [ClinicalRecordVersions] (
    [Id] uniqueidentifier NOT NULL,
    [ClinicalRecordId] uniqueidentifier NOT NULL,
    [VersionNumber] int NOT NULL,
    [Title] nvarchar(250) NOT NULL,
    [PresentComplaints] nvarchar(4000) NULL,
    [MedicalHistory] nvarchar(4000) NULL,
    [SurgicalHistory] nvarchar(4000) NULL,
    [FamilyHistory] nvarchar(4000) NULL,
    [ExaminationFindings] nvarchar(4000) NULL,
    [Diagnosis] nvarchar(2000) NULL,
    [TreatmentPlan] nvarchar(4000) NULL,
    [StatusAtVersion] int NOT NULL,
    [ChangeType] nvarchar(64) NOT NULL,
    [AmendmentReason] nvarchar(1000) NULL,
    [AuthoredBy] nvarchar(128) NOT NULL,
    [AuthoredAtUtc] datetime2 NOT NULL,
    CONSTRAINT [PK_ClinicalRecordVersions] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ClinicalRecordVersions_ClinicalRecords_ClinicalRecordId] FOREIGN KEY ([ClinicalRecordId]) REFERENCES [ClinicalRecords] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [TriageAssessments] (
    [Id] uniqueidentifier NOT NULL,
    [EmergencyCaseId] uniqueidentifier NOT NULL,
    [TriageLevel] int NOT NULL,
    [TemperatureCelsius] decimal(5,2) NULL,
    [SystolicBp] int NULL,
    [DiastolicBp] int NULL,
    [PulseRate] int NULL,
    [RespiratoryRate] int NULL,
    [SpO2Percent] decimal(5,2) NULL,
    [ConsciousnessLevel] nvarchar(80) NOT NULL,
    [AllergiesFlagged] nvarchar(500) NULL,
    [AssessmentNotes] nvarchar(2000) NULL,
    [AssessedAtUtc] datetime2 NOT NULL,
    [AssessedBy] nvarchar(128) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedBy] nvarchar(128) NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedBy] nvarchar(128) NULL,
    [IsDeleted] bit NOT NULL,
    [DeletedAtUtc] datetime2 NULL,
    [DeletedBy] nvarchar(128) NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_TriageAssessments] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_TriageAssessments_EmergencyCases_EmergencyCaseId] FOREIGN KEY ([EmergencyCaseId]) REFERENCES [EmergencyCases] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [PrescriptionItems] (
    [Id] uniqueidentifier NOT NULL,
    [PrescriptionId] uniqueidentifier NOT NULL,
    [MedicineName] nvarchar(200) NOT NULL,
    [GenericName] nvarchar(200) NULL,
    [Strength] nvarchar(80) NULL,
    [DosageForm] nvarchar(80) NOT NULL,
    [Dosage] nvarchar(120) NOT NULL,
    [Route] nvarchar(80) NOT NULL,
    [Frequency] nvarchar(120) NOT NULL,
    [DurationDays] int NOT NULL,
    [Quantity] int NOT NULL,
    [Instructions] nvarchar(500) NULL,
    [DispensedQuantity] int NOT NULL,
    CONSTRAINT [PK_PrescriptionItems] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_PrescriptionItems_Prescriptions_PrescriptionId] FOREIGN KEY ([PrescriptionId]) REFERENCES [Prescriptions] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [Rooms] (
    [Id] uniqueidentifier NOT NULL,
    [BranchId] uniqueidentifier NOT NULL,
    [WardId] uniqueidentifier NOT NULL,
    [RoomNumber] nvarchar(40) NOT NULL,
    [RoomType] nvarchar(80) NOT NULL,
    [DailyCharge] decimal(18,2) NOT NULL,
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
    CONSTRAINT [PK_Rooms] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Rooms_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Rooms_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Rooms_Wards_WardId] FOREIGN KEY ([WardId]) REFERENCES [Wards] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [Beds] (
    [Id] uniqueidentifier NOT NULL,
    [BranchId] uniqueidentifier NOT NULL,
    [WardId] uniqueidentifier NOT NULL,
    [RoomId] uniqueidentifier NULL,
    [BedNumber] nvarchar(40) NOT NULL,
    [BedCategory] nvarchar(80) NOT NULL,
    [DailyRate] decimal(18,2) NOT NULL,
    [Status] int NOT NULL,
    [CurrentAdmissionId] uniqueidentifier NULL,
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
    CONSTRAINT [PK_Beds] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Beds_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Beds_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Beds_Rooms_RoomId] FOREIGN KEY ([RoomId]) REFERENCES [Rooms] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Beds_Wards_WardId] FOREIGN KEY ([WardId]) REFERENCES [Wards] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [Admissions] (
    [Id] uniqueidentifier NOT NULL,
    [BranchId] uniqueidentifier NOT NULL,
    [DepartmentId] uniqueidentifier NOT NULL,
    [DoctorId] uniqueidentifier NOT NULL,
    [PatientId] uniqueidentifier NOT NULL,
    [EmergencyCaseId] uniqueidentifier NULL,
    [AdmissionNumber] nvarchar(64) NOT NULL,
    [AdmissionDateUtc] datetime2 NOT NULL,
    [ExpectedDischargeDate] date NULL,
    [AdmissionType] int NOT NULL,
    [Status] int NOT NULL,
    [CurrentWardId] uniqueidentifier NULL,
    [CurrentBedId] uniqueidentifier NULL,
    [AdmittingDiagnosis] nvarchar(1000) NOT NULL,
    [AdmissionNotes] nvarchar(2000) NULL,
    [ApprovedBy] nvarchar(128) NULL,
    [ApprovedAtUtc] datetime2 NULL,
    [ActualDischargeDateUtc] datetime2 NULL,
    [DischargedBy] nvarchar(128) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedBy] nvarchar(128) NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedBy] nvarchar(128) NULL,
    [IsDeleted] bit NOT NULL,
    [DeletedAtUtc] datetime2 NULL,
    [DeletedBy] nvarchar(128) NULL,
    [RowVersion] rowversion NOT NULL,
    [HospitalId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_Admissions] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Admissions_Beds_CurrentBedId] FOREIGN KEY ([CurrentBedId]) REFERENCES [Beds] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Admissions_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Admissions_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Admissions_HospitalBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [HospitalBranches] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Admissions_Hospitals_HospitalId] FOREIGN KEY ([HospitalId]) REFERENCES [Hospitals] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Admissions_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Admissions_Wards_CurrentWardId] FOREIGN KEY ([CurrentWardId]) REFERENCES [Wards] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [BedAssignments] (
    [Id] uniqueidentifier NOT NULL,
    [AdmissionId] uniqueidentifier NOT NULL,
    [WardId] uniqueidentifier NOT NULL,
    [BedId] uniqueidentifier NOT NULL,
    [AssignedAtUtc] datetime2 NOT NULL,
    [ReleasedAtUtc] datetime2 NULL,
    [TransferReason] nvarchar(500) NULL,
    [AssignedBy] nvarchar(128) NULL,
    [IsCurrent] bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedBy] nvarchar(128) NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedBy] nvarchar(128) NULL,
    [IsDeleted] bit NOT NULL,
    [DeletedAtUtc] datetime2 NULL,
    [DeletedBy] nvarchar(128) NULL,
    [RowVersion] rowversion NOT NULL,
    [HospitalId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_BedAssignments] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_BedAssignments_Admissions_AdmissionId] FOREIGN KEY ([AdmissionId]) REFERENCES [Admissions] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_BedAssignments_Beds_BedId] FOREIGN KEY ([BedId]) REFERENCES [Beds] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_BedAssignments_Wards_WardId] FOREIGN KEY ([WardId]) REFERENCES [Wards] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [DischargeSummaries] (
    [Id] uniqueidentifier NOT NULL,
    [AdmissionId] uniqueidentifier NOT NULL,
    [PatientId] uniqueidentifier NOT NULL,
    [DoctorId] uniqueidentifier NOT NULL,
    [SummaryNumber] nvarchar(64) NOT NULL,
    [DoctorCleared] bit NOT NULL,
    [DoctorClearedBy] nvarchar(128) NULL,
    [DoctorClearedAtUtc] datetime2 NULL,
    [NursingCleared] bit NOT NULL,
    [NursingClearedBy] nvarchar(128) NULL,
    [NursingClearedAtUtc] datetime2 NULL,
    [PharmacyCleared] bit NOT NULL,
    [PharmacyClearedBy] nvarchar(128) NULL,
    [PharmacyClearedAtUtc] datetime2 NULL,
    [BillingCleared] bit NOT NULL,
    [BillingClearedBy] nvarchar(128) NULL,
    [BillingClearedAtUtc] datetime2 NULL,
    [FinalDiagnosis] nvarchar(2000) NOT NULL,
    [TreatmentGiven] nvarchar(4000) NULL,
    [ConditionAtDischarge] nvarchar(500) NULL,
    [DischargeMedicationsSummary] nvarchar(4000) NULL,
    [FollowUpInstructions] nvarchar(2000) NULL,
    [IsFinalized] bit NOT NULL,
    [FinalizedAtUtc] datetime2 NULL,
    [FinalizedBy] nvarchar(128) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedBy] nvarchar(128) NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedBy] nvarchar(128) NULL,
    [IsDeleted] bit NOT NULL,
    [DeletedAtUtc] datetime2 NULL,
    [DeletedBy] nvarchar(128) NULL,
    [RowVersion] rowversion NOT NULL,
    [HospitalId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_DischargeSummaries] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_DischargeSummaries_Admissions_AdmissionId] FOREIGN KEY ([AdmissionId]) REFERENCES [Admissions] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_DischargeSummaries_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_DischargeSummaries_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [IpdProgressNotes] (
    [Id] uniqueidentifier NOT NULL,
    [AdmissionId] uniqueidentifier NOT NULL,
    [DoctorId] uniqueidentifier NULL,
    [PatientId] uniqueidentifier NOT NULL,
    [NoteDateUtc] datetime2 NOT NULL,
    [NoteType] nvarchar(80) NOT NULL,
    [ClinicalSummary] nvarchar(4000) NOT NULL,
    [Assessment] nvarchar(2000) NULL,
    [Plan] nvarchar(2000) NULL,
    [RecordedBy] nvarchar(128) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedBy] nvarchar(128) NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedBy] nvarchar(128) NULL,
    [IsDeleted] bit NOT NULL,
    [DeletedAtUtc] datetime2 NULL,
    [DeletedBy] nvarchar(128) NULL,
    [RowVersion] rowversion NOT NULL,
    [HospitalId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_IpdProgressNotes] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_IpdProgressNotes_Admissions_AdmissionId] FOREIGN KEY ([AdmissionId]) REFERENCES [Admissions] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_IpdProgressNotes_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_IpdProgressNotes_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [MedicationAdministrationRecords] (
    [Id] uniqueidentifier NOT NULL,
    [AdmissionId] uniqueidentifier NOT NULL,
    [PatientId] uniqueidentifier NOT NULL,
    [PrescriptionItemId] uniqueidentifier NULL,
    [MedicationName] nvarchar(200) NOT NULL,
    [Dosage] nvarchar(120) NOT NULL,
    [Route] nvarchar(80) NOT NULL,
    [ScheduledTimeUtc] datetime2 NOT NULL,
    [AdministeredAtUtc] datetime2 NULL,
    [Status] int NOT NULL,
    [AdministeredBy] nvarchar(128) NULL,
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
    CONSTRAINT [PK_MedicationAdministrationRecords] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_MedicationAdministrationRecords_Admissions_AdmissionId] FOREIGN KEY ([AdmissionId]) REFERENCES [Admissions] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_MedicationAdministrationRecords_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [NursingAssignments] (
    [Id] uniqueidentifier NOT NULL,
    [AdmissionId] uniqueidentifier NOT NULL,
    [NurseUserId] uniqueidentifier NOT NULL,
    [NurseName] nvarchar(200) NOT NULL,
    [ShiftName] nvarchar(60) NOT NULL,
    [AssignedFromUtc] datetime2 NOT NULL,
    [AssignedToUtc] datetime2 NULL,
    [IsActive] bit NOT NULL,
    [HandoverNotes] nvarchar(1000) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedBy] nvarchar(128) NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedBy] nvarchar(128) NULL,
    [IsDeleted] bit NOT NULL,
    [DeletedAtUtc] datetime2 NULL,
    [DeletedBy] nvarchar(128) NULL,
    [RowVersion] rowversion NOT NULL,
    [HospitalId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_NursingAssignments] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_NursingAssignments_Admissions_AdmissionId] FOREIGN KEY ([AdmissionId]) REFERENCES [Admissions] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [NursingNotes] (
    [Id] uniqueidentifier NOT NULL,
    [AdmissionId] uniqueidentifier NOT NULL,
    [PatientId] uniqueidentifier NOT NULL,
    [NoteCategory] nvarchar(80) NOT NULL,
    [Notes] nvarchar(4000) NOT NULL,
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
    [HospitalId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_NursingNotes] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_NursingNotes_Admissions_AdmissionId] FOREIGN KEY ([AdmissionId]) REFERENCES [Admissions] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NursingNotes_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [NursingVitalRecords] (
    [Id] uniqueidentifier NOT NULL,
    [AdmissionId] uniqueidentifier NOT NULL,
    [PatientId] uniqueidentifier NOT NULL,
    [RecordedAtUtc] datetime2 NOT NULL,
    [TemperatureCelsius] decimal(5,2) NULL,
    [SystolicBp] int NULL,
    [DiastolicBp] int NULL,
    [PulseRate] int NULL,
    [RespiratoryRate] int NULL,
    [SpO2Percent] decimal(5,2) NULL,
    [IntakeMl] int NULL,
    [OutputMl] int NULL,
    [PainScore] int NULL,
    [FallRiskLevel] nvarchar(50) NULL,
    [RecordedBy] nvarchar(128) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedBy] nvarchar(128) NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedBy] nvarchar(128) NULL,
    [IsDeleted] bit NOT NULL,
    [DeletedAtUtc] datetime2 NULL,
    [DeletedBy] nvarchar(128) NULL,
    [RowVersion] rowversion NOT NULL,
    [HospitalId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_NursingVitalRecords] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_NursingVitalRecords_Admissions_AdmissionId] FOREIGN KEY ([AdmissionId]) REFERENCES [Admissions] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NursingVitalRecords_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
);

CREATE INDEX [IX_Admissions_BranchId] ON [Admissions] ([BranchId]);

CREATE INDEX [IX_Admissions_CurrentBedId] ON [Admissions] ([CurrentBedId]);

CREATE INDEX [IX_Admissions_CurrentWardId] ON [Admissions] ([CurrentWardId]);

CREATE INDEX [IX_Admissions_DepartmentId] ON [Admissions] ([DepartmentId]);

CREATE INDEX [IX_Admissions_DoctorId] ON [Admissions] ([DoctorId]);

CREATE UNIQUE INDEX [IX_Admissions_HospitalId_AdmissionNumber] ON [Admissions] ([HospitalId], [AdmissionNumber]) WHERE [IsDeleted] = 0;

CREATE INDEX [IX_Admissions_HospitalId_BranchId_Status] ON [Admissions] ([HospitalId], [BranchId], [Status]);

CREATE INDEX [IX_Admissions_HospitalId_DoctorId_Status] ON [Admissions] ([HospitalId], [DoctorId], [Status]);

CREATE UNIQUE INDEX [IX_Admissions_HospitalId_PatientId] ON [Admissions] ([HospitalId], [PatientId]) WHERE [IsDeleted] = 0 AND [Status] <> 7 AND [Status] <> 8;

CREATE INDEX [IX_Admissions_PatientId] ON [Admissions] ([PatientId]);

CREATE INDEX [IX_BedAssignments_AdmissionId_IsCurrent] ON [BedAssignments] ([AdmissionId], [IsCurrent]);

CREATE UNIQUE INDEX [IX_BedAssignments_BedId] ON [BedAssignments] ([BedId]) WHERE [IsDeleted] = 0 AND [IsCurrent] = 1;

CREATE INDEX [IX_BedAssignments_WardId] ON [BedAssignments] ([WardId]);

CREATE INDEX [IX_Beds_BranchId] ON [Beds] ([BranchId]);

CREATE INDEX [IX_Beds_HospitalId_BranchId_Status] ON [Beds] ([HospitalId], [BranchId], [Status]);

CREATE INDEX [IX_Beds_RoomId] ON [Beds] ([RoomId]);

CREATE UNIQUE INDEX [IX_Beds_WardId_BedNumber] ON [Beds] ([WardId], [BedNumber]) WHERE [IsDeleted] = 0;

CREATE INDEX [IX_ClinicalRecords_BranchId] ON [ClinicalRecords] ([BranchId]);

CREATE INDEX [IX_ClinicalRecords_ConsultationId] ON [ClinicalRecords] ([ConsultationId]);

CREATE INDEX [IX_ClinicalRecords_DepartmentId] ON [ClinicalRecords] ([DepartmentId]);

CREATE INDEX [IX_ClinicalRecords_DoctorId] ON [ClinicalRecords] ([DoctorId]);

CREATE INDEX [IX_ClinicalRecords_HospitalId_AdmissionId] ON [ClinicalRecords] ([HospitalId], [AdmissionId]);

CREATE INDEX [IX_ClinicalRecords_HospitalId_DoctorId_CreatedAtUtc] ON [ClinicalRecords] ([HospitalId], [DoctorId], [CreatedAtUtc]);

CREATE INDEX [IX_ClinicalRecords_HospitalId_PatientId_Status] ON [ClinicalRecords] ([HospitalId], [PatientId], [Status]);

CREATE UNIQUE INDEX [IX_ClinicalRecords_HospitalId_RecordNumber] ON [ClinicalRecords] ([HospitalId], [RecordNumber]) WHERE [IsDeleted] = 0;

CREATE INDEX [IX_ClinicalRecords_PatientId] ON [ClinicalRecords] ([PatientId]);

CREATE UNIQUE INDEX [IX_ClinicalRecordVersions_ClinicalRecordId_VersionNumber] ON [ClinicalRecordVersions] ([ClinicalRecordId], [VersionNumber]);

CREATE UNIQUE INDEX [IX_DischargeSummaries_AdmissionId] ON [DischargeSummaries] ([AdmissionId]) WHERE [IsDeleted] = 0;

CREATE INDEX [IX_DischargeSummaries_DoctorId] ON [DischargeSummaries] ([DoctorId]);

CREATE UNIQUE INDEX [IX_DischargeSummaries_HospitalId_SummaryNumber] ON [DischargeSummaries] ([HospitalId], [SummaryNumber]) WHERE [IsDeleted] = 0;

CREATE INDEX [IX_DischargeSummaries_PatientId] ON [DischargeSummaries] ([PatientId]);

CREATE INDEX [IX_EmergencyCases_AssignedDoctorId] ON [EmergencyCases] ([AssignedDoctorId]);

CREATE INDEX [IX_EmergencyCases_BranchId] ON [EmergencyCases] ([BranchId]);

CREATE INDEX [IX_EmergencyCases_DepartmentId] ON [EmergencyCases] ([DepartmentId]);

CREATE INDEX [IX_EmergencyCases_HospitalId_BranchId_TriageCategory_Status] ON [EmergencyCases] ([HospitalId], [BranchId], [TriageCategory], [Status]);

CREATE UNIQUE INDEX [IX_EmergencyCases_HospitalId_EmergencyNumber] ON [EmergencyCases] ([HospitalId], [EmergencyNumber]) WHERE [IsDeleted] = 0;

CREATE INDEX [IX_EmergencyCases_PatientId] ON [EmergencyCases] ([PatientId]);

CREATE INDEX [IX_IpdProgressNotes_AdmissionId_NoteDateUtc] ON [IpdProgressNotes] ([AdmissionId], [NoteDateUtc]);

CREATE INDEX [IX_IpdProgressNotes_DoctorId] ON [IpdProgressNotes] ([DoctorId]);

CREATE INDEX [IX_IpdProgressNotes_PatientId] ON [IpdProgressNotes] ([PatientId]);

CREATE INDEX [IX_MedicationAdministrationRecords_AdmissionId_ScheduledTimeUtc_Status] ON [MedicationAdministrationRecords] ([AdmissionId], [ScheduledTimeUtc], [Status]);

CREATE INDEX [IX_MedicationAdministrationRecords_PatientId] ON [MedicationAdministrationRecords] ([PatientId]);

CREATE INDEX [IX_NursingAssignments_AdmissionId_IsActive] ON [NursingAssignments] ([AdmissionId], [IsActive]);

CREATE INDEX [IX_NursingNotes_AdmissionId_RecordedAtUtc] ON [NursingNotes] ([AdmissionId], [RecordedAtUtc]);

CREATE INDEX [IX_NursingNotes_PatientId] ON [NursingNotes] ([PatientId]);

CREATE INDEX [IX_NursingVitalRecords_AdmissionId_RecordedAtUtc] ON [NursingVitalRecords] ([AdmissionId], [RecordedAtUtc]);

CREATE INDEX [IX_NursingVitalRecords_PatientId] ON [NursingVitalRecords] ([PatientId]);

CREATE INDEX [IX_PatientAllergies_HospitalId_PatientId_IsActive] ON [PatientAllergies] ([HospitalId], [PatientId], [IsActive]);

CREATE INDEX [IX_PatientAllergies_PatientId] ON [PatientAllergies] ([PatientId]);

CREATE INDEX [IX_PrescriptionItems_PrescriptionId] ON [PrescriptionItems] ([PrescriptionId]);

CREATE INDEX [IX_Prescriptions_BranchId] ON [Prescriptions] ([BranchId]);

CREATE INDEX [IX_Prescriptions_ConsultationId] ON [Prescriptions] ([ConsultationId]);

CREATE INDEX [IX_Prescriptions_DepartmentId] ON [Prescriptions] ([DepartmentId]);

CREATE INDEX [IX_Prescriptions_DoctorId] ON [Prescriptions] ([DoctorId]);

CREATE INDEX [IX_Prescriptions_HospitalId_DoctorId_Status] ON [Prescriptions] ([HospitalId], [DoctorId], [Status]);

CREATE INDEX [IX_Prescriptions_HospitalId_PatientId_PrescribedAtUtc] ON [Prescriptions] ([HospitalId], [PatientId], [PrescribedAtUtc]);

CREATE UNIQUE INDEX [IX_Prescriptions_HospitalId_PrescriptionNumber] ON [Prescriptions] ([HospitalId], [PrescriptionNumber]) WHERE [IsDeleted] = 0;

CREATE INDEX [IX_Prescriptions_PatientId] ON [Prescriptions] ([PatientId]);

CREATE INDEX [IX_Rooms_BranchId] ON [Rooms] ([BranchId]);

CREATE INDEX [IX_Rooms_HospitalId] ON [Rooms] ([HospitalId]);

CREATE UNIQUE INDEX [IX_Rooms_WardId_RoomNumber] ON [Rooms] ([WardId], [RoomNumber]) WHERE [IsDeleted] = 0;

CREATE INDEX [IX_TriageAssessments_EmergencyCaseId_AssessedAtUtc] ON [TriageAssessments] ([EmergencyCaseId], [AssessedAtUtc]);

CREATE INDEX [IX_Wards_BranchId] ON [Wards] ([BranchId]);

CREATE INDEX [IX_Wards_DepartmentId] ON [Wards] ([DepartmentId]);

CREATE UNIQUE INDEX [IX_Wards_HospitalId_BranchId_Code] ON [Wards] ([HospitalId], [BranchId], [Code]) WHERE [IsDeleted] = 0;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261211045129_Phase5_ClinicalEmrAndInpatient', N'10.0.16');

COMMIT;
GO


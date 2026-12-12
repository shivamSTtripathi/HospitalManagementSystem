# Database Design Document
## Enterprise Hospital Management System (HMS)

**Database Engine:** Microsoft SQL Server 2025 LocalDB (`(localdb)\MSSQLLocalDB`)  
**Database Name:** `HMS`  
**ORM:** Entity Framework Core 10 (Code First Migrations)  
**Default Timezone / Currency:** UTC stored in DB (`datetime2`); hospital display default `Asia/Kolkata`, currency `INR`.

---

## 1. Engineering Standards & Invariants

1. **Primary Keys:** `Guid` (`uniqueidentifier`, UUIDv7 via `Guid.CreateVersion7()`) for business/identity entities; `bigint` identity (`long`) for append-only audit and diagnostic log tables (`ErrorLogs`, `AuthenticationLogs`, `AuditLogs`).
2. **Monetary & Numeric Precision:** `decimal(18,2)` convention globally configured in `HmsDbContext`.
3. **Timestamps:** All persisted timestamps are UTC (`datetime2`).
4. **Soft Delete & Immutability:** `AppUser`, `AppRole`, `SystemSetting`, `FeatureFlag`, `PermissionGroup`, `Permission`, and scope assignments implement `ISoftDeletable` with global query filters. `AuditLogs` and `AuthenticationLogs` are immutable append-only records.
5. **Concurrency Control:** `RowVersion` (`rowversion`) on concurrency-critical tables.
6. **Non-Destructive Migration Policy:** Existing `HMS` database is never dropped or recreated.

---

## 2. Implemented Tables

### Phase 1 Foundation (`20261210074256_InitialFoundation`)
- `dbo.SystemSettings`
- `dbo.FeatureFlags`
- `dbo.ErrorLogs`
- `dbo.__EFMigrationsHistory`

### Phase 2 Identity & Granular RBAC (`20261210080642_Phase2_IdentityAndRbac`)

| Table | Purpose | Key Constraints & Indexes |
|---|---|---|
| `dbo.Users` | ASP.NET Core Identity user accounts (`AppUser`) | PK `Id`, unique normalized username/email, filtered unique `EmployeeCode`, `RowVersion`, indexes on `UserCategory`, `IsActive` |
| `dbo.Roles` | System (66) & custom hospital roles (`AppRole`) | PK `Id`, unique normalized name, `RowVersion`, indexes on `Category`, `IsSystemRole`, `HospitalId` |
| `dbo.UserRoles` | User-to-role mappings (`AppUserRole`) | Composite PK `(UserId, RoleId)`, FK `UserId -> Users` (Cascade), FK `RoleId -> Roles` (Restrict), `HospitalId`, `AssignedAtUtc`, `AssignedBy` |
| `dbo.UserClaims`, `dbo.UserLogins`, `dbo.UserTokens`, `dbo.RoleClaims` | Standard ASP.NET Core Identity stores | FKs to `Users` and `Roles` |
| `dbo.PermissionGroups` | Module groupings for the RBAC matrix | PK `Id`, filtered unique `Code` |
| `dbo.Permissions` | Granular `Module.Resource.Action` permissions | PK `Id`, filtered unique `Code`, FK `PermissionGroupId -> PermissionGroups` (Restrict), index on `Module` |
| `dbo.RolePermissions` | Role-to-permission mappings | PK `Id`, unique `(RoleId, PermissionId)`, FKs to `Roles` and `Permissions` (Cascade) |
| `dbo.UserPermissions` | User-specific explicit grants/denies (`IsGranted`) | PK `Id`, index on `(UserId, PermissionId, HospitalId)`, FKs to `Users` and `Permissions` |
| `dbo.UserHospitalAssignments` | Hospital tenant assignments per user | PK `Id`, filtered unique `(UserId, HospitalId)`, index on `HospitalId`, FK `UserId -> Users` (Phase 3 will add FK to `Hospitals`) |
| `dbo.UserBranchAssignments` | Branch scope assignments per user | PK `Id`, filtered unique `(UserId, BranchId)`, indexes on `HospitalId`, `BranchId`, FK `UserId -> Users` (Phase 3 will add FK to `Branches`) |
| `dbo.UserDepartmentAssignments` | Department scope assignments per user | PK `Id`, filtered unique `(UserId, DepartmentId)`, indexes on `HospitalId`, `DepartmentId`, FK `UserId -> Users` (Phase 3 will add FK to `Departments`) |
| `dbo.RefreshTokens` | SHA-256 hashes of rotating JWT refresh tokens | PK `Id`, unique `TokenHash`, indexes on `UserId`, `FamilyId`, `ExpiresAtUtc`, FK `UserId -> Users` |
| `dbo.AuthenticationLogs` | Immutable sign-in, lockout, logout, & token lifecycle logs | Identity `bigint` PK `Id`, indexes on `CreatedAtUtc`, `UserId`, `EventType`, `IsSuccess` |
| `dbo.AuditLogs` | Immutable security & administrative audit trail | Identity `bigint` PK `Id`, indexes on `CreatedAtUtc`, `ActorUserId`, `HospitalId`, `Module`, `Action`, `Status` |

---

### Phase 3 Hospital Foundation (`20261210094748_Phase3_HospitalFoundation`)

| Table | Purpose | Key Constraints & Indexes |
|---|---|---|
| `dbo.MasterDataCategories` | Reference lookup categories (10 seeded) | PK `Id`, filtered unique `Code`, `RowVersion` |
| `dbo.MasterDataValues` | Configurable lookup values per category/hospital | PK `Id`, index `(CategoryId, HospitalId, Code)`, FK `CategoryId -> MasterDataCategories` (Restrict) |
| `dbo.NumberSequences` | Transactional counters with SQL `UPDLOCK, HOLDLOCK` concurrency | PK `Id`, filtered unique `(HospitalId, SequenceType, ScopeKey)`, `RowVersion` |
| `dbo.Hospitals` | Multi-hospital organizations with timezone/currency config | PK `Id`, filtered unique `Code`, `RowVersion` |
| `dbo.HospitalBranches` | Physical branches belonging to a hospital | PK `Id`, filtered unique `(HospitalId, Code)`, FK `HospitalId -> Hospitals` (Restrict) |
| `dbo.Departments` | Hospital/branch clinical & support departments | PK `Id`, filtered unique `(HospitalId, BranchId, Code)`, FKs to `Hospitals` & `HospitalBranches` (Restrict) |
| `dbo.Doctors` | Doctor directory profiles with license & fee info | PK `Id`, filtered unique `(HospitalId, DoctorCode)`, `(HospitalId, MedicalRegistrationNumber)`, `(HospitalId, UserId)` |
| `dbo.DoctorDepartments` | Doctor-to-department/branch mappings | PK `Id`, filtered unique `(DoctorId, DepartmentId)`, FKs to `Doctors`, `Departments`, `HospitalBranches` |
| `dbo.Staff` | Non-doctor staff profiles optionally linked to `Users` | PK `Id`, filtered unique `(HospitalId, StaffCode)`, `(HospitalId, UserId)` |
| `dbo.Patients` | Core patient registry with MRN & DPDP consent capture | PK `Id`, filtered unique `(HospitalId, RegistrationNumber)`, indexes `(HospitalId, ContactNumber)`, `(HospitalId, FullName)` |
| `dbo.PatientAddresses` | Normalized patient residential addresses | PK `Id`, FK `PatientId -> Patients` |
| `dbo.PatientContacts` | Emergency & next-of-kin patient contacts | PK `Id`, FK `PatientId -> Patients` |
| `dbo.PatientDuplicateReviews` | Audited manual review queue for potential duplicates | PK `Id`, FKs `PrimaryPatientId`, `CandidatePatientId -> Patients` |

### Phase 4 OPD & Appointments (`20261210100529_Phase4_OpdAndAppointments`)

| Table | Purpose | Key Constraints & Indexes |
|---|---|---|
| `dbo.DoctorAvailabilities` | Weekly consultation windows & breaks per branch/doctor | PK `Id`, index `(HospitalId, BranchId, DoctorId, DayOfWeek, IsActive)`, FKs with `Restrict` |
| `dbo.DoctorUnavailablePeriods` | Doctor leave, holiday, or block periods stored in UTC | PK `Id`, index `(HospitalId, DoctorId, StartDateTimeUtc, EndDateTimeUtc)` |
| `dbo.Appointments` | Outpatient bookings with local schedule + UTC instants | PK `Id`, filtered unique `(HospitalId, AppointmentNumber)`, double-booking unique guard `(DoctorId, AppointmentDate, StartTime) WHERE [IsDeleted] = 0 AND [Status] <> 6 AND [Status] <> 7` |
| `dbo.AppointmentStatusHistories` | Immutable status transition trail per appointment | PK `Id`, index `(AppointmentId, ChangedAtUtc)`, FK `AppointmentId -> Appointments` |
| `dbo.OpdRegistrations` | Appointment check-in or walk-in outpatient visits | PK `Id`, filtered unique `(HospitalId, OpdNumber)`, unique `AppointmentId` (active), active patient-doctor-date unique guard `(HospitalId, PatientId, DoctorId, VisitDate) WHERE [IsDeleted] = 0 AND [Status] <> 4 AND [Status] <> 5` |
| `dbo.OpdQueues` | Daily waiting queue tokens per hospital/branch/doctor/date | PK `Id`, filtered unique `OpdRegistrationId`, filtered unique `(HospitalId, BranchId, DoctorId, QueueDate, TokenNumber)` |
| `dbo.OpdQueueHistories` | Immutable token status history (`Waiting` → `Called` → `Skipped` → `InConsultation` → `Completed`) | PK `Id`, index `(OpdQueueId, ChangedAtUtc)` |
| `dbo.Consultations` | OPD clinical workspace (`Draft` / `Completed` locked) | PK `Id`, filtered unique `(HospitalId, ConsultationNumber)`, unique `OpdRegistrationId`, clinical indexes by patient & doctor |
| `dbo.ConsultationVitals` | Captured vital signs linked 1:1 to a consultation | PK `Id`, filtered unique `ConsultationId`, decimal precision `(5,2)` / `(6,2)` |

### Phase 5 Clinical EMR & Inpatient (`20261211045129_Phase5_ClinicalEmrAndInpatient`)

| Table | Purpose | Key Constraints & Indexes |
|---|---|---|
| `dbo.PatientAllergies` | Documented patient drug/food/environmental allergies | PK `Id`, index `(HospitalId, PatientId, IsActive)`, FKs with `Restrict` |
| `dbo.ClinicalRecords` | Versioned EMR headers (`Draft` / `Signed` / `Locked` / `Amended`) | PK `Id`, filtered unique `(HospitalId, RecordNumber)`, indexes by Patient/Doctor/Admission |
| `dbo.ClinicalRecordVersions` | Immutable historical snapshots (`v1..vN`) preserving every signed/amended revision | PK `Id`, unique `(ClinicalRecordId, VersionNumber)`, FK `ClinicalRecordId -> ClinicalRecords` (`Restrict`) |
| `dbo.Prescriptions` | Allergy-screened electronic prescriptions (`Draft` / `Approved` / `Cancelled`) | PK `Id`, filtered unique `(HospitalId, PrescriptionNumber)`, indexes by Patient/Doctor |
| `dbo.PrescriptionItems` | Individual prescribed medication lines (dose, route, frequency, duration, qty) | PK `Id`, index `PrescriptionId`, FK `PrescriptionId -> Prescriptions` (`Restrict`) |
| `dbo.Wards` | Hospital/branch inpatient wards with capacity metadata | PK `Id`, filtered unique `(HospitalId, BranchId, Code)` |
| `dbo.Rooms` | Rooms inside wards with daily room charges (`decimal(18,2)`) | PK `Id`, filtered unique `(WardId, RoomNumber)` |
| `dbo.Beds` | Physical beds protected by `RowVersion` & status lifecycle | PK `Id`, filtered unique `(WardId, BedNumber)`, index `(HospitalId, BranchId, Status)` |
| `dbo.Admissions` | Inpatient (IPD) admissions lifecycle & clinical assignments | PK `Id`, filtered unique `(HospitalId, AdmissionNumber)`, unique active admission guard `(HospitalId, PatientId) WHERE [IsDeleted] = 0 AND [Status] <> 7 AND [Status] <> 8` |
| `dbo.BedAssignments` | Bed allocation/transfer trail with concurrency lock guard | PK `Id`, filtered unique `BedId WHERE [IsDeleted] = 0 AND [IsCurrent] = 1` (prevents double allocation) |
| `dbo.IpdProgressNotes` | Daily inpatient physician round notes | PK `Id`, index `(AdmissionId, NoteDateUtc)` |
| `dbo.DischargeSummaries` | Multi-clearance discharge checklist (`Doctor`, `Nursing`, `Pharmacy`, `Billing`) & summary | PK `Id`, filtered unique `AdmissionId`, filtered unique `(HospitalId, SummaryNumber)` |
| `dbo.NursingAssignments` | Nurse shift assignments per inpatient admission | PK `Id`, index `(AdmissionId, IsActive)` |
| `dbo.NursingVitalRecords` | Inpatient nursing vitals, intake/output chart, pain & fall-risk records | PK `Id`, index `(AdmissionId, RecordedAtUtc)`, decimal `(5,2)` vitals |
| `dbo.NursingNotes` | Nursing care, observation, and shift handover notes | PK `Id`, index `(AdmissionId, RecordedAtUtc)` |
| `dbo.MedicationAdministrationRecords` | Inpatient MAR medication schedules & execution log | PK `Id`, index `(AdmissionId, ScheduledTimeUtc, Status)` |
| `dbo.EmergencyCases` | Emergency department triage queue & disposition state | PK `Id`, filtered unique `(HospitalId, EmergencyNumber)`, triage board index `(HospitalId, BranchId, TriageCategory, Status)` |
| `dbo.TriageAssessments` | Repeat/initial emergency triage vitals & AVPU assessments | PK `Id`, index `(EmergencyCaseId, AssessedAtUtc)`, decimal `(5,2)` vitals |

**Total Verified Tables in `HMS` LocalDB:** `116` (`115` domain/application tables + `dbo.__EFMigrationsHistory`).

### Phase 6 Diagnostics: LIS & Radiology (`20261211053423_Phase6_LabAndRadiology`)

| Table | Purpose | Key Constraints & Indexes |
|---|---|---|
| `dbo.LabTestMasters` | Hospital lab assay catalog with pricing & normal/critical ranges | PK `Id`, filtered unique `(HospitalId, Code)`, decimal `(12,3)` limits |
| `dbo.LabTestProfiles` | Reusable multi-test diagnostic panels/profiles | PK `Id`, filtered unique `(HospitalId, ProfileCode)` |
| `dbo.LabTestProfileItems` | Profile-to-test mapping lines | PK `Id`, unique `(LabTestProfileId, LabTestMasterId)`, FKs `Restrict` |
| `dbo.LabOrders` | Lab orders scoped to hospital/branch/department/patient/doctor | PK `Id`, filtered unique `(HospitalId, OrderNumber)`, priority/status index |
| `dbo.LabOrderItems` | Individual ordered tests, specimen barcodes, results & two-tier approvals | PK `Id`, filtered unique `(HospitalId, Barcode) WHERE [IsDeleted] = 0 AND [Barcode] IS NOT NULL` |
| `dbo.LabCriticalAlerts` | Auto-generated critical range alerts awaiting clinician acknowledgment | PK `Id`, index `(HospitalId, IsAcknowledged, TriggeredAtUtc)` |
| `dbo.RadiologyServiceMasters` | Imaging procedure & modality master catalog | PK `Id`, filtered unique `(HospitalId, Code)` |
| `dbo.RadiologyOrders` | Diagnostic imaging orders with accession number & DICOM/PACS refs | PK `Id`, filtered unique `(HospitalId, OrderNumber)` & `(HospitalId, AccessionNumber)` |
| `dbo.RadiologyReports` | Structured radiology reports (`Draft` -> `Verified` -> `Approved` lock) | PK `Id`, filtered unique `RadiologyOrderId` & `(HospitalId, ReportNumber)` |

### Phase 7 Pharmacy & Inventory (`20261212055544_Phase7_PharmacyAndInventory`)

| Table | Purpose | Key Constraints & Indexes |
|---|---|---|
| `dbo.Medicines` | Medicine catalog with generic name, MRP, Rx flag & reorder threshold | PK `Id`, filtered unique `(HospitalId, Code)`, FKs `Restrict` |
| `dbo.MedicineBatches` | Physical lots with batch #, expiry date, `AvailableQuantity` & prices | PK `Id`, filtered unique `(BranchId, MedicineId, BatchNumber)`, index `ExpiryDate`, `RowVersion` |
| `dbo.PharmacySales` | Prescription dispense & OTC sale headers | PK `Id`, filtered unique `(HospitalId, SaleNumber)`, FKs to `Patient`, `Prescription` |
| `dbo.PharmacySaleItems` | Batch-allocated sale line items tracking `ReturnedQuantity` | PK `Id`, FKs to `PharmacySales`, `Medicines`, `MedicineBatches` (`Restrict`) |
| `dbo.PharmacyReturns` | Audited patient return transactions with restock flag & refund total | PK `Id`, filtered unique `(HospitalId, ReturnNumber)`, FK `PharmacySaleId` |
| `dbo.PharmacyReturnItems` | Line-level returned quantities & refunds | PK `Id`, FK `PharmacyReturnId`, `PharmacySaleItemId` (`Restrict`) |
| `dbo.PharmacyStockLedgers` | Immutable pharmacy batch stock movement audit ledger | PK `Id`, index `(HospitalId, BranchId, MedicineId, OccurredAtUtc)` |
| `dbo.Suppliers` | Approved vendor registry with payment terms & tax info | PK `Id`, filtered unique `(HospitalId, Code)` |
| `dbo.InventoryItems` | Consumable/medical item definitions & reorder thresholds | PK `Id`, filtered unique `(HospitalId, Code)` |
| `dbo.InventoryStockBalances` | Branch-level live `QuantityOnHand` guarded by `RowVersion` | PK `Id`, filtered unique `(HospitalId, BranchId, InventoryItemId)` |
| `dbo.StockRequisitions` | Department requisitions with approval lifecycle | PK `Id`, filtered unique `(HospitalId, RequisitionNumber)` |
| `dbo.StockRequisitionItems` | Requisition line quantities (`Requested`, `Approved`, `Issued`) | PK `Id`, FKs to `StockRequisitions`, `InventoryItems` |
| `dbo.PurchaseOrders` | Supplier procurement orders (`Draft` -> `Approved` -> `PartiallyReceived`/`Received`) | PK `Id`, filtered unique `(HospitalId, OrderNumber)`, FK `SupplierId` |
| `dbo.PurchaseOrderItems` | PO lines tracking `OrderedQuantity`, `ReceivedQuantity` & cost | PK `Id`, FKs to `PurchaseOrders`, `InventoryItems` |
| `dbo.GoodsReceiptNotes` | GRN headers against approved POs | PK `Id`, filtered unique `(HospitalId, GrnNumber)`, FK `PurchaseOrderId` |
| `dbo.GoodsReceiptItems` | Received item lot/expiry/quantity lines posted by GRN | PK `Id`, FKs to `GoodsReceiptNotes`, `PurchaseOrderItems`, `InventoryItems` |
| `dbo.StockMovementLedgers` | Immutable general inventory stock receipt, issue & adjustment ledger | PK `Id`, index `(HospitalId, BranchId, InventoryItemId, OccurredAtUtc)` |

### Phase 8 Billing, Insurance & Accounts (`20261212063731_Phase8_BillingInsuranceAndAccounts`)

| Table | Purpose | Key Constraints & Indexes |
|---|---|---|
| `dbo.TaxConfigurations` | Hospital/category tax rules (`GST` / `VAT` / `Service Tax`) | PK `Id`, filtered unique `(HospitalId, Code)`, `decimal(6,3)` |
| `dbo.BillingPackages` | Bundled multi-service tariff packages | PK `Id`, filtered unique `(HospitalId, Code)`, FK `TaxConfigurationId` |
| `dbo.BillingPackageItems` | Component allocations inside a package | PK `Id`, FK `BillingPackageId` (`Restrict`) |
| `dbo.Invoices` | OPD/IPD/Lab/Radiology/Pharmacy/Package billing headers & balances | PK `Id`, filtered unique `(HospitalId, InvoiceNumber)`, `RowVersion`, FKs `Restrict` |
| `dbo.InvoiceItems` | Charge lines with tax & approved discount breakdown | PK `Id`, FK `InvoiceId` (`Restrict`) |
| `dbo.PatientDeposits` | Patient advance security deposit wallets | PK `Id`, filtered unique `(HospitalId, DepositNumber)`, `RowVersion` |
| `dbo.PaymentTransactions` | Multi-tender receipts, deposit applications & refund vouchers | PK `Id`, filtered unique `(HospitalId, ReceiptNumber)`, `RowVersion` |
| `dbo.InsuranceProviders` | Empaneled insurers, TPAs & corporate payers | PK `Id`, filtered unique `(HospitalId, Code)` |
| `dbo.PatientInsurancePolicies` | Patient health policy limits, copay %, validity & verification status | PK `Id`, filtered unique `(HospitalId, PatientId, PolicyNumber)` |
| `dbo.InsuranceClaims` | Pre-auth & claim adjudication lifecycle (`Submitted` -> `Settled`) | PK `Id`, filtered unique `(HospitalId, ClaimNumber)`, `RowVersion` |
| `dbo.Accounts` | Hospital Chart of Accounts (`Asset`, `Liability`, `Equity`, `Revenue`, `Expense`) | PK `Id`, filtered unique `(HospitalId, Code)` |
| `dbo.JournalEntries` | Immutable balanced double-entry accounting journal headers | PK `Id`, filtered unique `(HospitalId, JournalNumber)` |
| `dbo.JournalEntryLines` | Individual debit/credit postings (`AccountId`, `DebitAmount`, `CreditAmount`) | PK `Id`, FKs `JournalEntryId`, `AccountId` (`Restrict`) |

### Phase 9 Operational Modules, Telemedicine & Patient Portal (`20261212065818_Phase9_OperationalModules`)

| Table | Purpose | Key Constraints & Indexes |
|---|---|---|
| `dbo.OperatingTheatres` | OT suites with specialty & availability status | PK `Id`, filtered unique `(BranchId, Code)`, `RowVersion` |
| `dbo.SurgerySchedules` | Scheduled surgeries with pre-op checklist/consent flags & operative findings | PK `Id`, filtered unique `(HospitalId, SurgeryNumber)`, overlap index `(OperatingTheatreId, ScheduledStartUtc, ScheduledEndUtc)` |
| `dbo.BloodDonors` | Voluntary blood donor registry & donation eligibility | PK `Id`, filtered unique `(HospitalId, DonorNumber)` |
| `dbo.BloodBagInventories` | Blood bag inventory with component type, expiry & screening quarantine state | PK `Id`, filtered unique `(HospitalId, BagNumber)`, index `(HospitalId, BranchId, BloodGroup, Status, ExpiryDate)` |
| `dbo.BloodTransfusionRecords` | Cross-match verified blood bag issue & transfusion log | PK `Id`, filtered unique `(HospitalId, IssueNumber)`, FKs `Restrict` |
| `dbo.StaffLeaveRequests` | Employee leave applications & approval decisions | PK `Id`, index `(HospitalId, StaffMemberId, StartDate)` |
| `dbo.SalaryStructures` | Active employee salary allowances & deductions | PK `Id`, filtered unique `(HospitalId, StaffMemberId)`, `(18,2)` decimals |
| `dbo.PayrollRuns` | Monthly hospital payroll execution batches | PK `Id`, filtered unique `(HospitalId, PayrollNumber)` |
| `dbo.Payslips` | Generated employee monthly payslips with unpaid leave prorating | PK `Id`, FKs `PayrollRunId`, `StaffMemberId` (`Restrict`) |
| `dbo.AmbulanceVehicles` | Ambulance transport fleet registry & odometer tracking | PK `Id`, filtered unique `(HospitalId, VehicleNumber)` |
| `dbo.AmbulanceTrips` | Dispatch & completion logs updating fleet status & mileage | PK `Id`, filtered unique `(HospitalId, TripNumber)` |
| `dbo.FacilityEquipments` | Biomedical equipment inventory & preventive maintenance schedule | PK `Id`, filtered unique `(HospitalId, AssetCode)` |
| `dbo.MaintenanceTickets` | Equipment repair tickets synced with equipment maintenance status | PK `Id`, filtered unique `(HospitalId, TicketNumber)` |
| `dbo.BiomedicalWasteLogs` | Regulated biomedical waste collection manifests & weights (`decimal(10,2)`) | PK `Id`, filtered unique `(HospitalId, ManifestNumber)` |
| `dbo.TelemedicineSessions` | Virtual consultation schedule, provider room URL & patient consent state | PK `Id`, filtered unique `(HospitalId, SessionNumber)` |
| `dbo.PatientFeedbacks` | Authenticated patient portal satisfaction ratings & comments | PK `Id`, index `(HospitalId, PatientId, SubmittedAtUtc)` |

---

## 3. Target Future Schema (Phases 10–11)
- **Phases 10–11:** Cross-role dashboards, Excel/PDF/Print reporting, SignalR alerts, and final QA hardening & deployment docs.

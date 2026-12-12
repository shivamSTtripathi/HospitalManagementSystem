# Implementation Progress
## Enterprise Hospital Management System (HMS)

**Current Status:** Phase 9 Complete (Awaiting Approval to Start Phase 10 – Dashboards, Reports, SignalR & Exports)  
**Last Updated:** 2026-12-12  

---

## Phase 1: Foundation — COMPLETED
- Clean Architecture 6-project solution (`HMS.Domain`, `HMS.Application`, `HMS.Infrastructure`, `HMS.API`, `HMS.Web`, `HMS.Tests`).
- Connected to SQL Server LocalDB `HMS` (`(localdb)\MSSQLLocalDB`) without dropping or recreating the database.
- Applied migration `20261210074256_InitialFoundation` (`SystemSettings`, `FeatureFlags`, `ErrorLogs`, `__EFMigrationsHistory`).
- Configured Serilog, correlation IDs, centralized exception handling, Swagger/OpenAPI v1, API versioning, and health checks.

---

## Phase 2: Identity & Granular RBAC — COMPLETED
- Applied EF Core migration `20261210080642_Phase2_IdentityAndRbac` (`Users`, `Roles`, `UserRoles`, `PermissionGroups`, `Permissions`, `RolePermissions`, `UserPermissions`, Scope Assignments, `RefreshTokens`, `AuthenticationLogs`, `AuditLogs`).
- Verified all `66` mandatory system roles, separate portal logins (`/SuperAdmin/Login`, `/Admin/Login`, `/Staff/Login`, `/Patient/Login`), 4 dynamic DB dashboards, JWT + rotating SHA-256 refresh tokens with reuse detection, HTTP-only cookie auth + CSRF protection, Interactive Permission Matrix UI, and one-time `--provision-super-admin` CLI setup.

---

## Phase 3: Hospital Foundation — COMPLETED

### Database & Migrations
- Created and applied EF Core migration `20261210094748_Phase3_HospitalFoundation` and generated idempotent [Phase3_HospitalFoundation.sql](scripts/database/Phase3_HospitalFoundation.sql).
- Tables added: `MasterDataCategories`, `MasterDataValues`, `NumberSequences`, `Hospitals`, `HospitalBranches`, `Departments`, `Doctors`, `DoctorDepartments`, `Staff`, `Patients`, `PatientAddresses`, `PatientContacts`, `PatientDuplicateReviews`.
- Seeded idempotently: `10` system master data categories and `80` reference lookup values (`MasterDataSeeder`).

### Capabilities Delivered
- Multi-hospital, branch, and department registration, filtering, activation/deactivation, and scope isolation.
- Doctor & staff directory management with license/code uniqueness, department/branch assignments, and optional existing-user linking (preventing duplicate user accounts).
- Patient registry with atomic `NumberSequenceService` MRN generation, derived age calculation, DPDP privacy consent tracking, duplicate candidate detection, and non-destructive manual duplicate review resolution (`PatientDuplicateReviews`).
- Granular permissions (`Hospitals.*`, `Branches.*`, `Departments.*`, `Doctors.*`, `Staff.*`, `MasterData.*`, `Patients.Patient.Manage`) + full `/api/v1/` endpoints and MVC UI screens.

---

## Phase 4: OPD & Appointments — COMPLETED

### Database & Migrations
- Created and applied EF Core migration `20261210100529_Phase4_OpdAndAppointments` and generated idempotent [Phase4_OpdAndAppointments.sql](scripts/database/Phase4_OpdAndAppointments.sql).
- Tables added: `DoctorAvailabilities`, `DoctorUnavailablePeriods`, `Appointments`, `AppointmentStatusHistories`, `OpdRegistrations`, `OpdQueues`, `OpdQueueHistories`, `Consultations`, `ConsultationVitals`.
- Added filtered SQL unique indexes preventing concurrent double-booking (`(DoctorId, AppointmentDate, StartTime)`), duplicate active OPD visits (`(HospitalId, PatientId, DoctorId, VisitDate)`), duplicate queue tokens (`(HospitalId, BranchId, DoctorId, QueueDate, TokenNumber)`), and duplicate consultations per OPD registration.
- Upgraded `NumberSequenceService` with SQL Server `WITH (UPDLOCK, HOLDLOCK)` inside serializable transactions and added `HmsTransactionExecutor` with deadlock/optimistic-concurrency retry & unique constraint `409 Conflict` mapping.

### Capabilities Delivered
- **Doctor Availability & Leave:** Weekly branch-scoped schedules, break windows, leave/holiday UTC periods converted via hospital `TimeZoneId` (`Asia/Kolkata`), overlap prevention, and discrete real-time slot computation.
- **Appointments:** Booking with server-side conflict prevention (availability window, break, leave, doctor branch/dept authorization, active doctor/patient checks, concurrent double-booking prevention), Confirm, Arrived, No-Show, Cancel with reason, and audited Reschedule (`RescheduledFromAppointmentId`) without overwriting history, plus weekly Calendar and cascading AJAX Booking UI.
- **OPD & Queue Management:** Appointment check-in and Walk-in registration generating unique `OPD` numbers and atomic sequential queue tokens, Call Next, Start Consultation, Skip, Requeue, Cancel, queue status history, and SignalR real-time hub `/hubs/opd-queue` with safe refresh fallback.
- **Foundational OPD Consultations:** Clinical consultation workspace (`Draft` → `Completed` locked) with 8-parameter vitals capture, preliminary diagnosis, doctor notes, and patient consultation history strictly protected by clinical permissions and hospital/branch/department isolation.

### Live Verification Summary
- `dotnet build HMS.sln --no-restore -p:UseSharedCompilation=false -m:1`: **0 Warning(s), 0 Error(s)**
- `dotnet test HMS.sln --no-build`: **29/29 Passed** (Unit tests for Phases 1–4 + isolated LocalDB integration suites including concurrent booking and concurrent queue token generation)
- Live `HMS` LocalDB verified: `4` migrations applied, `43` tables, `66` roles, `23` permission groups, `140` permissions, `635` role-permission mappings, `10` master categories, `80` lookup values, `0` hardcoded/fake operational records.
- Live Swagger v1 & `HMS.Web` route probes verified (`200 OK` on health/Swagger/login portals; `302` challenge on unauthenticated protected routes).

---

## Upcoming Phases
- **Phase 10:** Cross-Role Dashboards, Real-Time Reports, SignalR & PDF/Excel Exports (Pending User Review and Explicit Approval)

### Development Sample Data Seeding (Pre-Phase 10 Verification)
- Added strictly Development-gated `DevelopmentSampleDataSeeder` and `dotnet run --project src\HMS.API -- --seed-dev-data` CLI command (blocked in Staging/Production).
- Preserved all `66` mandatory roles and all existing credentials in `HMS_Role_Test_Credentials.xlsx`; enriched `TEST01` (`MAIN` & `EAST` branches, `14` departments), secondary `APEX02` hospital, `1` custom hospital role (`Clinical Quality Coordinator`), branch/department assignments across staff roles (`59` hospital, `59` branch, `57` department assignments), `6` linked Doctors, `10` linked Staff profiles, and `8` Patients (linking `MRN-1001` Aarav Sharma to `patient@hms.local`).
- Populated end-to-end sample data across Phases 3–9 (`36` doctor availability slots, `8` appointments, `5` OPD registrations & queues, `3` consultations, `2` clinical EMR records, `2` prescriptions, `3` wards / `12` beds / `3` IPD admissions / `2` ER cases, `5` lab tests & `3` lab orders with `1` unacknowledged critical alert, `4` radiology services & `2` orders with `1` report, `5` medicines & `5` batches including expiring-soon & expired alerts, `3` inventory items / `2` POs / `1` GRN, `3` invoices, `1` advance deposit, `3` payment receipts, `2` insurance claims, `9` GL accounts & `4` balanced journals, `2` OTs & `2` surgeries, `2` blood donors & `3` bags & `1` transfusion, `4` salary structures & `1` payroll run, `2` ambulances & `2` trips, `2` equipments & `2` maintenance tickets, `2` biomedical waste logs, `2` telemedicine sessions, `2` feedbacks, and `13` audit logs).
- Verified `47/47` unit and isolated LocalDB integration tests passing and verified live running API/Web portal logins against `HMS` LocalDB.

---

## Phase 9: OT, Blood Bank, HR & Payroll, Ambulance, Maintenance, Telemedicine & Patient Portal — COMPLETED

### Database & Migrations
- Created and applied EF Core migration `20261212065818_Phase9_OperationalModules` and generated [Phase9_OperationalModules.sql](scripts/database/Phase9_OperationalModules.sql).
- Added 16 normalized Phase 9 tables (`OperatingTheatres`, `SurgerySchedules`, `BloodDonors`, `BloodBagInventories`, `BloodTransfusionRecords`, `StaffLeaveRequests`, `SalaryStructures`, `PayrollRuns`, `Payslips`, `AmbulanceVehicles`, `AmbulanceTrips`, `FacilityEquipments`, `MaintenanceTickets`, `BiomedicalWasteLogs`, `TelemedicineSessions`, `PatientFeedbacks`) using `DeleteBehavior.Restrict`, `RowVersion`, and filtered unique constraints.
- Seeded idempotently: `5` new permission groups (`OPERATION_THEATRE`, `BLOOD_BANK`, `AMBULANCE`, `FACILITY`, `TELEMEDICINE`, `32` total) and `+14` permissions (`197` total, `1,117` `RolePermission` mappings), plus `+2` master categories (`BLOOD_COMPONENT`, `AMBULANCE_TYPE`, `22` total) and `+9` lookup values (`162` total).

### Capabilities Delivered
- **Operation Theatre:** Suite registry, conflict-free surgery scheduling (`409` on OT slot overlaps), mandatory Pre-Op Safety Checklist & signed Consent gate (`409` before start), intraoperative findings, and OT release on completion.
- **Blood Bank:** Donor registry, quarantined bag collection, infectious screening gating (`SafeCleared` / `ReactiveQuarantined`), non-expired check, and mandatory `Compatible` cross-match transfusion issue.
- **HR & Payroll:** Leave request/approval workflow, compensation structure setup, and monthly payroll run automatically prorating approved `Unpaid` leave days into per-staff payslips.
- **Ambulance, Maintenance & Biomedical Waste:** Emergency ambulance fleet dispatch (`409` if `OnTrip`) with odometer mileage updates, biomedical asset repair tickets syncing equipment status, and regulated `BMW-` waste manifest tracking.
- **Telemedicine & Self-Scoped Patient Portal:** Pluggable `ITelemedicineProviderAdapter` (`DefaultTelemedicineProviderAdapter`), consent-gated virtual consultations, and strictly user-isolated Patient Portal (`Patient.UserId == UserGuidId`) exposing own appointments, Rx, approved labs/radiology, invoices, telemed consents, and feedback.

### Live Verification Summary
- `dotnet build HMS.sln --no-restore -p:UseSharedCompilation=false -m:1`: **0 Warning(s), 0 Error(s)**
- `dotnet test HMS.sln --no-build --logger "console;verbosity=normal"`: **47/47 Passed** (`28` unit tests + `19` isolated LocalDB integration suites)
- Live `HMS` LocalDB verified: `9` migrations applied, `116` base tables, `66` roles, `32` permission groups, `197` permissions, `1,117` role-permission mappings, `22` master categories, `162` lookup values.
- Live Swagger v1 (`799,858` bytes, `28` Phase 9 paths) & `HMS.Web` routes (`/OperationTheatre`, `/BloodBank`, `/HrPayroll`, `/FacilityOperations`, `/Telemedicine`, `/Patient/Portal`) verified.

---

## Phase 8: Billing, Insurance & Accounts — COMPLETED

### Database & Migrations
- Created and applied EF Core migration `20261212063731_Phase8_BillingInsuranceAndAccounts` and generated [Phase8_BillingInsuranceAndAccounts.sql](scripts/database/Phase8_BillingInsuranceAndAccounts.sql).
- Added 13 normalized Phase 8 tables (`TaxConfigurations`, `BillingPackages`, `BillingPackageItems`, `Invoices`, `InvoiceItems`, `PatientDeposits`, `PaymentTransactions`, `InsuranceProviders`, `PatientInsurancePolicies`, `InsuranceClaims`, `Accounts`, `JournalEntries`, `JournalEntryLines`) using `DeleteBehavior.Restrict`, `(18,2)` decimals, `RowVersion`, and filtered unique constraints.
- Seeded idempotently: `1` new permission group (`ACCOUNTS`, `27` total) and `+6` permissions (`183` total, `1,044` `RolePermission` mappings separating `Billing Executive`, `Cashier`, `Finance Manager`, `Accountant`, `Insurance Coordinator`, `TPA Executive`, `Claims Manager`, `Insurance Reviewer`) plus `+2` master categories (`PAYMENT_METHOD`, `INSURANCE_PROVIDER_TYPE`, `20` total) and `+11` lookup values (`153` total).

### Capabilities Delivered
- **Hospital Billing, Packages, Deposits & Refunds:** Tax rate & package configuration, manual & auto-generated encounter invoices (OPD, IPD Bed Days, Lab, Radiology, Pharmacy), permission-gated discount approval (`Billing.Discount.Approve`), advance deposits, multi-tender payments blocking overpayment (`409`), and authorized refund vouchers (`Billing.Refund.Approve`).
- **Insurance & TPA Claims:** Insurer/TPA registry, patient policy enrollment & verification gates (blocking claims on unverified/expired/over-limit policies), pre-authorization (`PreAuthCode`), query handling, claim approval, rejection, and payout settlement auto-crediting linked invoices.
- **Chart of Accounts & Double-Entry General Ledger:** Standard hospital Chart of Accounts auto-initialization (`1000`..`5000`), automated balanced GL journal postings triggered atomically on Invoice approval, cancellation, advance deposit, receipt, refund, and insurance settlement, strict `TotalDebit == TotalCredit` validation on manual entries, immutable posted journals, and live database-driven Trial Balance, P&L, and Balance Sheet reports.

### Live Verification Summary
- `dotnet build HMS.sln --no-restore -p:UseSharedCompilation=false -m:1`: **0 Warning(s), 0 Error(s)**
- `dotnet test HMS.sln --no-build --logger "console;verbosity=normal"`: **44/44 Passed** (`26` unit tests + `18` isolated LocalDB integration suites)
- Live `HMS` LocalDB verified: `8` migrations applied, `100` base tables, `66` roles, `27` permission groups, `183` permissions, `1,044` role-permission mappings, `20` master categories, `153` lookup values.
- Live Swagger v1 (`699,300` bytes, `27` Phase 8 Billing/Insurance/Accounts paths) & `HMS.Web` routes (`/Billing`, `/Billing/Configuration`, `/Insurance`, `/Accounts`) verified.

---

## Phase 7: Pharmacy & Inventory — COMPLETED

### Database & Migrations
- Created and applied EF Core migration `20261212055544_Phase7_PharmacyAndInventory` and generated [Phase7_PharmacyAndInventory.sql](scripts/database/Phase7_PharmacyAndInventory.sql).
- Added 17 normalized Phase 7 tables (`Medicines`, `MedicineBatches`, `PharmacySales`, `PharmacySaleItems`, `PharmacyReturns`, `PharmacyReturnItems`, `PharmacyStockLedgers`, `Suppliers`, `InventoryItems`, `InventoryStockBalances`, `StockRequisitions`, `StockRequisitionItems`, `PurchaseOrders`, `PurchaseOrderItems`, `GoodsReceiptNotes`, `GoodsReceiptItems`, `StockMovementLedgers`) with `DeleteBehavior.Restrict`, `(18,2)` decimals, `RowVersion`, and filtered unique constraints.
- Seeded idempotently: `+5` Phase 7 granular permissions (`177` total across `26` groups, `979` `RolePermission` mappings) plus `+2` master categories (`MEDICINE_CATEGORY`, `INVENTORY_CATEGORY`, `18` total) and `+17` reference values (`142` total).

### Capabilities Delivered
- **Pharmacy Operations:** Medicine master catalog (`RequiresPrescription`, `IsNarcotic`, `ReorderLevel`), expiry-tracked `MedicineBatch` intake blocking already-expired receipts (`400`), FEFO (default) / FIFO allocation strictly skipping expired lots, approved `Prescription` dispensing (`PartiallyDispensed`/`Dispensed`), OTC sales blocking prescription-required drugs (`409`), audited patient returns with optional non-expired batch restocking, low-stock/expiring-soon/expired alerts, and immutable `PharmacyStockLedger`.
- **Inventory & Procurement:** Approved supplier registry, branch-scoped consumable items & `InventoryStockBalance`, department `StockRequisition` approval & stock-checked issue workflow, `PurchaseOrder` approval lifecycle (`Draft` -> `Approved` -> `PartiallyReceived`/`Received`), `GoodsReceiptNote` (`GRN-`) posting stock & updating PO receipts, direct audited stock adjustments, and immutable `StockMovementLedger`.

### Live Verification Summary
- `dotnet build HMS.sln --no-restore -p:UseSharedCompilation=false -m:1`: **0 Warning(s), 0 Error(s)**
- `dotnet test HMS.sln --no-build --logger "console;verbosity=normal"`: **41/41 Passed** (`24` unit tests + `17` isolated LocalDB integration suites)
- Live `HMS` LocalDB verified: `7` migrations applied, `87` base tables, `66` roles, `26` permission groups, `177` permissions, `979` role-permission mappings, `18` master categories, `142` lookup values.
- Live Swagger v1 (`597,829` bytes, `18` Phase 7 Pharmacy & Inventory paths) & `HMS.Web` routes (`/Pharmacy`, `/Pharmacy/Catalog`, `/Inventory`, `/Inventory/Procurement`, `/Inventory/Requisitions`) verified.

---

## Phase 6: Diagnostics — Laboratory (LIS) & Radiology (RIS) — COMPLETED

### Database & Migrations
- Created and applied EF Core migration `20261211053423_Phase6_LabAndRadiology` and generated [Phase6_LabAndRadiology.sql](scripts/database/Phase6_LabAndRadiology.sql).
- Added 9 normalized Phase 6 tables (`LabTestMasters`, `LabTestProfiles`, `LabTestProfileItems`, `LabOrders`, `LabOrderItems`, `LabCriticalAlerts`, `RadiologyServiceMasters`, `RadiologyOrders`, `RadiologyReports`) using `DeleteBehavior.Restrict` and filtered unique constraints for barcodes, test/service codes, accession numbers, and report numbers.
- Seeded idempotently: `+7` Phase 6 granular permissions (`172` total across `26` groups, `911` `RolePermission` mappings including `Diagnostic Department Manager`) plus `3` master categories (`LAB_CATEGORY`, `SAMPLE_TYPE`, `RADIOLOGY_MODALITY`, `16` total) and `24` reference values (`125` total).

### Capabilities Delivered
- **Laboratory Information System (LIS):** Assay catalog & multi-test diagnostic profiles/panels; lab orders with `STAT`/`Urgent`/`Routine` priority; specimen collection & unique `SMP-` barcoding; sample rejection with reason & re-collection; automated range evaluation flagging `Low`/`High`/`CriticalLow`/`CriticalHigh` and auto-raising `LabCriticalAlert` records requiring clinician acknowledgment; strict two-tier `Verify` -> `Approve` workflow blocking unverified approvals (`409`); historical patient result comparison & live LIS dashboard metrics.
- **Radiology Information System (RIS) & PACS/DICOM Adapter:** Imaging service catalog & modalities (`X-Ray`, `CT`, `MRI`, `Ultrasound`, etc.); imaging orders with atomic `RAD-` & `ACC-` accession numbers; modality scheduling; `IPacsDicomAdapter` (`DefaultPacsDicomAdapter`) generating `2.25.*` DICOM `StudyInstanceUid` & PACS viewer links; structured diagnostic reporting with `Draft` -> `Verified` -> `Approved` governance lock.

### Live Verification Summary
- `dotnet build HMS.sln --no-restore -p:UseSharedCompilation=false -m:1`: **0 Warning(s), 0 Error(s)**
- `dotnet test HMS.sln --no-build --logger "console;verbosity=normal"`: **38/38 Passed** (`22` unit tests + `16` isolated LocalDB integration suites)
- Live `HMS` LocalDB verified: `6` migrations applied, `70` base tables, `66` roles, `26` permission groups, `172` permissions, `911` role-permission mappings, `16` master categories, `125` lookup values.
- Live Swagger v1 (`524,327` bytes, `21` Phase 6 Diagnostic paths) & `HMS.Web` routes (`/Lab`, `/Lab/Catalog`, `/Radiology`, `/Radiology/Services`) verified.

---

## Phase 5: Clinical EMR & Inpatient (IPD/Emergency) — COMPLETED

### Database & Migrations
- Created and applied EF Core migration `20261211045129_Phase5_ClinicalEmrAndInpatient` and generated [Phase5_ClinicalEmrAndInpatient.sql](scripts/database/Phase5_ClinicalEmrAndInpatient.sql).
- Added 18 normalized Phase 5 tables (`PatientAllergies`, `ClinicalRecords`, `ClinicalRecordVersions`, `Prescriptions`, `PrescriptionItems`, `Wards`, `Rooms`, `Beds`, `Admissions`, `BedAssignments`, `IpdProgressNotes`, `DischargeSummaries`, `NursingAssignments`, `NursingVitalRecords`, `NursingNotes`, `MedicationAdministrationRecords`, `EmergencyCases`, `TriageAssessments`).
- Enforced filtered unique indexes (`IX_BedAssignments_BedId` `WHERE [IsDeleted] = 0 AND [IsCurrent] = 1`, `IX_Admissions_HospitalId_PatientId` `WHERE [IsDeleted] = 0 AND [Status] <> 7 AND [Status] <> 8`) and `DeleteBehavior.Restrict` across all foreign keys.
- Seeded idempotently: `3` new permission groups (`WARDS_BEDS`, `IPD`, `EMERGENCY`), `25` granular permissions (`165` total), `197` role-permission assignments (`832` total), plus `3` master data categories (`WARD_CATEGORY`, `BED_CATEGORY`, `MEDICATION_ROUTE`, `13` total) and `21` reference lookup values (`101` total).

### Capabilities Delivered
- **Clinical EMR & Allergies:** Versioned EMR records (`Draft` -> `Signed`/`Locked` -> `Amended`) preserving immutable historical snapshots (`ClinicalRecordVersions`) on every edit/sign/amendment, plus active patient allergy tracking.
- **Electronic Prescriptions:** Server-side allergy conflict screening rejecting conflicting medications (`409 Conflict`) unless explicitly acknowledged by the clinician (`AcknowledgeAllergyWarnings`), plus prescription approval and cancellation.
- **Wards, Rooms & Beds:** Capacity and live status board (`Available`, `Reserved`, `Occupied`, `Cleaning`, `Maintenance`, `Blocked`) with transaction-safe bed allocation and transfer releasing vacated beds to `Cleaning`.
- **Inpatient (IPD) & Multi-Clearance Discharge:** Admission approval, daily progress notes, and 4 separate clearance gates (`Doctor`, `Nursing`, `Pharmacy`, `Billing`) enforced by distinct RBAC permissions before discharge finalization and bed release.
- **Nursing & MAR:** Shift nursing assignments, vitals & intake/output charting, care notes, and Medication Administration Record (MAR) scheduling and execution.
- **Emergency & Triage:** 5-level acuity triage board (`ResuscitationRed` -> `NonUrgentBlue`), triage vitals/AVPU recording, stabilization notes, direct Emergency-to-IPD admission conversion, and Discharge/Refer closure.

### Live Verification Summary
- `dotnet build HMS.sln --no-restore -p:UseSharedCompilation=false -m:1`: **0 Warning(s), 0 Error(s)**
- `dotnet test HMS.sln --no-build --logger "console;verbosity=normal"`: **34/34 Passed** (`19` unit tests + `15` isolated LocalDB integration suites)
- Live `HMS` LocalDB verified: `5` migrations applied, `61` base tables, `66` roles, `26` permission groups, `165` permissions, `832` role-permission mappings, `13` master categories, `101` lookup values.
- Live Swagger v1 (`450,328` bytes, `37` Phase 5 endpoint paths) & `HMS.Web` routes (`/ClinicalEmr`, `/ClinicalEmr/Allergies`, `/Prescriptions`, `/Wards`, `/Admissions`, `/Emergency`) verified.

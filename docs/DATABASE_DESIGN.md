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

**Total Verified Tables in `HMS` LocalDB:** `43` (`42` domain/application tables + `dbo.__EFMigrationsHistory`).

---

## 3. Target Future Schema (Phases 5–9)
- **Phases 5–9:** Full Longitudinal Clinical EMR (`ClinicalRecordVersions`, Amendments, Signed/Locked EMR), Prescriptions, IPD/Beds/Wards, Emergency, LIS, Radiology, Pharmacy, Inventory/Procurement, Billing/Insurance/Accounts, OT/Blood Bank/HR/Payroll/Ambulance/Facility/Telemedicine.

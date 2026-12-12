# Role-Based Access Control (RBAC) Matrix
## Enterprise Hospital Management System (HMS)

**Status:** Phase 9 Implemented & Verified (Phases 2–9 RBAC & Multi-Module Isolation Active)  
**Implementation Reference:** [SystemRoleCatalog.cs](file:///d:/Developments/HMS/src/HMS.Domain/Constants/SystemRoleCatalog.cs), [PermissionCatalog.cs](file:///d:/Developments/HMS/src/HMS.Domain/Constants/PermissionCatalog.cs), [RbacSeeder.cs](file:///d:/Developments/HMS/src/HMS.Infrastructure/Persistence/Seed/RbacSeeder.cs)

---

## 1. Permission Naming Convention

All granular permissions are database-driven (`Permissions` table) and grouped into `32` `PermissionGroups` (`197` permissions, `1,117` default `RolePermission` mappings), following:

`Module.Resource.Action`

Key Module Permissions Seeded:
- `Platform.*`, `Dashboard.*`, `Users.*`, `Roles.*`, `Permissions.*`, `AuditLogs.*`, `Settings.*` (Phase 2)
- `Hospitals.Hospital.*`, `Branches.Branch.*`, `Departments.Department.*`, `Doctors.Doctor.*`, `Staff.Staff.*`, `MasterData.MasterData.*`, `Patients.Patient.Manage` (Phase 3)
- `Doctors.Availability.View`, `Doctors.Availability.Manage` (Phase 4)
- `Appointments.Appointment.View`, `Create`, `Edit`, `Cancel`, `Approve`, `Reschedule`, `Confirm` (Phase 4)
- `OPD.OPDRegistration.View`, `OPD.OPDRegistration.Create` (Phase 4)
- `OPD.Queue.View`, `OPD.Queue.Manage` (Phase 4)
- `OPD.Consultation.View`, `OPD.Consultation.Create`, `OPD.Consultation.Edit`, `OPD.Consultation.Complete` (Phase 4 — restricted strictly to Clinical Doctor/Consultant/Surgeon/Nursing-view roles; Receptionists, Front Desk, and Admins receive ZERO consultation write/complete permissions).
- `ClinicalRecords.Allergy.View`, `Manage`; `ClinicalRecords.Record.*` (Phase 5 — Receptionists, Admins, and Super Administrators hold ZERO clinical write/sign/amend permissions).
- `Prescriptions.Prescription.*` (Phase 5 — Clinician prescribing & approval separated from pharmacy/admin/reception).
- `Wards.Ward.*`, `Beds.Bed.*` (Phase 5 — `Wards.Ward.View` and `Beds.Bed.View` granted to operations/platform view; `Beds.Bed.Allocate` limited to `Hospital Administrator`, `Branch Administrator`, `Doctor`, `Senior Doctor`, `Head Nurse`, `Nursing Supervisor`, `Ward In-charge`, `Emergency Department Staff`, `ICU Staff`).
- `IPD.Admission.*`, `IPD.DischargeClearance.Doctor|Nursing|Pharmacy|Billing`, `Nursing.*`, `Emergency.*` (Phase 5 — each of the 4 discharge clearances is strictly isolated to its respective clinical/pharmacy/nursing/billing role).
- `Laboratory.TestMaster.*`, `Order.*`, `Sample.Collect`, `Result.Process|Verify|Approve`, `CriticalAlert.Acknowledge`, `Report.Print`; `Radiology.Service.*`, `Order.*`, `Report.Create|Verify|Approve` (Phase 6 — enforces strict two-tier separation: Technicians collect/process/acquire images while only Laboratory Managers, Radiologists, or Diagnostic Department Managers verify and approve diagnostic reports).
- `Pharmacy.Medicine.*`, `Pharmacy.Stock.Manage`, `Pharmacy.Prescription.Dispense`, `Pharmacy.Sale.Create`, `Pharmacy.Return.Process`; `Inventory.Item.*`, `Inventory.Supplier.Manage`, `Inventory.Requisition.Approve`, `Inventory.PurchaseOrder.Approve`, `Inventory.Stock.Adjust` (Phase 7 — separates `Pharmacist` dispensing/OTC from `Senior Pharmacist`/`Pharmacy Manager` batch stock & returns, and separates `Storekeeper`/`Procurement Officer` from `Inventory Manager` PO/Requisition approvals).
- `Billing.*` (including `Tax.Manage`, `Discount.Approve`, `Refund.Approve`), `Insurance.*` (including `Provider.Manage`, `Claim.Create|Approve|Reject`), `Accounts.*` (`Account.View|Manage`, `Journal.View|Post`) (Phase 8 — isolates `Cashier` receipts from `Billing Executive` invoicing and `Finance Manager` discount/refund/claim/settlement approvals, and isolates `Insurance Coordinator`/`TPA Executive` from `Claims Manager` adjudication).
- `OT.*` (`Schedule.View|Manage`, `Record.Manage`), `BloodBank.*` (`Inventory.View`, `Donor.Manage`, `Bag.Issue`), `Ambulance.*` (`Vehicle.View`, `Trip.Dispatch`), `Facility.*` (`Maintenance.View|Manage`, `Waste.Record`), `Telemedicine.Session.*`, `Telemedicine.Portal.Access` (Phase 9 — grants specialized operational permissions to `OT Staff`, `Surgeon`, `Blood Bank Officer`, `Payroll Officer`, `Ambulance Coordinator`, `Ambulance Driver`, `Maintenance Manager`, `Housekeeping Manager`, and strictly restricts `Patient` self-service portal endpoints to the authenticated user's linked `Patient.UserId`).

---

## 2. All 66 Mandatory System Roles (Seeded Idempotently)

1. **Platform Administration (7):** `Super Administrator`, `System Administrator`, `Hospital Administrator`, `Branch Administrator`, `IT Administrator`, `Security Administrator`, `Audit Officer`
2. **Hospital Operations (8):** `Receptionist`, `Front Desk Executive`, `Patient Registration Officer`, `Appointment Coordinator`, `Patient Relations Executive`, `Medical Records Officer`, `Medical Superintendent`, `Hospital Operations Manager`
3. **Clinical Staff (16):** `Doctor`, `Senior Doctor`, `Consultant`, `Visiting Consultant`, `Specialist`, `Surgeon`, `Resident Doctor`, `Intern Doctor`, `Nurse`, `Head Nurse`, `Nursing Supervisor`, `Ward In-charge`, `Clinical Assistant`, `Physiotherapist`, `Dietitian`, `Psychologist`
4. **Emergency and Inpatient Operations (5):** `Emergency Department Staff`, `ICU Staff`, `OT Staff`, `Ambulance Coordinator`, `Blood Bank Officer`
5. **Diagnostics (5):** `Laboratory Technician`, `Laboratory Manager`, `Radiologist`, `Radiology Technician`, `Diagnostic Department Manager`
6. **Pharmacy (4):** `Pharmacist`, `Senior Pharmacist`, `Pharmacy Manager`, `Pharmacy Inventory Officer`
7. **Finance (7):** `Billing Executive`, `Cashier`, `Accountant`, `Finance Manager`, `Insurance Coordinator`, `TPA Executive`, `Claims Manager`
8. **Administrative Support (10):** `HR Manager`, `HR Executive`, `Payroll Officer`, `Procurement Officer`, `Inventory Manager`, `Storekeeper`, `Maintenance Manager`, `Housekeeping Manager`, `Security Guard`, `Ambulance Driver`
9. **External Access (4):** `Patient`, `Patient Attendant`, `External Doctor / Referring Doctor`, `Insurance Reviewer`

---

## 3. Effective Permission Calculation & Enforcement Rules

1. **Effective Permissions Formula:**
   `Effective = (Union of RolePermissions for user's active roles) ∪ (UserPermissions where IsGranted = true and not expired) \ (UserPermissions where IsGranted = false and not expired)`
   Explicit user-level `Deny` (`IsGranted = false`) always overrides role-granted permissions.
2. **Portal Separation (Zero Client Trust):**
   - `/SuperAdmin/Login` & `/api/v1/auth/login/super-admin`: Requires `Super Administrator`, `System Administrator`, `IT Administrator`, `Security Administrator`, or `Audit Officer`.
   - `/Admin/Login` & `/api/v1/auth/login/hospital-admin`: Requires `Hospital Administrator` or `Branch Administrator` AND an active `UserHospitalAssignment`.
   - `/Staff/Login` & `/api/v1/auth/login/staff`: Requires a non-admin staff/clinical/diagnostic/pharmacy/finance/support role AND an active `UserHospitalAssignment`.
   - `/Patient/Login` & `/api/v1/auth/login/patient`: Requires `Patient` or `Patient Attendant`.
3. **Super Administrator Clinical Isolation:**
   `Super Administrator` receives Platform, RBAC, User, Settings, Audit, and Administrative Report permissions — and explicitly **zero** clinical patient-record permissions (`Patients.*`, `ClinicalRecords.*`, `Prescriptions.*`, `Laboratory.*`, `Radiology.*`, `Pharmacy.*`, `Billing.*`).
4. **Privilege Escalation Prevention & Protected System Roles:**
   - Hospital Administrators cannot create `SuperAdmin` accounts, assign `Super Administrator` or platform roles, grant `IsPlatformOnly` permissions, or grant permissions they do not personally hold.
   - All 66 mandatory system roles (`IsSystemRole = true`) cannot be deleted or structurally renamed. Editing their permissions requires `Roles.SystemRole.Manage` (`IsPlatformOnly = true`).
5. **Hospital, Branch & Department Isolation:**
   `ITenantScopeService` validates hospital, branch, and department assignments on every scoped read/write and logs `CROSS_HOSPITAL_ACCESS_DENIED`, `CROSS_BRANCH_ACCESS_DENIED`, and `CROSS_DEPARTMENT_ACCESS_DENIED` to `AuditLogs`.

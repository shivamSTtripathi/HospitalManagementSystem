# Software Requirements Specification (SRS)
## Enterprise Hospital Management System (HMS)

**Document Version:** 4.0  
**Phase:** Phase 4 Completed — Foundation, Identity/RBAC, Hospital Foundation, OPD & Appointments  
**Target Platform:** .NET 10 (ASP.NET Core Web API & MVC, EF Core 10, SQL Server LocalDB / SQL Server)  
**Default Locale / Currency / Timezone:** `en-IN` / `INR` / `Asia/Kolkata` (configurable per hospital)

---

## 1. Purpose & Scope

The Enterprise Hospital Management System (HMS) is a multi-hospital, multi-branch, database-driven clinical, operational, financial, and administrative platform built to run real hospital operations end-to-end.

### 1.1 Objectives
- Unify clinical workflows (OPD, IPD, Emergency, Nursing, EMR, e-Prescription, LIS, RIS, OT, Blood Bank) with administrative and financial operations (Billing, Insurance/TPA, Double-Entry Accounts, Pharmacy, Inventory/Procurement, HR/Payroll, Ambulance, Facility).
- Enforce strict server-side Granular RBAC (`Module.Resource.Action`), hospital/branch/department data isolation, break-glass emergency clinical access, and immutable audit logging.
- Provide dedicated, data-driven portals and dashboards for Super Administrators, Hospital Administrators, Clinical/Operational Staff, and Patients.
- Maintain full transactional integrity in SQL Server using EF Core Code First migrations without destructive database resets.

### 1.2 Environment & Existing Database Baseline
- **.NET SDK:** 10.0.401 (verified installed).
- **Database Engine:** SQL Server 2025 LocalDB (`(localdb)\MSSQLLocalDB`, version `17.0.4025.3`).
- **Existing Database:** `HMS` (`D:\Developments\HMS_DB\HMS.mdf`), inspected prior to Phase 1 implementation and confirmed empty of user tables/objects. All schema creation proceeds incrementally via EF Core migrations.

---

## 2. User Roles & Personas

### 2.1 System Role Categories (66 Initial System Roles + Custom Roles)
1. **Platform Administration (7):** Super Administrator, System Administrator, Hospital Administrator, Branch Administrator, IT Administrator, Security Administrator, Audit Officer.
2. **Hospital Operations (8):** Receptionist, Front Desk Executive, Patient Registration Officer, Appointment Coordinator, Patient Relations Executive, Medical Records Officer, Medical Superintendent, Hospital Operations Manager.
3. **Clinical Staff (16):** Doctor, Senior Doctor, Consultant, Visiting Consultant, Specialist, Surgeon, Resident Doctor, Intern Doctor, Nurse, Head Nurse, Nursing Supervisor, Ward In-charge, Clinical Assistant, Physiotherapist, Dietitian, Psychologist.
4. **Emergency & Inpatient Operations (5):** Emergency Department Staff, ICU Staff, OT Staff, Ambulance Coordinator, Blood Bank Officer.
5. **Diagnostics (5):** Laboratory Technician, Laboratory Manager, Radiologist, Radiology Technician, Diagnostic Department Manager.
6. **Pharmacy (4):** Pharmacist, Senior Pharmacist, Pharmacy Manager, Pharmacy Inventory Officer.
7. **Finance (7):** Billing Executive, Cashier, Accountant, Finance Manager, Insurance Coordinator, TPA Executive, Claims Manager.
8. **Administrative Support (10):** HR Manager, HR Executive, Payroll Officer, Procurement Officer, Inventory Manager, Storekeeper, Maintenance Manager, Housekeeping Manager, Security Guard, Ambulance Driver.
9. **External Access (4):** Patient, Patient Attendant, External Doctor / Referring Doctor, Insurance Reviewer.

Custom hospital-scoped roles can be created by authorized administrators without exceeding their own permission scope.

### 2.2 Login Entry Points
- Super Administrator Login (isolated platform control plane; not implicitly treated as a clinician; requires audited support-access flow for hospital operational data).
- Hospital Administrator Login.
- Staff Login (clinical, diagnostic, pharmacy, finance, support).
- Patient Login (Patient Portal; strict self-data isolation).

---

## 3. Functional Requirements by Module

| ID | Module | Core Functional Capabilities |
|---|---|---|
| FR-01 | Platform & Multi-Tenancy | Hospital & branch registration, branding, tax/billing config, working hours, holidays, number sequences, feature flags, maintenance mode, API health. |
| FR-02 | Identity & Granular RBAC | ASP.NET Core Identity, JWT + Refresh Token Rotation, MVC secure cookie auth, MFA/OTP support, `Module.Resource.Action` permissions, hospital/branch/department assignments, permission matrix UI, break-glass emergency access. |
| FR-03 | Patient Management | MRN/UHID generation, demographics, duplicate detection, authorized merge, allergies, histories, documents, consents, ABHA ID (configurable integration). |
| FR-04 | Appointments & Queue | Doctor schedules, slots, leave management, online/walk-in booking, overlap prevention, check-in, token/waiting queue, status lifecycle. |
| FR-05 | Doctor Management | Qualifications, specialization, license, consultation fees, shifts, wards/OT assignments, digital signature config. |
| FR-06 | OPD Management | Token, vitals, complaints, examination, diagnosis, treatment plan, orders, referrals, OPD billing, completion. |
| FR-07 | IPD & Admissions | Admission approval, bed/ward/room allocation, doctor/nursing assignment, daily progress notes, MAR, transfers, multi-clearance discharge workflow. |
| FR-08 | Emergency Department | Triage categories & priorities, initial assessment, vitals, emergency treatment, observation, admission/transfer/discharge, emergency alerts. |
| FR-09 | Bed, Ward & Room | ICU/General/Private/Semi-private/Isolation beds, pricing, reservation, cleaning/maintenance statuses, transaction-safe double-allocation lock. |
| FR-10 | Nursing Management | Nursing station, shift handover, vitals, MAR, intake/output chart, care plans, wound/fall-risk assessments, clinical alerts. |
| FR-11 | Clinical EMR/EHR | Versioned clinical records (`Draft`, `Signed`, `Locked`, `Amended`)—never silently overwriting signed records; amendments preserve author/timestamp/reason. |
| FR-12 | Electronic Prescriptions | Medicine catalog selection, dosage/route/frequency/duration, allergy & interaction warnings, approval, printing, pharmacy integration, refills. |
| FR-13 | Laboratory (LIS) | Test master/profiles/pricing, orders, sample collection/barcodes/rejection, processing, result entry, verification/approval, critical alerts, historical comparison, QC/equipment. |
| FR-14 | Radiology & Imaging | X-ray, CT, MRI, Ultrasound, ECG orders, scheduling, technician/radiologist assignment, reporting, approval, PACS/DICOM integration interface. |
| FR-15 | Pharmacy Management | Medicine catalog, batch & expiry tracking, FEFO (default) / FIFO dispensing, OTC sales, returns, low-stock & expiry alerts, suppliers. |
| FR-16 | Inventory & Procurement | Categories, items, units, suppliers, requisitions, PO approval, goods receipt, transfers/issues/adjustments, reorder levels, stock movement ledger. |
| FR-17 | Operation Theatre (OT) | OT rooms, surgery booking, surgeon/anesthetist/nurse assignment, pre-op checklist, consent, anesthesia/surgical/post-op records, OT consumption, recovery. |
| FR-18 | Blood Bank | Donor registry, eligibility, donations, blood bag IDs, components, screening, cross-matching, issue/return, expiry, transfusion records. |
| FR-19 | Billing & Invoicing | OPD/IPD/Lab/Radiology/Pharmacy/OT/Room billing, packages, deposits, partial payments, refunds, credit notes, discounts, configurable taxes, multi-tender payments. |
| FR-20 | Insurance & TPA | Insurer/TPA master, policy verification, eligibility, pre-authorization, claim lifecycle, query handling, settlement. |
| FR-21 | Accounts & Finance | Chart of accounts, general ledger, cash/bank books, AP/AR, balanced double-entry journal postings, immutable posted entries, trial balance, P&L, balance sheet. |
| FR-22 | HR & Payroll | Employees, designations, shifts, attendance, leave approvals, salary structures, payroll runs, payslips, separation. |
| FR-23 | Ambulance & Transport | Vehicles, drivers, emergency dispatch, trip tracking, fuel, maintenance, ambulance billing. |
| FR-24 | Facility & Maintenance | Equipment register, preventive maintenance, repair requests, housekeeping, biomedical waste tracking. |
| FR-25 | Patient Portal | Self-registration/login, appointments, prescriptions, lab/imaging reports, invoices, payments, discharge summaries, consent, feedback. |
| FR-26 | Telemedicine | Online consultation scheduling, consent, session records, prescriptions, external video provider interface. |
| FR-27 | Communication & Notifications | SignalR real-time in-app alerts, configurable email/SMS adapters, reminders, critical clinical/inventory alerts, delivery tracking. |
| FR-28 | Reports & Analytics | Operational, clinical, financial, and admin reports with date/department/doctor/branch filters, pagination, and PDF/Excel/Print export. |
| FR-29 | Role Dashboards | Real-time database-backed dashboards for Super Admin, Hospital Admin, Doctor, Reception, Nurse, Lab, Pharmacy, Finance, HR, Inventory. |

---

## 4. End-to-End Business Workflows

1. **OPD Patient:** Registration -> Appointment -> Check-in -> Queue -> Consultation -> Diagnosis -> Prescription & Lab Order -> Billing & Payment -> Follow-up.
2. **IPD Patient:** Registration -> Admission -> Transaction-safe Bed Allocation -> Doctor & Nurse Assignment -> Monitoring & MAR -> Orders -> Billing -> Discharge Approval -> Summary -> Final Payment.
3. **Pharmacy:** Prescription -> Order -> FEFO/FIFO Batch Selection -> Expiry Check -> Stock Deduction -> Dispensing & Receipt.
4. **Laboratory:** Order -> Sample Collection & Barcode -> Processing -> Result Entry -> Verification & Approval -> Report Publication -> Critical Alert Notification.
5. **Emergency:** Registration -> Triage -> Doctor Assignment -> Treatment -> Investigation -> Admission or Discharge.
6. **Insurance:** Verification -> Pre-Auth -> Treatment -> Claim Submission -> Query/Approval -> Settlement.
7. **Procurement:** Requisition -> Approval -> Purchase Order -> Goods Receipt -> Stock Ledger Update -> Supplier Invoice -> Payment.
8. **Finance:** Service Delivery -> Invoice -> Payment -> Balanced Double-Entry Journal Posting -> Reconciliation -> Financial Statements.
9. **User Access:** User Creation -> Hospital/Branch/Department Assignment -> Role & Permitted Granular Permission Assignment -> Scoped Login & Dynamic Dashboard/Menu.
10. **Discharge:** Doctor Recommendation -> Nursing Clearance -> Pharmacy Clearance -> Billing Clearance -> Summary Approval -> Bed Release -> Bed Cleaning Status.

---

## 5. Non-Functional Requirements

### 5.1 Security & Privacy
- Password hashing via ASP.NET Core Identity `PasswordHasher` (PBKDF2-HMAC-SHA256/SHA512).
- Short-lived JWT access tokens + rotating, revocable refresh tokens; secure HTTP-only cookies for MVC.
- CSRF protection, XSS output encoding, parameterized EF Core queries, strict MIME + magic-byte file upload validation, rate limiting, and account lockout.
- Support for India Digital Personal Data Protection (DPDP) Act principles: consent tracking, purpose-based access, immutable access/audit logs, data retention policies, export/correction workflows, breach incident tracking.

### 5.2 Data Integrity & Performance
- UTC storage for all timestamps; display conversion to hospital timezone (`Asia/Kolkata` default).
- `decimal(18,2)` for currency, `decimal(18,4)` for quantities/rates.
- Optimistic concurrency (`rowversion`) on critical records (beds, stock, invoices, clinical records) + pessimistic/serializable transactions for bed allocation and stock deduction.
- Server-side pagination, filtering, and sorting on all grids and APIs.

### 5.3 Observability & Reliability
- Centralized exception handling returning RFC 7807 `ProblemDetails` and correlation `TraceId`.
- Structured logging (never logging passwords, tokens, or unredacted PHI secrets).
- Health check endpoints (`/health`, `/health/ready`, `/health/live`) verifying SQL Server connectivity.

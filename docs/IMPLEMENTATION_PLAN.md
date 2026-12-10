# Implementation Plan
## Enterprise Hospital Management System (HMS)

**Target:** Complete, production-grade Modular Monolith HMS on .NET 10 + SQL Server LocalDB (`HMS`).

---

## Phase Breakdown & Acceptance Gates

| Phase | Scope | Key Deliverables | Exit Criteria |
|---|---|---|---|
| **Phase 1** *(Current)* | Foundation & Architecture | Environment & DB verification; SRS, SDD, DB Design, Plan; 6-project Clean Architecture solution; EF Core 10 setup + initial migration on `HMS`; DI, logging, global exception handling, Swagger/OpenAPI, API versioning, health checks; initial `HMS.Web` shell. | Solution builds cleanly with 0 errors; initial EF migration applied to `HMS` without dropping/destroying DB; `/health` & Swagger verified; `IMPLEMENTATION_PROGRESS.md` updated. |
| **Phase 2** | Identity & Granular RBAC | ASP.NET Core Identity, 66 system roles, `Permissions`/`RolePermissions`/`UserPermissions`, Hospital/Branch/Dept assignments, JWT + refresh token rotation, Super Admin & Hospital Admin separate logins & dashboards, Permission Matrix UI, Audit Logs, break-glass access, Auth tests. | Auth flows, token rotation, RBAC policy enforcement, permission matrix, and authorization isolation tests pass. |
| **Phase 3** | Hospital Foundation | Hospitals, Branches, Departments, Designations, Working Hours, Holidays, Number Sequences, Doctors, Staff profiles, Patient Registration (MRN/UHID, duplicate check, merge, consents, documents, allergies, histories). | Full CRUD + API + MVC UI + DB verification + patient duplicate/isolation tests pass. |
| **Phase 4** | OPD & Appointments | Doctor schedules/leaves/slots, online & walk-in appointments, overlap prevention, check-in, waiting queue, OPD consultation, Reception & Doctor dashboards. | End-to-end OPD appointment-to-consultation workflow & conflict tests pass. |
| **Phase 5** | Clinical EMR & Inpatient (IPD/Emergency) | Versioned EMR (`Draft`/`Signed`/`Locked`/`Amended`), e-Prescriptions, Wards/Rooms/Beds, transaction-safe bed allocation, Admissions, Nursing station/MAR/vitals, Emergency triage, multi-clearance Discharge workflow. | Bed conflict, signed-record immutability, IPD & Emergency workflows pass integration tests. |
| **Phase 6** | Diagnostics (LIS & Radiology) | Lab test master/profiles, orders, sample collection/barcodes, verification/approval, critical alerts, Lab dashboard; Imaging services, orders, reporting, PACS/DICOM adapter interface. | Lab & Radiology end-to-end workflows and role-gated verification tests pass. |
| **Phase 7** | Pharmacy & Inventory | Medicine catalog, batch/expiry tracking, FEFO/FIFO dispensing, returns, alerts; Inventory categories, suppliers, requisitions, PO approval, goods receipt, stock movement ledger. | Stock deduction, FEFO batch selection, procurement workflow, and ledger tests pass. |
| **Phase 8** | Billing, Insurance & Accounts | OPD/IPD/Lab/Pharmacy/OT billing, deposits, partial payments, refunds, discounts, tax config, Insurance/TPA pre-auth & claims, Chart of Accounts, balanced double-entry journal postings, Financial reports. | Financial calculation, refund auth, balanced journal, and billing tests pass. |
| **Phase 9** | OT, Blood Bank, HR, Ambulance, Maintenance, Portal, Telemedicine | OT scheduling/checklists, Blood Bank donor-to-transfusion, HR/Attendance/Leave/Payroll, Ambulance dispatch, Equipment/Maintenance, Patient Portal (strict self-scope), Telemedicine adapter. | All operational modules verified via API, UI, and workflow tests. |
| **Phase 10** | Dashboards, Reports, SignalR & Exports | All 11+ real-time role dashboards, operational/clinical/financial/admin reports, Excel/PDF/Print exports, SignalR notifications & preferences. | Zero hardcoded dashboard metrics; all filters, exports, and SignalR notifications verified. |
| **Phase 11** | QA Hardening, Security & Deployment | Comprehensive unit/integration/auth test suite, security audit, performance checks, `INSTALLATION.md`, `DEPLOYMENT.md`, `BACKUP_RESTORE.md`, `TESTING_REPORT.md`. | Full test suite green; all deliverables and documentation complete. |

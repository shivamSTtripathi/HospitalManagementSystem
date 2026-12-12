namespace HMS.Domain.Constants;

public sealed record PermissionGroupDefinition(string Code, string Name, int DisplayOrder, string Description);

public sealed record PermissionDefinition(
    string Code,
    string GroupCode,
    string Module,
    string Resource,
    string Action,
    string Description,
    bool IsPlatformOnly = false);

/// <summary>
/// Authoritative catalog of granular database-driven permissions following Module.Resource.Action naming.
/// </summary>
public static class PermissionCatalog
{
    public static readonly IReadOnlyList<PermissionGroupDefinition> Groups =
    [
        new("PLATFORM", "Platform Administration", 1, "System-wide platform management, hospitals, global settings, and feature flags"),
        new("DASHBOARD", "Dashboards", 2, "Role-specific dashboard access"),
        new("USERS", "User Management", 3, "User lifecycle, role assignments, scope assignments, and password resets"),
        new("RBAC", "Roles & Permissions", 4, "Role management and permission matrix administration"),
        new("AUDIT", "Audit & Security Logs", 5, "Authentication and immutable audit trail inspection"),
        new("SETTINGS", "Configuration & Settings", 6, "System and hospital configuration"),
        new("PATIENTS", "Patient Management", 7, "Patient registration, demographics, consents, and records"),
        new("APPOINTMENTS", "Appointments & Queue", 8, "Appointment scheduling, approvals, and queues"),
        new("CLINICAL", "Clinical EMR & IPD", 9, "Clinical notes, vitals, admissions, beds, and break-glass access"),
        new("PRESCRIPTIONS", "Prescriptions", 10, "Electronic prescription creation, approval, and dispensing"),
        new("LABORATORY", "Laboratory (LIS)", 11, "Lab orders, samples, results, verification, and publishing"),
        new("RADIOLOGY", "Radiology & Imaging", 12, "Imaging orders, reporting, and approvals"),
        new("PHARMACY", "Pharmacy", 13, "Medicine catalog, batch stock, and dispensing"),
        new("BILLING", "Billing & Payments", 14, "Invoices, payments, discounts, and refunds"),
        new("INSURANCE", "Insurance & TPA", 15, "Insurance verification, pre-authorization, and claims"),
        new("INVENTORY", "Inventory & Procurement", 16, "Inventory items, requisitions, POs, and stock movements"),
        new("HR", "HR & Payroll", 17, "Staff management, attendance, leave, and payroll"),
        new("REPORTS", "Reports & Analytics", 18, "Operational, clinical, financial, and administrative reporting"),
        new("ORGANIZATION", "Organization & Facilities", 19, "Hospitals, branches, and departments administration"),
        new("DOCTORS", "Doctor Directory", 20, "Doctor registration, specialization, and department mapping"),
        new("STAFF", "Staff Directory", 21, "Hospital staff registration and user linking"),
        new("MASTERDATA", "Master Data", 22, "Configurable reference categories and lookup values"),
        new("OPD", "OPD, Queue & Consultations", 23, "OPD registration, daily queue tokens, and outpatient clinical consultations"),
        new("WARDS_BEDS", "Wards, Rooms & Beds", 24, "Ward configuration, rooms, bed inventory, and occupancy isolation"),
        new("IPD", "Inpatient & Nursing", 25, "IPD admissions, bed allocation/transfers, nursing MAR/vitals, and discharge clearance"),
        new("EMERGENCY", "Emergency & Triage", 26, "Emergency department registration, triage scoring, stabilization, and IPD conversion"),
        new("ACCOUNTS", "Accounts & Finance", 27, "Chart of accounts, balanced double-entry journal postings, and financial statements"),
        new("OPERATION_THEATRE", "Operation Theatre (OT)", 28, "OT suites, surgical scheduling, pre-op checklists, and anesthesia/operative notes"),
        new("BLOOD_BANK", "Blood Bank", 29, "Donor registry, screening, bag inventory, cross-matching, and transfusions"),
        new("AMBULANCE", "Ambulance & Transport", 30, "Fleet management, dispatch, and patient transport trips"),
        new("FACILITY", "Facility & Maintenance", 31, "Equipment assets, preventive maintenance, repair tickets, and biomedical waste"),
        new("TELEMEDICINE", "Telemedicine & Portal", 32, "Virtual care sessions, video adapter links, and patient self-service portal")
    ];

    public static readonly IReadOnlyList<PermissionDefinition> All =
    [
        // Platform
        new("Platform.Dashboard.View", "PLATFORM", "Platform", "Dashboard", "View", "View Super Administrator platform dashboard", true),
        new("Platform.Hospital.View", "PLATFORM", "Platform", "Hospital", "View", "View hospitals across the platform", true),
        new("Platform.Hospital.Create", "PLATFORM", "Platform", "Hospital", "Create", "Register new hospitals on the platform", true),
        new("Platform.Hospital.Edit", "PLATFORM", "Platform", "Hospital", "Edit", "Update hospital platform configurations", true),
        new("Platform.Hospital.Manage", "PLATFORM", "Platform", "Hospital", "Manage", "Activate, deactivate, and manage hospital subscriptions", true),
        new("Platform.Settings.View", "PLATFORM", "Platform", "Settings", "View", "View global system settings", true),
        new("Platform.Settings.Configure", "PLATFORM", "Platform", "Settings", "Configure", "Modify global platform settings", true),
        new("Platform.FeatureFlags.Manage", "PLATFORM", "Platform", "FeatureFlags", "Manage", "Toggle global feature flags", true),
        new("Platform.SupportAccess.Request", "PLATFORM", "Platform", "SupportAccess", "Request", "Request audited time-bound support access", true),

        // Dashboards
        new("Dashboard.HospitalAdmin.View", "DASHBOARD", "Dashboard", "HospitalAdmin", "View", "View Hospital Administrator dashboard"),
        new("Dashboard.Staff.View", "DASHBOARD", "Dashboard", "Staff", "View", "View Hospital Staff workspace dashboard"),
        new("Dashboard.Patient.View", "DASHBOARD", "Dashboard", "Patient", "View", "View Patient Portal dashboard"),

        // Users
        new("Users.User.View", "USERS", "Users", "User", "View", "View user directory and user details"),
        new("Users.User.Create", "USERS", "Users", "User", "Create", "Create new user accounts"),
        new("Users.User.Edit", "USERS", "Users", "User", "Edit", "Edit user profile and status"),
        new("Users.User.Deactivate", "USERS", "Users", "User", "Deactivate", "Activate or deactivate user accounts"),
        new("Users.User.AssignRole", "USERS", "Users", "User", "AssignRole", "Assign or remove roles on users"),
        new("Users.User.AssignPermission", "USERS", "Users", "User", "AssignPermission", "Grant or restrict user-specific permissions"),
        new("Users.User.AssignScope", "USERS", "Users", "User", "AssignScope", "Assign hospital, branch, and department scopes to users"),
        new("Users.User.ResetPassword", "USERS", "Users", "User", "ResetPassword", "Trigger administrative password resets"),

        // Roles & Permissions
        new("Roles.Role.View", "RBAC", "Roles", "Role", "View", "View roles and role-permission mappings"),
        new("Roles.Role.Create", "RBAC", "Roles", "Role", "Create", "Create custom roles"),
        new("Roles.Role.Edit", "RBAC", "Roles", "Role", "Edit", "Edit custom role details"),
        new("Roles.Role.Delete", "RBAC", "Roles", "Role", "Delete", "Delete custom roles"),
        new("Roles.Role.Assign", "RBAC", "Roles", "Role", "Assign", "Assign roles to users"),
        new("Roles.SystemRole.Manage", "RBAC", "Roles", "SystemRole", "Manage", "Modify permissions on protected system roles", true),
        new("Permissions.Permission.View", "RBAC", "Permissions", "Permission", "View", "View granular permission catalog"),
        new("Permissions.Permission.Manage", "RBAC", "Permissions", "Permission", "Manage", "Assign or revoke permissions in the permission matrix"),

        // Audit Logs
        new("AuditLogs.AuditLog.View", "AUDIT", "AuditLogs", "AuditLog", "View", "Search and view immutable audit logs"),
        new("AuditLogs.AuditLog.Export", "AUDIT", "AuditLogs", "AuditLog", "Export", "Export audit logs"),
        new("AuditLogs.AuthLog.View", "AUDIT", "AuditLogs", "AuthLog", "View", "View authentication and token lifecycle logs"),

        // Settings
        new("Settings.System.View", "SETTINGS", "Settings", "System", "View", "View system-level configuration"),
        new("Settings.System.Configure", "SETTINGS", "Settings", "System", "Configure", "Update system-level configuration", true),
        new("Settings.Hospital.View", "SETTINGS", "Settings", "Hospital", "View", "View hospital-level configuration"),
        new("Settings.Hospital.Configure", "SETTINGS", "Settings", "Hospital", "Configure", "Update authorized hospital configuration"),

        // Patients
        new("Patients.Patient.View", "PATIENTS", "Patients", "Patient", "View", "View patient profiles"),
        new("Patients.Patient.ViewOwn", "PATIENTS", "Patients", "Patient", "ViewOwn", "View own patient profile"),
        new("Patients.Patient.Create", "PATIENTS", "Patients", "Patient", "Create", "Register new patients"),
        new("Patients.Patient.Edit", "PATIENTS", "Patients", "Patient", "Edit", "Update patient demographics"),
        new("Patients.Patient.Delete", "PATIENTS", "Patients", "Patient", "Delete", "Soft-delete eligible patient records"),
        new("Patients.Patient.Export", "PATIENTS", "Patients", "Patient", "Export", "Export patient lists"),
        new("Patients.Patient.Print", "PATIENTS", "Patients", "Patient", "Print", "Print patient cards and summaries"),
        new("Patients.Patient.Manage", "PATIENTS", "Patients", "Patient", "Manage", "Activate/deactivate patients and review potential duplicate records"),

        // Organization: Hospitals, Branches, Departments
        new("Hospitals.Hospital.View", "ORGANIZATION", "Hospitals", "Hospital", "View", "View hospital profiles"),
        new("Hospitals.Hospital.Create", "ORGANIZATION", "Hospitals", "Hospital", "Create", "Register new hospitals on the platform", true),
        new("Hospitals.Hospital.Edit", "ORGANIZATION", "Hospitals", "Hospital", "Edit", "Update hospital details"),
        new("Hospitals.Hospital.Manage", "ORGANIZATION", "Hospitals", "Hospital", "Manage", "Activate or deactivate hospitals", true),

        new("Branches.Branch.View", "ORGANIZATION", "Branches", "Branch", "View", "View hospital branches"),
        new("Branches.Branch.Create", "ORGANIZATION", "Branches", "Branch", "Create", "Create branches within authorized hospital"),
        new("Branches.Branch.Edit", "ORGANIZATION", "Branches", "Branch", "Edit", "Update branch details"),
        new("Branches.Branch.Manage", "ORGANIZATION", "Branches", "Branch", "Manage", "Activate or deactivate branches"),

        new("Departments.Department.View", "ORGANIZATION", "Departments", "Department", "View", "View hospital departments"),
        new("Departments.Department.Create", "ORGANIZATION", "Departments", "Department", "Create", "Create hospital/branch departments"),
        new("Departments.Department.Edit", "ORGANIZATION", "Departments", "Department", "Edit", "Update department details"),
        new("Departments.Department.Manage", "ORGANIZATION", "Departments", "Department", "Manage", "Activate or deactivate departments"),

        // Doctors
        new("Doctors.Doctor.View", "DOCTORS", "Doctors", "Doctor", "View", "View doctor directory and profiles"),
        new("Doctors.Doctor.Create", "DOCTORS", "Doctors", "Doctor", "Create", "Register new doctors"),
        new("Doctors.Doctor.Edit", "DOCTORS", "Doctors", "Doctor", "Edit", "Update doctor profiles and department assignments"),
        new("Doctors.Doctor.Manage", "DOCTORS", "Doctors", "Doctor", "Manage", "Activate or deactivate doctor profiles"),
        new("Doctors.Availability.View", "DOCTORS", "Doctors", "Availability", "View", "View doctor availability schedules and leave periods"),
        new("Doctors.Availability.Manage", "DOCTORS", "Doctors", "Availability", "Manage", "Configure doctor availability schedules and unavailable periods"),

        // Staff
        new("Staff.Staff.View", "STAFF", "Staff", "Staff", "View", "View staff directory"),
        new("Staff.Staff.Create", "STAFF", "Staff", "Staff", "Create", "Register staff members"),
        new("Staff.Staff.Edit", "STAFF", "Staff", "Staff", "Edit", "Update staff profiles"),
        new("Staff.Staff.Manage", "STAFF", "Staff", "Staff", "Manage", "Activate, deactivate, and link staff profiles"),

        // Master Data
        new("MasterData.MasterData.View", "MASTERDATA", "MasterData", "MasterData", "View", "View master data categories and values"),
        new("MasterData.MasterData.Manage", "MASTERDATA", "MasterData", "MasterData", "Manage", "Create, edit, and deactivate master data values"),

        // Appointments
        new("Appointments.Appointment.View", "APPOINTMENTS", "Appointments", "Appointment", "View", "View hospital appointments"),
        new("Appointments.Appointment.ViewOwn", "APPOINTMENTS", "Appointments", "Appointment", "ViewOwn", "View own appointments"),
        new("Appointments.Appointment.Create", "APPOINTMENTS", "Appointments", "Appointment", "Create", "Book appointments"),
        new("Appointments.Appointment.Edit", "APPOINTMENTS", "Appointments", "Appointment", "Edit", "Update appointment details"),
        new("Appointments.Appointment.Reschedule", "APPOINTMENTS", "Appointments", "Appointment", "Reschedule", "Reschedule eligible appointments"),
        new("Appointments.Appointment.Confirm", "APPOINTMENTS", "Appointments", "Appointment", "Confirm", "Confirm, mark arrived, or mark no-show for appointments"),
        new("Appointments.Appointment.Cancel", "APPOINTMENTS", "Appointments", "Appointment", "Cancel", "Cancel appointments"),
        new("Appointments.Appointment.Approve", "APPOINTMENTS", "Appointments", "Appointment", "Approve", "Approve requested appointments"),

        // OPD, Queue & Consultations
        new("OPD.OPDRegistration.View", "OPD", "OPD", "OPDRegistration", "View", "View outpatient OPD registrations"),
        new("OPD.OPDRegistration.Create", "OPD", "OPD", "OPDRegistration", "Create", "Create appointment and walk-in OPD registrations"),
        new("OPD.Queue.View", "OPD", "OPD", "Queue", "View", "View daily OPD waiting queue and tokens"),
        new("OPD.Queue.Manage", "OPD", "OPD", "Queue", "Manage", "Call next, start consultation, skip, and requeue OPD tokens"),
        new("OPD.Consultation.View", "OPD", "OPD", "Consultation", "View", "View outpatient clinical consultations and history"),
        new("OPD.Consultation.Create", "OPD", "OPD", "Consultation", "Create", "Open and record clinical OPD consultations"),
        new("OPD.Consultation.Edit", "OPD", "OPD", "Consultation", "Edit", "Update draft clinical consultations and vitals"),
        new("OPD.Consultation.Complete", "OPD", "OPD", "Consultation", "Complete", "Complete and finalize OPD clinical consultations"),

        // Clinical
        new("ClinicalRecords.Record.View", "CLINICAL", "ClinicalRecords", "Record", "View", "View patient clinical records"),
        new("ClinicalRecords.Record.ViewOwn", "CLINICAL", "ClinicalRecords", "Record", "ViewOwn", "View own clinical records"),
        new("ClinicalRecords.Record.Create", "CLINICAL", "ClinicalRecords", "Record", "Create", "Create clinical notes and vitals"),
        new("ClinicalRecords.Record.Edit", "CLINICAL", "ClinicalRecords", "Record", "Edit", "Edit unsigned clinical drafts"),
        new("ClinicalRecords.Record.Sign", "CLINICAL", "ClinicalRecords", "Record", "Sign", "Sign and lock clinical records"),
        new("ClinicalRecords.Record.Amend", "CLINICAL", "ClinicalRecords", "Record", "Amend", "Create audited clinical record amendments"),
        new("ClinicalRecords.Allergy.View", "CLINICAL", "ClinicalRecords", "Allergy", "View", "View documented patient allergies"),
        new("ClinicalRecords.Allergy.Manage", "CLINICAL", "ClinicalRecords", "Allergy", "Manage", "Record and deactivate patient allergies"),
        new("ClinicalRecords.EmergencyAccess.Use", "CLINICAL", "ClinicalRecords", "EmergencyAccess", "Use", "Invoke audited break-glass emergency clinical access"),

        // Prescriptions
        new("Prescriptions.Prescription.View", "PRESCRIPTIONS", "Prescriptions", "Prescription", "View", "View prescriptions"),
        new("Prescriptions.Prescription.ViewOwn", "PRESCRIPTIONS", "Prescriptions", "Prescription", "ViewOwn", "View own prescriptions"),
        new("Prescriptions.Prescription.Create", "PRESCRIPTIONS", "Prescriptions", "Prescription", "Create", "Create electronic prescriptions"),
        new("Prescriptions.Prescription.Approve", "PRESCRIPTIONS", "Prescriptions", "Prescription", "Approve", "Approve prescriptions"),
        new("Prescriptions.Prescription.Dispense", "PRESCRIPTIONS", "Prescriptions", "Prescription", "Dispense", "Dispense prescriptions"),

        // Laboratory
        new("Laboratory.TestMaster.View", "LABORATORY", "Laboratory", "TestMaster", "View", "View lab test catalog and profiles"),
        new("Laboratory.TestMaster.Manage", "LABORATORY", "Laboratory", "TestMaster", "Manage", "Configure lab tests, profiles, and reference bounds"),
        new("Laboratory.Order.View", "LABORATORY", "Laboratory", "Order", "View", "View laboratory orders and results"),
        new("Laboratory.Order.Create", "LABORATORY", "Laboratory", "Order", "Create", "Order laboratory tests"),
        new("Laboratory.Sample.Collect", "LABORATORY", "Laboratory", "Sample", "Collect", "Collect and label laboratory samples"),
        new("Laboratory.Result.Process", "LABORATORY", "Laboratory", "Result", "Process", "Process samples and enter results"),
        new("Laboratory.Result.Verify", "LABORATORY", "Laboratory", "Result", "Verify", "Verify entered lab results"),
        new("Laboratory.Result.Approve", "LABORATORY", "Laboratory", "Result", "Approve", "Approve and publish lab reports"),
        new("Laboratory.CriticalAlert.Acknowledge", "LABORATORY", "Laboratory", "CriticalAlert", "Acknowledge", "Acknowledge critical laboratory alerts"),
        new("Laboratory.Report.Print", "LABORATORY", "Laboratory", "Report", "Print", "Print laboratory reports"),

        // Radiology
        new("Radiology.Service.View", "RADIOLOGY", "Radiology", "Service", "View", "View imaging modalities and procedure catalog"),
        new("Radiology.Service.Manage", "RADIOLOGY", "Radiology", "Service", "Manage", "Configure radiology procedures and modalities"),
        new("Radiology.Order.View", "RADIOLOGY", "Radiology", "Order", "View", "View imaging orders and reports"),
        new("Radiology.Order.Create", "RADIOLOGY", "Radiology", "Order", "Create", "Order radiology imaging"),
        new("Radiology.Order.Schedule", "RADIOLOGY", "Radiology", "Order", "Schedule", "Schedule and execute radiology imaging studies"),
        new("Radiology.Report.Create", "RADIOLOGY", "Radiology", "Report", "Create", "Draft radiology reports"),
        new("Radiology.Report.Verify", "RADIOLOGY", "Radiology", "Report", "Verify", "Verify radiology diagnostic findings"),
        new("Radiology.Report.Approve", "RADIOLOGY", "Radiology", "Report", "Approve", "Approve radiology reports"),

        // Pharmacy
        new("Pharmacy.Medicine.View", "PHARMACY", "Pharmacy", "Medicine", "View", "View medicine catalog and batches"),
        new("Pharmacy.Medicine.Create", "PHARMACY", "Pharmacy", "Medicine", "Create", "Add medicines to catalog"),
        new("Pharmacy.Medicine.Edit", "PHARMACY", "Pharmacy", "Medicine", "Edit", "Edit medicine catalog entries"),
        new("Pharmacy.Stock.Manage", "PHARMACY", "Pharmacy", "Stock", "Manage", "Receive batches and manage pharmacy stock"),
        new("Pharmacy.Prescription.Dispense", "PHARMACY", "Pharmacy", "Prescription", "Dispense", "Dispense prescription items via FEFO/FIFO"),
        new("Pharmacy.Sale.Create", "PHARMACY", "Pharmacy", "Sale", "Create", "Process OTC pharmacy sales"),
        new("Pharmacy.Return.Process", "PHARMACY", "Pharmacy", "Return", "Process", "Process pharmacy patient returns and restock"),

        // Billing
        new("Billing.Invoice.View", "BILLING", "Billing", "Invoice", "View", "View hospital invoices"),
        new("Billing.Invoice.ViewOwn", "BILLING", "Billing", "Invoice", "ViewOwn", "View own invoices"),
        new("Billing.Invoice.Create", "BILLING", "Billing", "Invoice", "Create", "Create invoices"),
        new("Billing.Invoice.Edit", "BILLING", "Billing", "Invoice", "Edit", "Edit draft invoices"),
        new("Billing.Invoice.Approve", "BILLING", "Billing", "Invoice", "Approve", "Finalize/approve invoices"),
        new("Billing.Invoice.Cancel", "BILLING", "Billing", "Invoice", "Cancel", "Cancel eligible invoices"),
        new("Billing.Payment.Create", "BILLING", "Billing", "Payment", "Create", "Record payments and deposits"),
        new("Billing.Refund.Approve", "BILLING", "Billing", "Refund", "Approve", "Approve patient refunds"),
        new("Billing.Discount.Approve", "BILLING", "Billing", "Discount", "Approve", "Approve billing discounts"),
        new("Billing.Invoice.Print", "BILLING", "Billing", "Invoice", "Print", "Print invoices and receipts"),
        new("Billing.Tax.Manage", "BILLING", "Billing", "Tax", "Manage", "Configure tax rates and billing packages"),

        // Insurance
        new("Insurance.Provider.Manage", "INSURANCE", "Insurance", "Provider", "Manage", "Configure insurance carriers, TPAs, and patient policies"),
        new("Insurance.Claim.View", "INSURANCE", "Insurance", "Claim", "View", "View insurance policies and claims"),
        new("Insurance.Claim.Create", "INSURANCE", "Insurance", "Claim", "Create", "Submit insurance pre-auth and claims"),
        new("Insurance.Claim.Approve", "INSURANCE", "Insurance", "Claim", "Approve", "Approve claim settlements"),
        new("Insurance.Claim.Reject", "INSURANCE", "Insurance", "Claim", "Reject", "Reject or record claim denials"),

        // Inventory
        new("Inventory.Item.View", "INVENTORY", "Inventory", "Item", "View", "View inventory catalog and stock"),
        new("Inventory.Item.Create", "INVENTORY", "Inventory", "Item", "Create", "Create inventory items and requisitions"),
        new("Inventory.Item.Edit", "INVENTORY", "Inventory", "Item", "Edit", "Update inventory items and receipts"),
        new("Inventory.Supplier.Manage", "INVENTORY", "Inventory", "Supplier", "Manage", "Configure approved hospital suppliers"),
        new("Inventory.Requisition.Approve", "INVENTORY", "Inventory", "Requisition", "Approve", "Approve or reject department stock requisitions"),
        new("Inventory.PurchaseOrder.Approve", "INVENTORY", "Inventory", "PurchaseOrder", "Approve", "Approve purchase orders"),
        new("Inventory.Stock.Adjust", "INVENTORY", "Inventory", "Stock", "Adjust", "Issue stock, adjust balances, and post movements"),

        // HR
        new("HR.Employee.View", "HR", "HR", "Employee", "View", "View employee records"),
        new("HR.Employee.Create", "HR", "HR", "Employee", "Create", "Onboard employees"),
        new("HR.Employee.Edit", "HR", "HR", "Employee", "Edit", "Update employee profiles and schedules"),
        new("HR.Leave.Approve", "HR", "HR", "Leave", "Approve", "Approve staff leave requests"),
        new("HR.Payroll.Manage", "HR", "HR", "Payroll", "Manage", "Process payroll and payslips"),

        // Reports
        new("Reports.Operational.View", "REPORTS", "Reports", "Operational", "View", "View operational reports"),
        new("Reports.Clinical.View", "REPORTS", "Reports", "Clinical", "View", "View clinical reports"),
        new("Reports.Financial.View", "REPORTS", "Reports", "Financial", "View", "View financial reports"),
        new("Reports.Administrative.View", "REPORTS", "Reports", "Administrative", "View", "View administrative and compliance reports"),
        new("Reports.Report.Export", "REPORTS", "Reports", "Report", "Export", "Export reports to Excel/PDF"),
        new("Reports.Report.Print", "REPORTS", "Reports", "Report", "Print", "Print reports"),

        // Wards, Rooms & Beds
        new("Wards.Ward.View", "WARDS_BEDS", "Wards", "Ward", "View", "View hospital wards and rooms"),
        new("Wards.Ward.Manage", "WARDS_BEDS", "Wards", "Ward", "Manage", "Create, edit, and configure wards and rooms"),
        new("Beds.Bed.View", "WARDS_BEDS", "Beds", "Bed", "View", "View bed inventory and real-time occupancy"),
        new("Beds.Bed.Manage", "WARDS_BEDS", "Beds", "Bed", "Manage", "Configure beds and cleaning/maintenance statuses"),
        new("Beds.Bed.Allocate", "WARDS_BEDS", "Beds", "Bed", "Allocate", "Allocate or transfer inpatient beds"),

        // IPD Admissions, Discharge & Nursing
        new("IPD.Admission.View", "IPD", "IPD", "Admission", "View", "View inpatient admissions and census"),
        new("IPD.Admission.Create", "IPD", "IPD", "Admission", "Create", "Register inpatient admission requests"),
        new("IPD.Admission.Approve", "IPD", "IPD", "Admission", "Approve", "Approve requested inpatient admissions"),
        new("IPD.Admission.Transfer", "IPD", "IPD", "Admission", "Transfer", "Execute inpatient bed and ward transfers"),
        new("IPD.Admission.Discharge", "IPD", "IPD", "Admission", "Discharge", "Plan and finalize inpatient discharge summaries"),
        new("IPD.DischargeClearance.Doctor", "IPD", "IPD", "DischargeClearance", "Doctor", "Grant physician discharge clearance"),
        new("IPD.DischargeClearance.Nursing", "IPD", "IPD", "DischargeClearance", "Nursing", "Grant nursing discharge clearance"),
        new("IPD.DischargeClearance.Pharmacy", "IPD", "IPD", "DischargeClearance", "Pharmacy", "Grant pharmacy discharge clearance"),
        new("IPD.DischargeClearance.Billing", "IPD", "IPD", "DischargeClearance", "Billing", "Grant billing discharge clearance"),
        new("Nursing.Care.View", "IPD", "Nursing", "Care", "View", "View inpatient nursing notes, vitals, and assignments"),
        new("Nursing.Care.Record", "IPD", "Nursing", "Care", "Record", "Record nursing vitals, I/O chart, and care notes"),
        new("Nursing.MAR.Administer", "IPD", "Nursing", "MAR", "Administer", "Record Medication Administration Record (MAR) doses"),
        new("Nursing.Assignment.Manage", "IPD", "Nursing", "Assignment", "Manage", "Assign nurses to inpatient admissions and shifts"),

        // Emergency Department
        new("Emergency.Case.View", "EMERGENCY", "Emergency", "Case", "View", "View emergency department cases and triage board"),
        new("Emergency.Case.Register", "EMERGENCY", "Emergency", "Case", "Register", "Register emergency arrivals"),
        new("Emergency.Triage.Record", "EMERGENCY", "Emergency", "Triage", "Record", "Record emergency triage priority and vitals"),
        new("Emergency.Treatment.Manage", "EMERGENCY", "Emergency", "Treatment", "Manage", "Manage emergency stabilization notes and IPD admission"),
        new("Emergency.Case.Close", "EMERGENCY", "Emergency", "Case", "Close", "Discharge or refer emergency department cases"),

        // Accounts & Finance
        new("Accounts.Account.View", "ACCOUNTS", "Accounts", "Account", "View", "View chart of accounts and general ledger balances"),
        new("Accounts.Account.Manage", "ACCOUNTS", "Accounts", "Account", "Manage", "Create and manage general ledger accounts"),
        new("Accounts.Journal.View", "ACCOUNTS", "Accounts", "Journal", "View", "View general ledger journal entries and financial reports"),
        new("Accounts.Journal.Post", "ACCOUNTS", "Accounts", "Journal", "Post", "Post balanced double-entry general ledger journal entries"),

        // Operation Theatre (OT)
        new("OT.Schedule.View", "OPERATION_THEATRE", "OT", "Schedule", "View", "View operating theatres and surgery schedules"),
        new("OT.Schedule.Manage", "OPERATION_THEATRE", "OT", "Schedule", "Manage", "Create OT rooms and schedule/cancel surgeries"),
        new("OT.Record.Manage", "OPERATION_THEATRE", "OT", "Record", "Manage", "Record pre-op checklists, anesthesia, and operative notes"),

        // Blood Bank
        new("BloodBank.Inventory.View", "BLOOD_BANK", "BloodBank", "Inventory", "View", "View donors, screened blood bags, and transfusion logs"),
        new("BloodBank.Donor.Manage", "BLOOD_BANK", "BloodBank", "Donor", "Manage", "Register donors and record bag collection/screening"),
        new("BloodBank.Bag.Issue", "BLOOD_BANK", "BloodBank", "Bag", "Issue", "Perform cross-match verification and issue blood bags"),

        // Ambulance & Transport
        new("Ambulance.Vehicle.View", "AMBULANCE", "Ambulance", "Vehicle", "View", "View ambulance fleet and trip dispatch logs"),
        new("Ambulance.Trip.Dispatch", "AMBULANCE", "Ambulance", "Trip", "Dispatch", "Manage vehicles, dispatch ambulances, and complete trips"),

        // Facility, Maintenance & Biomedical Waste
        new("Facility.Maintenance.View", "FACILITY", "Facility", "Maintenance", "View", "View biomedical equipment, repair tickets, and waste logs"),
        new("Facility.Maintenance.Manage", "FACILITY", "Facility", "Maintenance", "Manage", "Register equipment and manage maintenance tickets"),
        new("Facility.Waste.Record", "FACILITY", "Facility", "Waste", "Record", "Record biomedical waste disposal manifests"),

        // Telemedicine & Patient Portal
        new("Telemedicine.Session.View", "TELEMEDICINE", "Telemedicine", "Session", "View", "View telemedicine video consultation sessions"),
        new("Telemedicine.Session.Manage", "TELEMEDICINE", "Telemedicine", "Session", "Manage", "Schedule, start, and complete telemedicine sessions"),
        new("Telemedicine.Portal.Access", "TELEMEDICINE", "Telemedicine", "Portal", "Access", "Access patient self-service portal, video joins, and feedback")
    ];
}

using HMS.Domain.Enums;

namespace HMS.Domain.Constants;

public sealed record SystemRoleDefinition(
    string Name,
    RoleCategory Category,
    bool IsPlatformRole,
    string Description);

/// <summary>
/// Authoritative catalog of all 66 mandatory HMS system roles defined in the SRS and RBAC Matrix.
/// </summary>
public static class SystemRoleCatalog
{
    public static readonly IReadOnlyList<SystemRoleDefinition> All =
    [
        // 1. Platform Administration (7)
        new("Super Administrator", RoleCategory.PlatformAdministration, true, "Platform-wide administrator managing hospitals, platform settings, global RBAC, and system audit."),
        new("System Administrator", RoleCategory.PlatformAdministration, true, "Platform systems administrator responsible for technical configuration and health monitoring."),
        new("Hospital Administrator", RoleCategory.PlatformAdministration, false, "Administrator managing an assigned hospital and its permitted branches."),
        new("Branch Administrator", RoleCategory.PlatformAdministration, false, "Administrator managing operations within an assigned hospital branch."),
        new("IT Administrator", RoleCategory.PlatformAdministration, true, "IT infrastructure and integration administrator."),
        new("Security Administrator", RoleCategory.PlatformAdministration, true, "Security policy, access control, and security event administrator."),
        new("Audit Officer", RoleCategory.PlatformAdministration, true, "Compliance and audit reviewer with read-only access to audit trails."),

        // 2. Hospital Operations (8)
        new("Receptionist", RoleCategory.HospitalOperations, false, "Front-desk staff managing patient check-in, tokens, and inquiries."),
        new("Front Desk Executive", RoleCategory.HospitalOperations, false, "Front-office coordinator handling visitor and patient assistance."),
        new("Patient Registration Officer", RoleCategory.HospitalOperations, false, "Registers new patients, verifies identity, and updates demographics."),
        new("Appointment Coordinator", RoleCategory.HospitalOperations, false, "Schedules, reschedules, and coordinates doctor appointments."),
        new("Patient Relations Executive", RoleCategory.HospitalOperations, false, "Handles patient feedback, grievances, and guest relations."),
        new("Medical Records Officer", RoleCategory.HospitalOperations, false, "Manages medical records governance, archival, and authorized disclosures."),
        new("Medical Superintendent", RoleCategory.HospitalOperations, false, "Senior clinical governance lead overseeing medical operations."),
        new("Hospital Operations Manager", RoleCategory.HospitalOperations, false, "Manages day-to-day non-clinical and operational hospital workflows."),

        // 3. Clinical Staff (16)
        new("Doctor", RoleCategory.ClinicalStaff, false, "Licensed physician providing outpatient and inpatient consultations."),
        new("Senior Doctor", RoleCategory.ClinicalStaff, false, "Senior attending physician with supervisory clinical responsibilities."),
        new("Consultant", RoleCategory.ClinicalStaff, false, "Specialist consultant physician managing referred and primary cases."),
        new("Visiting Consultant", RoleCategory.ClinicalStaff, false, "Visiting specialist physician with session-scoped clinical privileges."),
        new("Specialist", RoleCategory.ClinicalStaff, false, "Specialty-board clinician managing domain-specific care."),
        new("Surgeon", RoleCategory.ClinicalStaff, false, "Operating surgeon managing surgical bookings, procedures, and operative notes."),
        new("Resident Doctor", RoleCategory.ClinicalStaff, false, "Resident medical officer supporting inpatient and OPD care."),
        new("Intern Doctor", RoleCategory.ClinicalStaff, false, "Medical intern assisting under clinical supervision."),
        new("Nurse", RoleCategory.ClinicalStaff, false, "Registered nurse recording vitals, MAR, and nursing observations."),
        new("Head Nurse", RoleCategory.ClinicalStaff, false, "Lead nurse coordinating unit nursing care and shift handovers."),
        new("Nursing Supervisor", RoleCategory.ClinicalStaff, false, "Supervises nursing teams across wards and shifts."),
        new("Ward In-charge", RoleCategory.ClinicalStaff, false, "Manages ward bed readiness, admissions, and nursing assignments."),
        new("Clinical Assistant", RoleCategory.ClinicalStaff, false, "Supports clinicians with intake vitals and clinical preparation."),
        new("Physiotherapist", RoleCategory.ClinicalStaff, false, "Provides physiotherapy assessments and rehabilitation plans."),
        new("Dietitian", RoleCategory.ClinicalStaff, false, "Manages clinical nutrition plans and dietary orders."),
        new("Psychologist", RoleCategory.ClinicalStaff, false, "Provides behavioral health assessments and counseling notes."),

        // 4. Emergency and Inpatient Operations (5)
        new("Emergency Department Staff", RoleCategory.EmergencyAndInpatient, false, "Handles emergency registrations, triage, and acute care support."),
        new("ICU Staff", RoleCategory.EmergencyAndInpatient, false, "Critical care staff managing intensive care monitoring."),
        new("OT Staff", RoleCategory.EmergencyAndInpatient, false, "Operation theatre support staff managing surgical readiness and checklists."),
        new("Ambulance Coordinator", RoleCategory.EmergencyAndInpatient, false, "Dispatches and coordinates ambulance emergency and transfer trips."),
        new("Blood Bank Officer", RoleCategory.EmergencyAndInpatient, false, "Manages donor screening, blood inventory, cross-matching, and issue."),

        // 5. Diagnostics (5)
        new("Laboratory Technician", RoleCategory.Diagnostics, false, "Performs sample collection, processing, and laboratory result entry."),
        new("Laboratory Manager", RoleCategory.Diagnostics, false, "Verifies, approves, and manages laboratory quality and operations."),
        new("Radiologist", RoleCategory.Diagnostics, false, "Interprets imaging studies and approves radiology reports."),
        new("Radiology Technician", RoleCategory.Diagnostics, false, "Executes imaging modalities and attaches diagnostic captures."),
        new("Diagnostic Department Manager", RoleCategory.Diagnostics, false, "Oversees laboratory and radiology department operations."),

        // 6. Pharmacy (4)
        new("Pharmacist", RoleCategory.Pharmacy, false, "Dispenses verified prescriptions and counsels patients on medications."),
        new("Senior Pharmacist", RoleCategory.Pharmacy, false, "Reviews high-risk prescriptions and supervises dispensing workflows."),
        new("Pharmacy Manager", RoleCategory.Pharmacy, false, "Manages pharmacy operations, approvals, and compliance."),
        new("Pharmacy Inventory Officer", RoleCategory.Pharmacy, false, "Manages medicine batches, FEFO stock, expiry, and reorders."),

        // 7. Finance (7)
        new("Billing Executive", RoleCategory.Finance, false, "Generates OPD/IPD invoices and manages itemized service charges."),
        new("Cashier", RoleCategory.Finance, false, "Collects payments, deposits, and issues receipts."),
        new("Accountant", RoleCategory.Finance, false, "Manages general ledger, journal entries, and reconciliations."),
        new("Finance Manager", RoleCategory.Finance, false, "Approves discounts/refunds and oversees financial statements."),
        new("Insurance Coordinator", RoleCategory.Finance, false, "Handles patient insurance verification and pre-authorizations."),
        new("TPA Executive", RoleCategory.Finance, false, "Coordinates third-party administrator claims and queries."),
        new("Claims Manager", RoleCategory.Finance, false, "Approves claim submissions, settlements, and reconciliations."),

        // 8. Administrative Support (10)
        new("HR Manager", RoleCategory.AdministrativeSupport, false, "Manages employee lifecycle, leave policies, and HR governance."),
        new("HR Executive", RoleCategory.AdministrativeSupport, false, "Handles staff onboarding, attendance, and documentation."),
        new("Payroll Officer", RoleCategory.AdministrativeSupport, false, "Processes salary structures, payroll runs, and payslips."),
        new("Procurement Officer", RoleCategory.AdministrativeSupport, false, "Manages supplier sourcing, purchase requisitions, and POs."),
        new("Inventory Manager", RoleCategory.AdministrativeSupport, false, "Oversees non-pharmacy hospital inventory and stock approvals."),
        new("Storekeeper", RoleCategory.AdministrativeSupport, false, "Manages goods receipts, stock issues, and physical store counts."),
        new("Maintenance Manager", RoleCategory.AdministrativeSupport, false, "Manages facility repairs, biomedical equipment, and preventive maintenance."),
        new("Housekeeping Manager", RoleCategory.AdministrativeSupport, false, "Manages ward sanitation, bed cleaning turnaround, and waste tracking."),
        new("Security Guard", RoleCategory.AdministrativeSupport, false, "Manages physical entry/exit logs and hospital security incidents."),
        new("Ambulance Driver", RoleCategory.AdministrativeSupport, false, "Operates assigned ambulance vehicles and updates trip status."),

        // 9. External Access (4)
        new("Patient", RoleCategory.ExternalAccess, false, "Authenticated patient accessing their own portal records, appointments, and bills."),
        new("Patient Attendant", RoleCategory.ExternalAccess, false, "Authorized patient attendant viewing permitted patient updates."),
        new("External Doctor / Referring Doctor", RoleCategory.ExternalAccess, false, "External referring clinician viewing authorized referral outcomes."),
        new("Insurance Reviewer", RoleCategory.ExternalAccess, false, "External insurer/TPA reviewer inspecting authorized claim documentation.")
    ];

    public static readonly IReadOnlySet<string> SuperAdminPortalRoles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Super Administrator",
        "System Administrator",
        "IT Administrator",
        "Security Administrator",
        "Audit Officer"
    };

    public static readonly IReadOnlySet<string> HospitalAdminPortalRoles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Hospital Administrator",
        "Branch Administrator"
    };

    public static readonly IReadOnlySet<string> PatientPortalRoles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Patient",
        "Patient Attendant"
    };
}

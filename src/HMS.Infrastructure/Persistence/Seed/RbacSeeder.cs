using HMS.Domain.Constants;
using HMS.Domain.Entities.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HMS.Infrastructure.Persistence.Seed;

/// <summary>
/// Idempotently seeds all 18 permission groups, granular permissions, all 66 mandatory roles,
/// and least-privilege default role-permission mappings without creating user credentials.
/// </summary>
public static class RbacSeeder
{
    public static async Task SeedAsync(HmsDbContext dbContext, ILogger logger, CancellationToken cancellationToken = default)
    {
        // 1. Seed PermissionGroups
        var existingGroups = await dbContext.PermissionGroups
            .IgnoreQueryFilters()
            .ToDictionaryAsync(g => g.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);

        foreach (var groupDef in PermissionCatalog.Groups)
        {
            if (!existingGroups.ContainsKey(groupDef.Code))
            {
                var group = new PermissionGroup
                {
                    Code = groupDef.Code,
                    Name = groupDef.Name,
                    DisplayOrder = groupDef.DisplayOrder,
                    Description = groupDef.Description
                };
                dbContext.PermissionGroups.Add(group);
                existingGroups[group.Code] = group;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        // 2. Seed Permissions
        var existingPermissions = await dbContext.Permissions
            .IgnoreQueryFilters()
            .ToDictionaryAsync(p => p.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var addedPermissions = 0;
        foreach (var permDef in PermissionCatalog.All)
        {
            if (!existingPermissions.ContainsKey(permDef.Code))
            {
                var group = existingGroups[permDef.GroupCode];
                var permission = new Permission
                {
                    PermissionGroupId = group.Id,
                    Code = permDef.Code,
                    Module = permDef.Module,
                    Resource = permDef.Resource,
                    Action = permDef.Action,
                    Description = permDef.Description,
                    IsSystemPermission = true,
                    IsPlatformOnly = permDef.IsPlatformOnly
                };
                dbContext.Permissions.Add(permission);
                existingPermissions[permission.Code] = permission;
                addedPermissions++;
            }
        }

        if (addedPermissions > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Seeded {Count} granular permissions.", addedPermissions);
        }

        // 3. Seed all 66 Mandatory System Roles
        var existingRoles = await dbContext.Roles
            .IgnoreQueryFilters()
            .ToDictionaryAsync(r => r.Name!, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var addedRoles = 0;
        foreach (var roleDef in SystemRoleCatalog.All)
        {
            if (!existingRoles.ContainsKey(roleDef.Name))
            {
                var role = new AppRole
                {
                    Name = roleDef.Name,
                    NormalizedName = roleDef.Name.ToUpperInvariant(),
                    Description = roleDef.Description,
                    Category = roleDef.Category,
                    IsSystemRole = true,
                    IsPlatformRole = roleDef.IsPlatformRole,
                    HospitalId = null,
                    ConcurrencyStamp = Guid.NewGuid().ToString("N")
                };
                dbContext.Roles.Add(role);
                existingRoles[role.Name] = role;
                addedRoles++;
            }
        }

        if (addedRoles > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Seeded {Count} mandatory HMS system roles.", addedRoles);
        }

        // 4. Seed baseline RolePermissions idempotently (only adds missing default mappings for system roles)
        var existingMappings = await dbContext.RolePermissions
            .AsNoTracking()
            .Select(rp => new { rp.RoleId, rp.PermissionId })
            .ToListAsync(cancellationToken);

        var mappingSet = existingMappings
            .Select(m => (m.RoleId, m.PermissionId))
            .ToHashSet();

        var defaultMap = BuildDefaultRolePermissionMap();
        var addedMappings = 0;

        foreach (var roleDef in SystemRoleCatalog.All)
        {
            if (!existingRoles.TryGetValue(roleDef.Name, out var role))
                continue;

            var permCodes = defaultMap.TryGetValue(roleDef.Name, out var mapped)
                ? mapped
                : roleDef.Category switch
                {
                    Domain.Enums.RoleCategory.HospitalOperations or
                    Domain.Enums.RoleCategory.ClinicalStaff or
                    Domain.Enums.RoleCategory.EmergencyAndInpatient or
                    Domain.Enums.RoleCategory.Diagnostics or
                    Domain.Enums.RoleCategory.Pharmacy or
                    Domain.Enums.RoleCategory.Finance or
                    Domain.Enums.RoleCategory.AdministrativeSupport => ["Dashboard.Staff.View"],
                    _ => Array.Empty<string>()
                };

            foreach (var code in permCodes)
            {
                if (!existingPermissions.TryGetValue(code, out var permission))
                    continue;

                if (mappingSet.Add((role.Id, permission.Id)))
                {
                    dbContext.RolePermissions.Add(new RolePermission
                    {
                        RoleId = role.Id,
                        PermissionId = permission.Id,
                        AssignedAtUtc = DateTime.UtcNow,
                        AssignedBy = "system-seeder"
                    });
                    addedMappings++;
                }
            }
        }

        if (addedMappings > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Seeded {Count} default role-permission mappings.", addedMappings);
        }
    }

    private static Dictionary<string, string[]> BuildDefaultRolePermissionMap()
    {
        // Note: Super Administrator intentionally receives ZERO clinical patient record permissions
        // (Patients.*, ClinicalRecords.*, Prescriptions.*, Laboratory.*, Radiology.*, Pharmacy.*, Billing.*)
        return new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Super Administrator"] =
            [
                "Platform.Dashboard.View", "Platform.Hospital.View", "Platform.Hospital.Create", "Platform.Hospital.Edit",
                "Platform.Hospital.Manage", "Platform.Settings.View", "Platform.Settings.Configure",
                "Platform.FeatureFlags.Manage", "Platform.SupportAccess.Request",
                "Hospitals.Hospital.View", "Hospitals.Hospital.Create", "Hospitals.Hospital.Edit", "Hospitals.Hospital.Manage",
                "Branches.Branch.View", "Branches.Branch.Create", "Branches.Branch.Edit", "Branches.Branch.Manage",
                "Departments.Department.View", "Departments.Department.Create", "Departments.Department.Edit", "Departments.Department.Manage",
                "Doctors.Doctor.View", "Doctors.Doctor.Create", "Doctors.Doctor.Edit", "Doctors.Doctor.Manage",
                "Doctors.Availability.View", "Doctors.Availability.Manage",
                "Staff.Staff.View", "Staff.Staff.Create", "Staff.Staff.Edit", "Staff.Staff.Manage",
                "MasterData.MasterData.View", "MasterData.MasterData.Manage",
                "Users.User.View", "Users.User.Create", "Users.User.Edit", "Users.User.Deactivate",
                "Users.User.AssignRole", "Users.User.AssignPermission", "Users.User.AssignScope", "Users.User.ResetPassword",
                "Roles.Role.View", "Roles.Role.Create", "Roles.Role.Edit", "Roles.Role.Delete", "Roles.Role.Assign",
                "Roles.SystemRole.Manage", "Permissions.Permission.View", "Permissions.Permission.Manage",
                "AuditLogs.AuditLog.View", "AuditLogs.AuditLog.Export", "AuditLogs.AuthLog.View",
                "Settings.System.View", "Settings.System.Configure", "Settings.Hospital.View",
                "Reports.Administrative.View", "Reports.Report.Export", "Reports.Report.Print"
            ],
            ["System Administrator"] =
            [
                "Platform.Dashboard.View", "Platform.Hospital.View", "Platform.Settings.View", "Platform.Settings.Configure",
                "Platform.FeatureFlags.Manage", "Users.User.View", "Roles.Role.View", "Permissions.Permission.View",
                "AuditLogs.AuditLog.View", "AuditLogs.AuthLog.View", "Settings.System.View", "Settings.System.Configure"
            ],
            ["Security Administrator"] =
            [
                "Platform.Dashboard.View", "Users.User.View", "Users.User.Deactivate", "Users.User.ResetPassword",
                "Roles.Role.View", "Permissions.Permission.View", "AuditLogs.AuditLog.View", "AuditLogs.AuditLog.Export",
                "AuditLogs.AuthLog.View", "Reports.Administrative.View"
            ],
            ["Audit Officer"] =
            [
                "Platform.Dashboard.View", "Users.User.View", "Roles.Role.View", "Permissions.Permission.View",
                "AuditLogs.AuditLog.View", "AuditLogs.AuditLog.Export", "AuditLogs.AuthLog.View",
                "Reports.Administrative.View", "Reports.Report.Export", "Reports.Report.Print"
            ],
            ["IT Administrator"] =
            [
                "Platform.Dashboard.View", "Platform.Settings.View", "Settings.System.View", "AuditLogs.AuthLog.View"
            ],
            ["Hospital Administrator"] =
            [
                "Dashboard.HospitalAdmin.View",
                "Hospitals.Hospital.View", "Hospitals.Hospital.Edit",
                "Branches.Branch.View", "Branches.Branch.Create", "Branches.Branch.Edit", "Branches.Branch.Manage",
                "Departments.Department.View", "Departments.Department.Create", "Departments.Department.Edit", "Departments.Department.Manage",
                "Doctors.Doctor.View", "Doctors.Doctor.Create", "Doctors.Doctor.Edit", "Doctors.Doctor.Manage",
                "Doctors.Availability.View", "Doctors.Availability.Manage",
                "Staff.Staff.View", "Staff.Staff.Create", "Staff.Staff.Edit", "Staff.Staff.Manage",
                "MasterData.MasterData.View", "MasterData.MasterData.Manage",
                "Users.User.View", "Users.User.Create", "Users.User.Edit", "Users.User.Deactivate",
                "Users.User.AssignRole", "Users.User.AssignPermission", "Users.User.AssignScope", "Users.User.ResetPassword",
                "Roles.Role.View", "Roles.Role.Create", "Roles.Role.Edit", "Roles.Role.Delete", "Roles.Role.Assign",
                "Permissions.Permission.View", "Permissions.Permission.Manage",
                "AuditLogs.AuditLog.View", "AuditLogs.AuthLog.View",
                "Settings.Hospital.View", "Settings.Hospital.Configure",
                "Patients.Patient.View",
                "Appointments.Appointment.View", "Appointments.Appointment.Create", "Appointments.Appointment.Edit", "Appointments.Appointment.Cancel", "Appointments.Appointment.Approve", "Appointments.Appointment.Reschedule", "Appointments.Appointment.Confirm",
                "OPD.OPDRegistration.View", "OPD.OPDRegistration.Create", "OPD.Queue.View", "OPD.Queue.Manage",
                "Billing.Invoice.View", "Billing.Discount.Approve", "Billing.Refund.Approve",
                "HR.Employee.View", "HR.Employee.Create", "HR.Employee.Edit", "HR.Leave.Approve",
                "Inventory.Item.View", "Inventory.PurchaseOrder.Approve",
                "Reports.Operational.View", "Reports.Financial.View", "Reports.Administrative.View", "Reports.Report.Export", "Reports.Report.Print"
            ],
            ["Branch Administrator"] =
            [
                "Dashboard.HospitalAdmin.View",
                "Hospitals.Hospital.View", "Branches.Branch.View", "Branches.Branch.Edit",
                "Departments.Department.View", "Departments.Department.Create", "Departments.Department.Edit", "Departments.Department.Manage",
                "Doctors.Doctor.View", "Doctors.Doctor.Create", "Doctors.Doctor.Edit", "Doctors.Availability.View", "Doctors.Availability.Manage",
                "Staff.Staff.View", "Staff.Staff.Create", "Staff.Staff.Edit",
                "MasterData.MasterData.View",
                "Users.User.View", "Users.User.Create", "Users.User.Edit", "Users.User.Deactivate", "Users.User.AssignRole", "Users.User.AssignScope",
                "Roles.Role.View", "Permissions.Permission.View",
                "AuditLogs.AuditLog.View", "Settings.Hospital.View",
                "Patients.Patient.View", "Appointments.Appointment.View", "Appointments.Appointment.Create", "Appointments.Appointment.Edit", "Appointments.Appointment.Cancel", "Appointments.Appointment.Reschedule", "Appointments.Appointment.Confirm",
                "OPD.OPDRegistration.View", "OPD.OPDRegistration.Create", "OPD.Queue.View", "OPD.Queue.Manage", "Billing.Invoice.View",
                "Reports.Operational.View", "Reports.Administrative.View"
            ],
            ["Receptionist"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "Patients.Patient.Create", "Patients.Patient.Edit", "Patients.Patient.Print",
                "Appointments.Appointment.View", "Appointments.Appointment.Create", "Appointments.Appointment.Edit", "Appointments.Appointment.Cancel", "Appointments.Appointment.Reschedule", "Appointments.Appointment.Confirm",
                "OPD.OPDRegistration.View", "OPD.OPDRegistration.Create", "OPD.Queue.View", "OPD.Queue.Manage",
                "Billing.Invoice.View", "Billing.Payment.Create", "Billing.Invoice.Print"
            ],
            ["Front Desk Executive"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "Patients.Patient.Create", "Appointments.Appointment.View", "Appointments.Appointment.Create", "Appointments.Appointment.Confirm",
                "OPD.OPDRegistration.View", "OPD.OPDRegistration.Create", "OPD.Queue.View"
            ],
            ["Patient Registration Officer"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "Patients.Patient.Create", "Patients.Patient.Edit", "Patients.Patient.Manage", "Patients.Patient.Print",
                "OPD.OPDRegistration.View", "OPD.OPDRegistration.Create"
            ],
            ["Appointment Coordinator"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View", "Doctors.Availability.Manage", "MasterData.MasterData.View",
                "Patients.Patient.View", "Appointments.Appointment.View", "Appointments.Appointment.Create",
                "Appointments.Appointment.Edit", "Appointments.Appointment.Cancel", "Appointments.Appointment.Approve", "Appointments.Appointment.Reschedule", "Appointments.Appointment.Confirm",
                "OPD.OPDRegistration.View", "OPD.Queue.View"
            ],
            ["Medical Records Officer"] =
            [
                "Dashboard.Staff.View", "Patients.Patient.View", "Patients.Patient.Edit", "Patients.Patient.Manage", "Patients.Patient.Export", "Patients.Patient.Print",
                "AuditLogs.AuditLog.View"
            ],
            ["Doctor"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View", "Doctors.Availability.Manage", "MasterData.MasterData.View",
                "Patients.Patient.View", "Appointments.Appointment.View", "Appointments.Appointment.Confirm",
                "OPD.OPDRegistration.View", "OPD.Queue.View", "OPD.Queue.Manage",
                "OPD.Consultation.View", "OPD.Consultation.Create", "OPD.Consultation.Edit", "OPD.Consultation.Complete",
                "ClinicalRecords.Record.View", "ClinicalRecords.Record.Create", "ClinicalRecords.Record.Edit", "ClinicalRecords.Record.Sign", "ClinicalRecords.Record.Amend",
                "Prescriptions.Prescription.View", "Prescriptions.Prescription.Create", "Prescriptions.Prescription.Approve",
                "Laboratory.Order.View", "Laboratory.Order.Create", "Radiology.Order.View", "Radiology.Order.Create",
                "Reports.Clinical.View"
            ],
            ["Senior Doctor"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View", "Doctors.Availability.Manage", "MasterData.MasterData.View",
                "Patients.Patient.View", "Appointments.Appointment.View", "Appointments.Appointment.Confirm", "Appointments.Appointment.Reschedule",
                "OPD.OPDRegistration.View", "OPD.Queue.View", "OPD.Queue.Manage",
                "OPD.Consultation.View", "OPD.Consultation.Create", "OPD.Consultation.Edit", "OPD.Consultation.Complete",
                "ClinicalRecords.Record.View", "ClinicalRecords.Record.Create", "ClinicalRecords.Record.Edit", "ClinicalRecords.Record.Sign", "ClinicalRecords.Record.Amend", "ClinicalRecords.EmergencyAccess.Use",
                "Prescriptions.Prescription.View", "Prescriptions.Prescription.Create", "Prescriptions.Prescription.Approve",
                "Laboratory.Order.View", "Laboratory.Order.Create", "Radiology.Order.View", "Radiology.Order.Create",
                "Reports.Clinical.View"
            ],
            ["Consultant"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "Appointments.Appointment.View",
                "OPD.OPDRegistration.View", "OPD.Queue.View", "OPD.Queue.Manage",
                "OPD.Consultation.View", "OPD.Consultation.Create", "OPD.Consultation.Edit", "OPD.Consultation.Complete",
                "ClinicalRecords.Record.View", "ClinicalRecords.Record.Create", "ClinicalRecords.Record.Edit", "ClinicalRecords.Record.Sign",
                "Prescriptions.Prescription.View", "Prescriptions.Prescription.Create", "Prescriptions.Prescription.Approve",
                "Laboratory.Order.View", "Laboratory.Order.Create", "Radiology.Order.View", "Radiology.Order.Create"
            ],
            ["Surgeon"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "Appointments.Appointment.View",
                "OPD.OPDRegistration.View", "OPD.Queue.View",
                "OPD.Consultation.View", "OPD.Consultation.Create", "OPD.Consultation.Edit", "OPD.Consultation.Complete",
                "ClinicalRecords.Record.View", "ClinicalRecords.Record.Create", "ClinicalRecords.Record.Edit", "ClinicalRecords.Record.Sign",
                "Prescriptions.Prescription.View", "Prescriptions.Prescription.Create", "Laboratory.Order.View", "Laboratory.Order.Create",
                "Radiology.Order.View", "Radiology.Order.Create"
            ],
            ["Visiting Consultant"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View",
                "Patients.Patient.View", "Appointments.Appointment.View", "OPD.OPDRegistration.View", "OPD.Queue.View", "OPD.Queue.Manage",
                "OPD.Consultation.View", "OPD.Consultation.Create", "OPD.Consultation.Edit", "OPD.Consultation.Complete"
            ],
            ["Specialist"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View", "Doctors.Availability.Manage",
                "Patients.Patient.View", "Appointments.Appointment.View", "Appointments.Appointment.Confirm",
                "OPD.OPDRegistration.View", "OPD.Queue.View", "OPD.Queue.Manage",
                "OPD.Consultation.View", "OPD.Consultation.Create", "OPD.Consultation.Edit", "OPD.Consultation.Complete"
            ],
            ["Resident Doctor"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View",
                "Patients.Patient.View", "Appointments.Appointment.View", "OPD.OPDRegistration.View", "OPD.Queue.View", "OPD.Queue.Manage",
                "OPD.Consultation.View", "OPD.Consultation.Create", "OPD.Consultation.Edit", "OPD.Consultation.Complete"
            ],
            ["Medical Superintendent"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View",
                "Patients.Patient.View", "Appointments.Appointment.View", "OPD.OPDRegistration.View", "OPD.Queue.View",
                "OPD.Consultation.View", "Reports.Operational.View", "Reports.Clinical.View"
            ],
            ["Nurse"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "Appointments.Appointment.View",
                "OPD.OPDRegistration.View", "OPD.Queue.View", "OPD.Queue.Manage", "OPD.Consultation.View",
                "ClinicalRecords.Record.View", "ClinicalRecords.Record.Create", "Prescriptions.Prescription.View", "Laboratory.Order.View"
            ],
            ["Head Nurse"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View", "Doctors.Doctor.View", "Doctors.Availability.View", "MasterData.MasterData.View",
                "Patients.Patient.View", "Appointments.Appointment.View",
                "OPD.OPDRegistration.View", "OPD.Queue.View", "OPD.Queue.Manage", "OPD.Consultation.View",
                "ClinicalRecords.Record.View", "ClinicalRecords.Record.Create", "ClinicalRecords.Record.Edit",
                "Prescriptions.Prescription.View", "Laboratory.Order.View", "Reports.Clinical.View"
            ],
            ["Laboratory Technician"] =
            [
                "Dashboard.Staff.View", "Patients.Patient.View", "Laboratory.Order.View",
                "Laboratory.Sample.Collect", "Laboratory.Result.Process", "Laboratory.Report.Print"
            ],
            ["Laboratory Manager"] =
            [
                "Dashboard.Staff.View", "Patients.Patient.View", "Laboratory.Order.View", "Laboratory.Sample.Collect",
                "Laboratory.Result.Process", "Laboratory.Result.Verify", "Laboratory.Result.Approve", "Laboratory.Report.Print", "Reports.Clinical.View"
            ],
            ["Radiologist"] =
            [
                "Dashboard.Staff.View", "Patients.Patient.View", "Radiology.Order.View", "Radiology.Report.Create", "Radiology.Report.Approve"
            ],
            ["Radiology Technician"] =
            [
                "Dashboard.Staff.View", "Patients.Patient.View", "Radiology.Order.View", "Radiology.Report.Create"
            ],
            ["Pharmacist"] =
            [
                "Dashboard.Staff.View", "Patients.Patient.View", "Prescriptions.Prescription.View", "Prescriptions.Prescription.Dispense",
                "Pharmacy.Medicine.View", "Pharmacy.Prescription.Dispense"
            ],
            ["Pharmacy Manager"] =
            [
                "Dashboard.Staff.View", "Patients.Patient.View", "Prescriptions.Prescription.View", "Prescriptions.Prescription.Dispense",
                "Pharmacy.Medicine.View", "Pharmacy.Medicine.Create", "Pharmacy.Medicine.Edit", "Pharmacy.Stock.Manage", "Pharmacy.Prescription.Dispense",
                "Reports.Operational.View"
            ],
            ["Billing Executive"] =
            [
                "Dashboard.Staff.View", "Patients.Patient.View", "Billing.Invoice.View", "Billing.Invoice.Create",
                "Billing.Invoice.Edit", "Billing.Invoice.Print", "Billing.Payment.Create"
            ],
            ["Cashier"] =
            [
                "Dashboard.Staff.View", "Patients.Patient.View", "Billing.Invoice.View", "Billing.Payment.Create", "Billing.Invoice.Print"
            ],
            ["Accountant"] =
            [
                "Dashboard.Staff.View", "Billing.Invoice.View", "Reports.Financial.View", "Reports.Report.Export", "Reports.Report.Print"
            ],
            ["Finance Manager"] =
            [
                "Dashboard.Staff.View", "Billing.Invoice.View", "Billing.Invoice.Approve", "Billing.Invoice.Cancel",
                "Billing.Refund.Approve", "Billing.Discount.Approve", "Insurance.Claim.View", "Insurance.Claim.Approve",
                "Reports.Financial.View", "Reports.Report.Export", "Reports.Report.Print"
            ],
            ["HR Manager"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View",
                "Doctors.Doctor.View", "Staff.Staff.View", "Staff.Staff.Create", "Staff.Staff.Edit", "Staff.Staff.Manage",
                "MasterData.MasterData.View",
                "HR.Employee.View", "HR.Employee.Create", "HR.Employee.Edit",
                "HR.Leave.Approve", "HR.Payroll.Manage", "Reports.Administrative.View"
            ],
            ["HR Executive"] =
            [
                "Dashboard.Staff.View", "Hospitals.Hospital.View", "Branches.Branch.View", "Departments.Department.View",
                "Staff.Staff.View", "Staff.Staff.Create", "Staff.Staff.Edit", "MasterData.MasterData.View",
                "HR.Employee.View", "HR.Employee.Create", "HR.Employee.Edit"
            ],
            ["Inventory Manager"] =
            [
                "Dashboard.Staff.View", "Inventory.Item.View", "Inventory.Item.Create", "Inventory.Item.Edit", "Inventory.PurchaseOrder.Approve"
            ],
            ["Patient"] =
            [
                "Dashboard.Patient.View", "Patients.Patient.ViewOwn", "Appointments.Appointment.ViewOwn",
                "Appointments.Appointment.Create", "Appointments.Appointment.Cancel",
                "ClinicalRecords.Record.ViewOwn", "Prescriptions.Prescription.ViewOwn", "Billing.Invoice.ViewOwn"
            ],
            ["Patient Attendant"] =
            [
                "Dashboard.Patient.View", "Patients.Patient.ViewOwn", "Appointments.Appointment.ViewOwn"
            ]
        };
    }
}

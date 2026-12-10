using FluentAssertions;
using HMS.Application.DTOs;
using HMS.Application.Validators;
using HMS.Domain.Constants;
using HMS.Domain.Enums;

namespace HMS.Tests.Unit;

public sealed class Phase2RbacUnitTests
{
    [Fact]
    public void SystemRoleCatalog_ShouldContainAll66MandatoryUniqueRoles()
    {
        SystemRoleCatalog.All.Should().HaveCount(66);
        SystemRoleCatalog.All.Select(r => r.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Should().HaveCount(66);

        var requiredRoles = new[]
        {
            "Super Administrator", "System Administrator", "Hospital Administrator", "Branch Administrator",
            "IT Administrator", "Security Administrator", "Audit Officer",
            "Receptionist", "Front Desk Executive", "Patient Registration Officer", "Appointment Coordinator",
            "Patient Relations Executive", "Medical Records Officer", "Medical Superintendent", "Hospital Operations Manager",
            "Doctor", "Senior Doctor", "Consultant", "Visiting Consultant", "Specialist", "Surgeon",
            "Resident Doctor", "Intern Doctor", "Nurse", "Head Nurse", "Nursing Supervisor", "Ward In-charge",
            "Clinical Assistant", "Physiotherapist", "Dietitian", "Psychologist",
            "Emergency Department Staff", "ICU Staff", "OT Staff", "Ambulance Coordinator", "Blood Bank Officer",
            "Laboratory Technician", "Laboratory Manager", "Radiologist", "Radiology Technician", "Diagnostic Department Manager",
            "Pharmacist", "Senior Pharmacist", "Pharmacy Manager", "Pharmacy Inventory Officer",
            "Billing Executive", "Cashier", "Accountant", "Finance Manager", "Insurance Coordinator", "TPA Executive", "Claims Manager",
            "HR Manager", "HR Executive", "Payroll Officer", "Procurement Officer", "Inventory Manager", "Storekeeper",
            "Maintenance Manager", "Housekeeping Manager", "Security Guard", "Ambulance Driver",
            "Patient", "Patient Attendant", "External Doctor / Referring Doctor", "Insurance Reviewer"
        };

        requiredRoles.Should().HaveCount(66);
        var catalogNames = SystemRoleCatalog.All.Select(r => r.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var role in requiredRoles)
        {
            catalogNames.Should().Contain(role);
        }
    }

    [Fact]
    public void PermissionCatalog_ShouldFollowModuleResourceActionNamingWithoutDuplicates()
    {
        PermissionCatalog.All.Should().NotBeEmpty();
        PermissionCatalog.All.Select(p => p.Code)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Should().HaveCount(PermissionCatalog.All.Count);

        foreach (var perm in PermissionCatalog.All)
        {
            perm.Code.Should().Be($"{perm.Module}.{perm.Resource}.{perm.Action}");
            PermissionCatalog.Groups.Any(g => g.Code == perm.GroupCode).Should().BeTrue();
        }
    }

    [Fact]
    public void CreateUserValidator_ShouldRejectWeakPassword()
    {
        var validator = new CreateUserRequestValidator();
        var req = new CreateUserRequest("jdoe", "jdoe@hms.local", "John Doe", "weakpass", UserPortalType.Staff);

        var result = validator.Validate(req);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateUserRequest.Password));
    }

    [Fact]
    public void ChangePasswordValidator_ShouldRejectSamePassword()
    {
        var validator = new ChangePasswordRequestValidator();
        var req = new ChangePasswordRequest("Strong@2026!", "Strong@2026!", "Strong@2026!");

        var result = validator.Validate(req);

        result.IsValid.Should().BeFalse();
    }
}

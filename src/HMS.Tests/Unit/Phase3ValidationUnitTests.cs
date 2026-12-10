using FluentAssertions;
using HMS.Application.DTOs;
using HMS.Application.Validators;

namespace HMS.Tests.Unit;

public sealed class Phase3ValidationUnitTests
{
    [Fact]
    public void CreateHospitalValidator_ShouldRejectInvalidEmailAndEmptyName()
    {
        var validator = new CreateHospitalValidator();
        var req = new CreateHospitalRequest(
            "", "INVALID CODE!", null, null, "General",
            "123 Main St", null, "Mumbai", "Maharashtra", "400001", "India",
            "9800000000", "not-an-email");

        var result = validator.Validate(req);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Name");
        result.Errors.Should().Contain(e => e.PropertyName == "Code");
        result.Errors.Should().Contain(e => e.PropertyName == "Email");
    }

    [Fact]
    public void CreateHospitalValidator_ShouldAcceptValidIndiaLocaleDefaults()
    {
        var validator = new CreateHospitalValidator();
        var req = new CreateHospitalRequest(
            "City Care Hospital", "CITY01", "REG-1", "LIC-1", "General Hospital",
            "10 MG Road", null, "Bengaluru", "Karnataka", "560001", "India",
            "9800000001", "admin@city01.hms.local");

        validator.Validate(req).IsValid.Should().BeTrue();
    }

    [Fact]
    public void CreateDoctorValidator_ShouldRejectNegativeExperienceAndConsultationFee()
    {
        var validator = new CreateDoctorValidator();
        var req = new CreateDoctorRequest(
            Guid.NewGuid(), null, null, null, "Dr. Test", "Male", null,
            "9811111111", "doc@hms.local", "MCI-1", "MBBS", "General Medicine",
            ExperienceYears: -2, ConsultationFee: -100m, DefaultSlotDurationMinutes: 15);

        var result = validator.Validate(req);
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void CreatePatientValidator_ShouldRequirePrivacyConsentAndValidContact()
    {
        var validator = new CreatePatientValidator();
        var req = new CreatePatientRequest(
            Guid.NewGuid(), null, "Test Patient", new DateOnly(1990, 1, 1), null,
            "Male", "O+", "9876543210", "p@example.com", "General", "Walk-In",
            null, PrivacyConsentAccepted: false,
            "Addr 1", null, "City", "State", "123456", "India",
            "Emergency Contact", "Spouse", "9876543211");

        var result = validator.Validate(req);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "PrivacyConsentAccepted");
    }
}

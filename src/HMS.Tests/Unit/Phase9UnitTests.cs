using FluentAssertions;
using HMS.Application.DTOs;
using HMS.Application.Services.Phase9;
using HMS.Application.Validators;
using HMS.Domain.Constants;

namespace HMS.Tests.Unit;

public sealed class Phase9UnitTests
{
    [Fact]
    public void PermissionCatalog_ShouldContainAllPhase9OperationalAndPortalPermissions()
    {
        var expected = new[]
        {
            "OT.Schedule.View",
            "OT.Schedule.Manage",
            "OT.Record.Manage",
            "BloodBank.Inventory.View",
            "BloodBank.Donor.Manage",
            "BloodBank.Bag.Issue",
            "Ambulance.Vehicle.View",
            "Ambulance.Trip.Dispatch",
            "Facility.Maintenance.View",
            "Facility.Maintenance.Manage",
            "Facility.Waste.Record",
            "Telemedicine.Session.View",
            "Telemedicine.Session.Manage",
            "Telemedicine.Portal.Access"
        };

        var codes = PermissionCatalog.All.Select(p => p.Code).ToHashSet(StringComparer.Ordinal);
        foreach (var code in expected)
        {
            codes.Should().Contain(code);
        }
    }

    [Fact]
    public void TelemedicineAdapter_AndPhase9Validators_ShouldGenerateUrlsAndRejectInvalidInputs()
    {
        var adapter = new DefaultTelemedicineProviderAdapter();
        var (url, token) = adapter.ProvisionMeetingRoom("H1-TEL-20261212-00001", DateTime.UtcNow.AddHours(1));
        adapter.ProviderName.Should().Be("HMS-WebRTC-Bridge");
        url.Should().Contain("H1-TEL-20261212-00001");
        token.Should().NotBeNullOrWhiteSpace();

        new ScheduleSurgeryValidator().Validate(new ScheduleSurgeryRequest
        {
            HospitalId = Guid.NewGuid(),
            BranchId = Guid.NewGuid(),
            OperatingTheatreId = Guid.NewGuid(),
            PatientId = Guid.NewGuid(),
            LeadSurgeonDoctorId = Guid.NewGuid(),
            ProcedureName = "Appendectomy",
            ScheduledStartUtc = DateTime.UtcNow.AddHours(2),
            ScheduledEndUtc = DateTime.UtcNow.AddHours(1)
        }).IsValid.Should().BeFalse();

        new SubmitPatientFeedbackValidator().Validate(new SubmitPatientFeedbackRequest
        {
            Rating = 6,
            Category = "Care",
            Comments = "No"
        }).IsValid.Should().BeFalse();
    }
}

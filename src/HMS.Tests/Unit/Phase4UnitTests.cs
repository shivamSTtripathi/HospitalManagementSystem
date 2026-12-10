using FluentAssertions;
using HMS.Application.DTOs;
using HMS.Application.Services.Phase4;
using HMS.Application.Validators;
using HMS.Domain.Constants;
using HMS.Domain.Enums;

namespace HMS.Tests.Unit;

public sealed class Phase4UnitTests
{
    [Fact]
    public void PermissionCatalog_ShouldContainAllPhase4PermissionsWithExpectedConventions()
    {
        var expectedPhase4Codes = new[]
        {
            "Doctors.Availability.View",
            "Doctors.Availability.Manage",
            "Appointments.Appointment.View",
            "Appointments.Appointment.Create",
            "Appointments.Appointment.Edit",
            "Appointments.Appointment.Cancel",
            "Appointments.Appointment.Reschedule",
            "Appointments.Appointment.Confirm",
            "OPD.OPDRegistration.View",
            "OPD.OPDRegistration.Create",
            "OPD.Queue.View",
            "OPD.Queue.Manage",
            "OPD.Consultation.View",
            "OPD.Consultation.Create",
            "OPD.Consultation.Edit",
            "OPD.Consultation.Complete"
        };

        var codes = PermissionCatalog.All.Select(p => p.Code).ToHashSet(StringComparer.Ordinal);
        foreach (var code in expectedPhase4Codes)
        {
            codes.Should().Contain(code);
        }
    }

    [Fact]
    public void CreateDoctorAvailabilityValidator_ShouldRejectInvalidTimeRangesAndBreaksOutsideWindow()
    {
        var validator = new CreateDoctorAvailabilityValidator();

        var invertedTime = new CreateDoctorAvailabilityRequest
        {
            HospitalId = Guid.NewGuid(),
            BranchId = Guid.NewGuid(),
            DoctorId = Guid.NewGuid(),
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(14, 0),
            EndTime = new TimeOnly(10, 0),
            SlotDurationMinutes = 15
        };
        validator.Validate(invertedTime).IsValid.Should().BeFalse();

        var breakOutsideWindow = new CreateDoctorAvailabilityRequest
        {
            HospitalId = Guid.NewGuid(),
            BranchId = Guid.NewGuid(),
            DoctorId = Guid.NewGuid(),
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(17, 0),
            BreakStartTime = new TimeOnly(16, 30),
            BreakEndTime = new TimeOnly(17, 30),
            SlotDurationMinutes = 15
        };
        validator.Validate(breakOutsideWindow).IsValid.Should().BeFalse();

        var valid = new CreateDoctorAvailabilityRequest
        {
            HospitalId = Guid.NewGuid(),
            BranchId = Guid.NewGuid(),
            DoctorId = Guid.NewGuid(),
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(17, 0),
            BreakStartTime = new TimeOnly(13, 0),
            BreakEndTime = new TimeOnly(14, 0),
            SlotDurationMinutes = 15
        };
        validator.Validate(valid).IsValid.Should().BeTrue();
    }

    [Fact]
    public void CreateAppointmentAndCancelValidators_ShouldEnforceBusinessValidationRules()
    {
        var createValidator = new CreateAppointmentValidator();
        var invalidEnd = new CreateAppointmentRequest
        {
            HospitalId = Guid.NewGuid(),
            BranchId = Guid.NewGuid(),
            DepartmentId = Guid.NewGuid(),
            DoctorId = Guid.NewGuid(),
            PatientId = Guid.NewGuid(),
            AppointmentDate = new DateOnly(2026, 12, 21),
            StartTime = new TimeOnly(11, 0),
            EndTime = new TimeOnly(10, 30)
        };
        createValidator.Validate(invalidEnd).IsValid.Should().BeFalse();

        var cancelValidator = new CancelAppointmentValidator();
        cancelValidator.Validate(new CancelAppointmentRequest { CancellationReason = "" }).IsValid.Should().BeFalse();
        cancelValidator.Validate(new CancelAppointmentRequest { CancellationReason = "Patient unavailable" }).IsValid.Should().BeTrue();
    }

    [Fact]
    public void CreateConsultationValidator_ShouldRejectMissingComplaintOrImpossibleVitals()
    {
        var validator = new CreateConsultationValidator();

        var missingComplaint = new CreateConsultationRequest
        {
            OpdRegistrationId = Guid.NewGuid(),
            ChiefComplaint = ""
        };
        validator.Validate(missingComplaint).IsValid.Should().BeFalse();

        var invalidVitals = new CreateConsultationRequest
        {
            OpdRegistrationId = Guid.NewGuid(),
            ChiefComplaint = "Fever and cough",
            Vitals = new UpsertConsultationVitalsRequest
            {
                TemperatureCelsius = 99m,
                SpO2Percent = 120m
            }
        };
        validator.Validate(invalidVitals).IsValid.Should().BeFalse();

        var valid = new CreateConsultationRequest
        {
            OpdRegistrationId = Guid.NewGuid(),
            ChiefComplaint = "Fever and cough for 2 days",
            PreliminaryDiagnosis = "Acute viral upper respiratory infection",
            Vitals = new UpsertConsultationVitalsRequest
            {
                TemperatureCelsius = 38.2m,
                SystolicBp = 120,
                DiastolicBp = 80,
                PulseRate = 84,
                SpO2Percent = 98m
            }
        };
        validator.Validate(valid).IsValid.Should().BeTrue();
    }

    [Fact]
    public void OpdTimeHelper_ShouldConvertAsiaKolkataLocalTimeToUtcAccurately()
    {
        // IST is UTC+05:30 -> 09:00 IST == 03:30 UTC
        var date = new DateOnly(2026, 12, 21);
        var time = new TimeOnly(9, 0);

        var utc = OpdTimeHelper.LocalToUtc(date, time, "Asia/Kolkata");
        utc.Should().Be(new DateTime(2026, 12, 21, 3, 30, 0, DateTimeKind.Utc));

        var backToLocal = OpdTimeHelper.UtcToLocal(utc, "Asia/Kolkata");
        backToLocal.Hour.Should().Be(9);
        backToLocal.Minute.Should().Be(0);
    }
}

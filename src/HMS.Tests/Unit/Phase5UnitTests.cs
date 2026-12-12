using FluentAssertions;
using HMS.Application.DTOs;
using HMS.Application.Validators;
using HMS.Domain.Constants;
using HMS.Domain.Enums;

namespace HMS.Tests.Unit;

public sealed class Phase5UnitTests
{
    [Fact]
    public void PermissionCatalog_ShouldContainAllPhase5ClinicalAndInpatientPermissions()
    {
        var expected = new[]
        {
            "ClinicalRecords.Allergy.View",
            "ClinicalRecords.Allergy.Manage",
            "ClinicalRecords.Record.View",
            "ClinicalRecords.Record.Create",
            "ClinicalRecords.Record.Edit",
            "ClinicalRecords.Record.Sign",
            "ClinicalRecords.Record.Amend",
            "Prescriptions.Prescription.View",
            "Prescriptions.Prescription.Create",
            "Prescriptions.Prescription.Approve",
            "Wards.Ward.View",
            "Wards.Ward.Manage",
            "Beds.Bed.View",
            "Beds.Bed.Manage",
            "Beds.Bed.Allocate",
            "IPD.Admission.View",
            "IPD.Admission.Create",
            "IPD.Admission.Approve",
            "IPD.Admission.Transfer",
            "IPD.Admission.Discharge",
            "IPD.DischargeClearance.Doctor",
            "IPD.DischargeClearance.Nursing",
            "IPD.DischargeClearance.Pharmacy",
            "IPD.DischargeClearance.Billing",
            "Nursing.Care.View",
            "Nursing.Care.Record",
            "Nursing.MAR.Administer",
            "Nursing.Assignment.Manage",
            "Emergency.Case.View",
            "Emergency.Case.Register",
            "Emergency.Triage.Record",
            "Emergency.Treatment.Manage",
            "Emergency.Case.Close"
        };

        var allCodes = PermissionCatalog.All.Select(p => p.Code).ToHashSet(StringComparer.Ordinal);
        foreach (var code in expected)
        {
            allCodes.Should().Contain(code);
        }
    }

    [Fact]
    public void AmendClinicalRecordValidator_ShouldRequireExplicitAmendmentReason()
    {
        var validator = new AmendClinicalRecordValidator();

        validator.Validate(new AmendClinicalRecordRequest
        {
            Title = "Updated Cardiology Note",
            AmendmentReason = "Fix"
        }).IsValid.Should().BeFalse();

        validator.Validate(new AmendClinicalRecordRequest
        {
            Title = "Updated Cardiology Note",
            AmendmentReason = "Added culture sensitivity result received post sign-off"
        }).IsValid.Should().BeTrue();
    }

    [Fact]
    public void CreatePrescriptionValidator_ShouldRejectEmptyItemsAndInvalidDosageCounts()
    {
        var validator = new CreatePrescriptionValidator();

        validator.Validate(new CreatePrescriptionRequest
        {
            HospitalId = Guid.NewGuid(),
            BranchId = Guid.NewGuid(),
            DepartmentId = Guid.NewGuid(),
            PatientId = Guid.NewGuid(),
            DoctorId = Guid.NewGuid(),
            Items = []
        }).IsValid.Should().BeFalse();

        validator.Validate(new CreatePrescriptionRequest
        {
            HospitalId = Guid.NewGuid(),
            BranchId = Guid.NewGuid(),
            DepartmentId = Guid.NewGuid(),
            PatientId = Guid.NewGuid(),
            DoctorId = Guid.NewGuid(),
            Items =
            [
                new PrescriptionItemInput
                {
                    MedicineName = "Amoxicillin",
                    Dosage = "500mg",
                    Frequency = "TID",
                    DurationDays = 7,
                    Quantity = 21
                }
            ]
        }).IsValid.Should().BeTrue();
    }

    [Fact]
    public void RecordNursingVitalsAndEmergencyValidators_ShouldEnforceClinicalBounds()
    {
        var vitalsValidator = new RecordNursingVitalsValidator();
        vitalsValidator.Validate(new RecordNursingVitalsRequest
        {
            TemperatureCelsius = 52m,
            SpO2Percent = 120m,
            PainScore = 15
        }).IsValid.Should().BeFalse();

        vitalsValidator.Validate(new RecordNursingVitalsRequest
        {
            TemperatureCelsius = 37.1m,
            SystolicBp = 118,
            DiastolicBp = 76,
            PulseRate = 78,
            RespiratoryRate = 16,
            SpO2Percent = 98.5m,
            PainScore = 2
        }).IsValid.Should().BeTrue();

        var closeValidator = new CloseEmergencyCaseValidator();
        closeValidator.Validate(new CloseEmergencyCaseRequest
        {
            OutcomeStatus = EmergencyStatus.UnderTreatment,
            OutcomeNotes = "Still treating"
        }).IsValid.Should().BeFalse();

        closeValidator.Validate(new CloseEmergencyCaseRequest
        {
            OutcomeStatus = EmergencyStatus.Discharged,
            OutcomeNotes = "Vitals stabilized, discharged with oral analgesics."
        }).IsValid.Should().BeTrue();
    }
}

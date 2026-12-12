using FluentValidation;
using HMS.Application.DTOs;
using HMS.Domain.Enums;

namespace HMS.Application.Validators;

public sealed class CreatePatientAllergyValidator : AbstractValidator<CreatePatientAllergyRequest>
{
    public CreatePatientAllergyValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.Allergen).NotEmpty().MaximumLength(150);
        RuleFor(x => x.AllergyType).NotEmpty().MaximumLength(60);
        RuleFor(x => x.Severity).IsInEnum();
        RuleFor(x => x.Reaction).MaximumLength(500);
    }
}

public sealed class CreateClinicalRecordValidator : AbstractValidator<CreateClinicalRecordRequest>
{
    public CreateClinicalRecordValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.DepartmentId).NotEmpty();
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.DoctorId).NotEmpty();
        RuleFor(x => x.RecordType).NotEmpty().MaximumLength(60);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Diagnosis).MaximumLength(1000);
    }
}

public sealed class UpdateClinicalRecordValidator : AbstractValidator<UpdateClinicalRecordRequest>
{
    public UpdateClinicalRecordValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Diagnosis).MaximumLength(1000);
    }
}

public sealed class AmendClinicalRecordValidator : AbstractValidator<AmendClinicalRecordRequest>
{
    public AmendClinicalRecordValidator()
    {
        RuleFor(x => x.AmendmentReason).NotEmpty().MinimumLength(5).MaximumLength(500);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Diagnosis).MaximumLength(1000);
    }
}

public sealed class PrescriptionItemInputValidator : AbstractValidator<PrescriptionItemInput>
{
    public PrescriptionItemInputValidator()
    {
        RuleFor(x => x.MedicineName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.DosageForm).NotEmpty().MaximumLength(60);
        RuleFor(x => x.Dosage).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Route).NotEmpty().MaximumLength(60);
        RuleFor(x => x.Frequency).NotEmpty().MaximumLength(80);
        RuleFor(x => x.DurationDays).InclusiveBetween(1, 365);
        RuleFor(x => x.Quantity).InclusiveBetween(1, 5000);
    }
}

public sealed class CreatePrescriptionValidator : AbstractValidator<CreatePrescriptionRequest>
{
    public CreatePrescriptionValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.DepartmentId).NotEmpty();
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.DoctorId).NotEmpty();
        RuleFor(x => x.Items).NotEmpty().WithMessage("At least one medication item is required.");
        RuleForEach(x => x.Items).SetValidator(new PrescriptionItemInputValidator());
    }
}

public sealed class CreateWardValidator : AbstractValidator<CreateWardRequest>
{
    public CreateWardValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30).Matches("^[A-Za-z0-9_-]+$");
        RuleFor(x => x.WardCategory).NotEmpty().MaximumLength(80);
        RuleFor(x => x.TotalCapacity).InclusiveBetween(1, 1000);
    }
}

public sealed class CreateRoomValidator : AbstractValidator<CreateRoomRequest>
{
    public CreateRoomValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.WardId).NotEmpty();
        RuleFor(x => x.RoomNumber).NotEmpty().MaximumLength(40);
        RuleFor(x => x.RoomType).NotEmpty().MaximumLength(80);
        RuleFor(x => x.DailyCharge).GreaterThanOrEqualTo(0);
    }
}

public sealed class CreateBedValidator : AbstractValidator<CreateBedRequest>
{
    public CreateBedValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.WardId).NotEmpty();
        RuleFor(x => x.BedNumber).NotEmpty().MaximumLength(40);
        RuleFor(x => x.BedCategory).NotEmpty().MaximumLength(80);
        RuleFor(x => x.DailyRate).GreaterThanOrEqualTo(0);
    }
}

public sealed class CreateAdmissionValidator : AbstractValidator<CreateAdmissionRequest>
{
    public CreateAdmissionValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.DepartmentId).NotEmpty();
        RuleFor(x => x.DoctorId).NotEmpty();
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.AdmissionType).IsInEnum();
        RuleFor(x => x.AdmittingDiagnosis).NotEmpty().MaximumLength(1000);
    }
}

public sealed class AllocateOrTransferBedValidator : AbstractValidator<AllocateOrTransferBedRequest>
{
    public AllocateOrTransferBedValidator()
    {
        RuleFor(x => x.TargetBedId).NotEmpty();
        RuleFor(x => x.TransferReason).MaximumLength(300);
    }
}

public sealed class CreateIpdProgressNoteValidator : AbstractValidator<CreateIpdProgressNoteRequest>
{
    public CreateIpdProgressNoteValidator()
    {
        RuleFor(x => x.NoteType).NotEmpty().MaximumLength(60);
        RuleFor(x => x.ClinicalSummary).NotEmpty().MaximumLength(4000);
    }
}

public sealed class PlanDischargeValidator : AbstractValidator<PlanDischargeRequest>
{
    public PlanDischargeValidator()
    {
        RuleFor(x => x.FinalDiagnosis).NotEmpty().MaximumLength(1000);
    }
}

public sealed class FinalizeDischargeValidator : AbstractValidator<FinalizeDischargeRequest>
{
    public FinalizeDischargeValidator()
    {
        RuleFor(x => x.FinalDiagnosis).NotEmpty().MaximumLength(1000);
    }
}

public sealed class AssignNurseValidator : AbstractValidator<AssignNurseRequest>
{
    public AssignNurseValidator()
    {
        RuleFor(x => x.NurseUserId).NotEmpty();
        RuleFor(x => x.NurseName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.ShiftName).NotEmpty().MaximumLength(60);
    }
}

public sealed class RecordNursingVitalsValidator : AbstractValidator<RecordNursingVitalsRequest>
{
    public RecordNursingVitalsValidator()
    {
        RuleFor(x => x.TemperatureCelsius).InclusiveBetween(30m, 45m).When(x => x.TemperatureCelsius.HasValue);
        RuleFor(x => x.SystolicBp).InclusiveBetween(40, 300).When(x => x.SystolicBp.HasValue);
        RuleFor(x => x.DiastolicBp).InclusiveBetween(20, 200).When(x => x.DiastolicBp.HasValue);
        RuleFor(x => x.PulseRate).InclusiveBetween(20, 260).When(x => x.PulseRate.HasValue);
        RuleFor(x => x.RespiratoryRate).InclusiveBetween(4, 80).When(x => x.RespiratoryRate.HasValue);
        RuleFor(x => x.SpO2Percent).InclusiveBetween(30m, 100m).When(x => x.SpO2Percent.HasValue);
        RuleFor(x => x.PainScore).InclusiveBetween(0, 10).When(x => x.PainScore.HasValue);
    }
}

public sealed class CreateNursingNoteValidator : AbstractValidator<CreateNursingNoteRequest>
{
    public CreateNursingNoteValidator()
    {
        RuleFor(x => x.NoteCategory).NotEmpty().MaximumLength(60);
        RuleFor(x => x.Notes).NotEmpty().MaximumLength(4000);
    }
}

public sealed class ScheduleMarValidator : AbstractValidator<ScheduleMarRequest>
{
    public ScheduleMarValidator()
    {
        RuleFor(x => x.MedicationName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Dosage).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Route).NotEmpty().MaximumLength(60);
    }
}

public sealed class RegisterEmergencyCaseValidator : AbstractValidator<RegisterEmergencyCaseRequest>
{
    public RegisterEmergencyCaseValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.PatientName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.TriageCategory).IsInEnum();
        RuleFor(x => x.ChiefComplaint).NotEmpty().MaximumLength(1000);
    }
}

public sealed class RecordTriageValidator : AbstractValidator<RecordTriageRequest>
{
    public RecordTriageValidator()
    {
        RuleFor(x => x.TriageLevel).IsInEnum();
        RuleFor(x => x.ConsciousnessLevel).NotEmpty().MaximumLength(40);
        RuleFor(x => x.TemperatureCelsius).InclusiveBetween(30m, 45m).When(x => x.TemperatureCelsius.HasValue);
        RuleFor(x => x.SystolicBp).InclusiveBetween(40, 300).When(x => x.SystolicBp.HasValue);
        RuleFor(x => x.SpO2Percent).InclusiveBetween(30m, 100m).When(x => x.SpO2Percent.HasValue);
    }
}

public sealed class AdmitEmergencyToIpdValidator : AbstractValidator<AdmitEmergencyToIpdRequest>
{
    public AdmitEmergencyToIpdValidator()
    {
        RuleFor(x => x.DepartmentId).NotEmpty();
        RuleFor(x => x.DoctorId).NotEmpty();
        RuleFor(x => x.AdmittingDiagnosis).NotEmpty().MaximumLength(1000);
    }
}

public sealed class CloseEmergencyCaseValidator : AbstractValidator<CloseEmergencyCaseRequest>
{
    public CloseEmergencyCaseValidator()
    {
        RuleFor(x => x.OutcomeStatus)
            .Must(s => s is EmergencyStatus.Discharged or EmergencyStatus.ReferredOut)
            .WithMessage("Emergency close outcome must be Discharged or ReferredOut.");
        RuleFor(x => x.OutcomeNotes).NotEmpty().MaximumLength(1000);
    }
}

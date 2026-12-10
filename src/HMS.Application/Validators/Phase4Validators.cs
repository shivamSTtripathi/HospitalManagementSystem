using FluentValidation;
using HMS.Application.DTOs;

namespace HMS.Application.Validators;

public sealed class CreateDoctorAvailabilityValidator : AbstractValidator<CreateDoctorAvailabilityRequest>
{
    public CreateDoctorAvailabilityValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.DoctorId).NotEmpty();
        RuleFor(x => x.DayOfWeek).IsInEnum();
        RuleFor(x => x.SlotDurationMinutes).InclusiveBetween(5, 120);
        RuleFor(x => x.EndTime)
            .GreaterThan(x => x.StartTime)
            .WithMessage("End time must be after start time.");

        When(x => x.BreakStartTime.HasValue || x.BreakEndTime.HasValue, () =>
        {
            RuleFor(x => x.BreakStartTime).NotNull().WithMessage("Break start time is required when break end time is specified.");
            RuleFor(x => x.BreakEndTime).NotNull().WithMessage("Break end time is required when break start time is specified.");
            RuleFor(x => x)
                .Must(x => x.BreakStartTime!.Value < x.BreakEndTime!.Value)
                .WithMessage("Break end time must be after break start time.")
                .Must(x => x.BreakStartTime!.Value >= x.StartTime && x.BreakEndTime!.Value <= x.EndTime)
                .WithMessage("Break period must lie within the working schedule window.");
        });
    }
}

public sealed class UpdateDoctorAvailabilityValidator : AbstractValidator<UpdateDoctorAvailabilityRequest>
{
    public UpdateDoctorAvailabilityValidator()
    {
        RuleFor(x => x.SlotDurationMinutes).InclusiveBetween(5, 120);
        RuleFor(x => x.EndTime)
            .GreaterThan(x => x.StartTime)
            .WithMessage("End time must be after start time.");

        When(x => x.BreakStartTime.HasValue || x.BreakEndTime.HasValue, () =>
        {
            RuleFor(x => x.BreakStartTime).NotNull().WithMessage("Break start time is required when break end time is specified.");
            RuleFor(x => x.BreakEndTime).NotNull().WithMessage("Break end time is required when break start time is specified.");
            RuleFor(x => x)
                .Must(x => x.BreakStartTime!.Value < x.BreakEndTime!.Value)
                .WithMessage("Break end time must be after break start time.")
                .Must(x => x.BreakStartTime!.Value >= x.StartTime && x.BreakEndTime!.Value <= x.EndTime)
                .WithMessage("Break period must lie within the working schedule window.");
        });
    }
}

public sealed class CreateDoctorUnavailablePeriodValidator : AbstractValidator<CreateDoctorUnavailablePeriodRequest>
{
    public CreateDoctorUnavailablePeriodValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.DoctorId).NotEmpty();
        RuleFor(x => x.PeriodType).IsInEnum();
        RuleFor(x => x.EndDateTimeLocal)
            .GreaterThan(x => x.StartDateTimeLocal)
            .WithMessage("Unavailable end time must be after start time.");
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(300);
    }
}

public sealed class CreateAppointmentValidator : AbstractValidator<CreateAppointmentRequest>
{
    public CreateAppointmentValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.DepartmentId).NotEmpty();
        RuleFor(x => x.DoctorId).NotEmpty();
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.AppointmentDate).NotEmpty();
        RuleFor(x => x.EndTime)
            .GreaterThan(x => x.StartTime)
            .WithMessage("Appointment end time must be after start time.");
        RuleFor(x => x)
            .Must(x => (x.EndTime - x.StartTime).TotalMinutes <= 240)
            .WithMessage("Appointment duration cannot exceed 240 minutes.");
        RuleFor(x => x.AppointmentType).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ConsultationType).NotEmpty().MaximumLength(100);
        RuleFor(x => x.BookingSource).NotEmpty().MaximumLength(64);
        RuleFor(x => x.ReasonForVisit).MaximumLength(500);
        RuleFor(x => x.Notes).MaximumLength(1000);
    }
}

public sealed class UpdateAppointmentValidator : AbstractValidator<UpdateAppointmentRequest>
{
    public UpdateAppointmentValidator()
    {
        RuleFor(x => x.AppointmentType).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ConsultationType).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ReasonForVisit).MaximumLength(500);
        RuleFor(x => x.Notes).MaximumLength(1000);
    }
}

public sealed class RescheduleAppointmentValidator : AbstractValidator<RescheduleAppointmentRequest>
{
    public RescheduleAppointmentValidator()
    {
        RuleFor(x => x.NewAppointmentDate).NotEmpty();
        RuleFor(x => x.NewEndTime)
            .GreaterThan(x => x.NewStartTime)
            .WithMessage("New appointment end time must be after start time.");
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Notes).MaximumLength(1000);
    }
}

public sealed class CancelAppointmentValidator : AbstractValidator<CancelAppointmentRequest>
{
    public CancelAppointmentValidator()
    {
        RuleFor(x => x.CancellationReason).NotEmpty().MinimumLength(3).MaximumLength(300);
    }
}

public sealed class CreateOpdRegistrationValidator : AbstractValidator<CreateOpdRegistrationRequest>
{
    public CreateOpdRegistrationValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.DepartmentId).NotEmpty();
        RuleFor(x => x.DoctorId).NotEmpty();
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.PriorityOrder).InclusiveBetween(0, 100);
        RuleFor(x => x.ChiefComplaint).MaximumLength(500);
        RuleFor(x => x.Notes).MaximumLength(1000);
    }
}

public sealed class UpsertConsultationVitalsValidator : AbstractValidator<UpsertConsultationVitalsRequest>
{
    public UpsertConsultationVitalsValidator()
    {
        RuleFor(x => x.TemperatureCelsius).InclusiveBetween(30m, 45m).When(x => x.TemperatureCelsius.HasValue);
        RuleFor(x => x.SystolicBp).InclusiveBetween(40, 300).When(x => x.SystolicBp.HasValue);
        RuleFor(x => x.DiastolicBp).InclusiveBetween(20, 200).When(x => x.DiastolicBp.HasValue);
        RuleFor(x => x.PulseRate).InclusiveBetween(20, 260).When(x => x.PulseRate.HasValue);
        RuleFor(x => x.RespiratoryRate).InclusiveBetween(4, 80).When(x => x.RespiratoryRate.HasValue);
        RuleFor(x => x.SpO2Percent).InclusiveBetween(30m, 100m).When(x => x.SpO2Percent.HasValue);
        RuleFor(x => x.WeightKg).InclusiveBetween(0.5m, 500m).When(x => x.WeightKg.HasValue);
        RuleFor(x => x.HeightCm).InclusiveBetween(20m, 300m).When(x => x.HeightCm.HasValue);
    }
}

public sealed class CreateConsultationValidator : AbstractValidator<CreateConsultationRequest>
{
    public CreateConsultationValidator()
    {
        RuleFor(x => x.OpdRegistrationId).NotEmpty();
        RuleFor(x => x.ChiefComplaint).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.Symptoms).MaximumLength(2000);
        RuleFor(x => x.ClinicalObservations).MaximumLength(4000);
        RuleFor(x => x.ExaminationNotes).MaximumLength(4000);
        RuleFor(x => x.PreliminaryDiagnosis).MaximumLength(1000);
        RuleFor(x => x.DoctorNotes).MaximumLength(4000);
        When(x => x.Vitals is not null, () => RuleFor(x => x.Vitals!).SetValidator(new UpsertConsultationVitalsValidator()));
    }
}

public sealed class UpdateConsultationValidator : AbstractValidator<UpdateConsultationRequest>
{
    public UpdateConsultationValidator()
    {
        RuleFor(x => x.ChiefComplaint).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.Symptoms).MaximumLength(2000);
        RuleFor(x => x.ClinicalObservations).MaximumLength(4000);
        RuleFor(x => x.ExaminationNotes).MaximumLength(4000);
        RuleFor(x => x.PreliminaryDiagnosis).MaximumLength(1000);
        RuleFor(x => x.DoctorNotes).MaximumLength(4000);
        When(x => x.Vitals is not null, () => RuleFor(x => x.Vitals!).SetValidator(new UpsertConsultationVitalsValidator()));
    }
}

public sealed class CompleteConsultationValidator : AbstractValidator<CompleteConsultationRequest>
{
    public CompleteConsultationValidator()
    {
        RuleFor(x => x.ChiefComplaint).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.Symptoms).MaximumLength(2000);
        RuleFor(x => x.ClinicalObservations).MaximumLength(4000);
        RuleFor(x => x.ExaminationNotes).MaximumLength(4000);
        RuleFor(x => x.PreliminaryDiagnosis).MaximumLength(1000);
        RuleFor(x => x.DoctorNotes).MaximumLength(4000);
        When(x => x.Vitals is not null, () => RuleFor(x => x.Vitals!).SetValidator(new UpsertConsultationVitalsValidator()));
    }
}

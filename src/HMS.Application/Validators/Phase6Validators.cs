using FluentValidation;
using HMS.Application.DTOs;

namespace HMS.Application.Validators;

public sealed class CreateLabTestMasterValidator : AbstractValidator<CreateLabTestMasterRequest>
{
    public CreateLabTestMasterValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(40).Matches("^[A-Za-z0-9_-]+$");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(80);
        RuleFor(x => x.SampleType).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
        RuleFor(x => x.TurnaroundHours).InclusiveBetween(1, 720);
        RuleFor(x => x.NormalRangeHigh)
            .GreaterThanOrEqualTo(x => x.NormalRangeLow!.Value)
            .When(x => x.NormalRangeLow.HasValue && x.NormalRangeHigh.HasValue);
    }
}

public sealed class CreateLabTestProfileValidator : AbstractValidator<CreateLabTestProfileRequest>
{
    public CreateLabTestProfileValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.ProfileCode).NotEmpty().MaximumLength(40).Matches("^[A-Za-z0-9_-]+$");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
        RuleFor(x => x.LabTestMasterIds).NotEmpty().WithMessage("A lab profile must include at least one test.");
    }
}

public sealed class CreateLabOrderValidator : AbstractValidator<CreateLabOrderRequest>
{
    public CreateLabOrderValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.DepartmentId).NotEmpty();
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.DoctorId).NotEmpty();
        RuleFor(x => x.Priority).IsInEnum();
        RuleFor(x => x)
            .Must(x => x.LabTestMasterIds.Count > 0 || x.LabTestProfileIds.Count > 0)
            .WithMessage("Select at least one lab test or test profile.");
    }
}

public sealed class RejectLabSampleValidator : AbstractValidator<RejectLabSampleRequest>
{
    public RejectLabSampleValidator()
    {
        RuleFor(x => x.RejectionReason).NotEmpty().MinimumLength(5).MaximumLength(500);
    }
}

public sealed class EnterLabResultValidator : AbstractValidator<EnterLabResultRequest>
{
    public EnterLabResultValidator()
    {
        RuleFor(x => x)
            .Must(x => x.NumericResult.HasValue || !string.IsNullOrWhiteSpace(x.ResultValue))
            .WithMessage("Provide either a numeric result or a qualitative result value.");
        RuleFor(x => x.ResultValue).MaximumLength(500);
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class CreateRadiologyServiceValidator : AbstractValidator<CreateRadiologyServiceRequest>
{
    public CreateRadiologyServiceValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(40).Matches("^[A-Za-z0-9_-]+$");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Modality).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
        RuleFor(x => x.EstimatedMinutes).InclusiveBetween(5, 480);
    }
}

public sealed class CreateRadiologyOrderValidator : AbstractValidator<CreateRadiologyOrderRequest>
{
    public CreateRadiologyOrderValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.DepartmentId).NotEmpty();
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.DoctorId).NotEmpty();
        RuleFor(x => x.RadiologyServiceMasterId).NotEmpty();
        RuleFor(x => x.Priority).IsInEnum();
    }
}

public sealed class ScheduleRadiologyOrderValidator : AbstractValidator<ScheduleRadiologyOrderRequest>
{
    public ScheduleRadiologyOrderValidator()
    {
        RuleFor(x => x.ScheduledAtUtc).NotEmpty();
    }
}

public sealed class UpsertRadiologyReportValidator : AbstractValidator<UpsertRadiologyReportRequest>
{
    public UpsertRadiologyReportValidator()
    {
        RuleFor(x => x.Findings).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.Impression).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.Technique).MaximumLength(500);
        RuleFor(x => x.Recommendations).MaximumLength(2000);
    }
}

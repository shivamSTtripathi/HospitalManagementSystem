using FluentValidation;
using HMS.Application.DTOs;

namespace HMS.Application.Validators;

public sealed class CreateOperatingTheatreValidator : AbstractValidator<CreateOperatingTheatreRequest>
{
    public CreateOperatingTheatreValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(40).Matches("^[A-Za-z0-9_-]+$");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
    }
}

public sealed class ScheduleSurgeryValidator : AbstractValidator<ScheduleSurgeryRequest>
{
    public ScheduleSurgeryValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.OperatingTheatreId).NotEmpty();
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.LeadSurgeonDoctorId).NotEmpty();
        RuleFor(x => x.ProcedureName).NotEmpty().MaximumLength(250);
        RuleFor(x => x.ScheduledEndUtc).GreaterThan(x => x.ScheduledStartUtc);
    }
}

public sealed class CreateBloodDonorValidator : AbstractValidator<CreateBloodDonorRequest>
{
    public CreateBloodDonorValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.BloodGroup).NotEmpty().MaximumLength(10);
        RuleFor(x => x.Phone).NotEmpty().MaximumLength(30);
    }
}

public sealed class CollectBloodBagValidator : AbstractValidator<CollectBloodBagRequest>
{
    public CollectBloodBagValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.BagNumber).NotEmpty().MaximumLength(50);
        RuleFor(x => x.BloodGroup).NotEmpty().MaximumLength(10);
        RuleFor(x => x.VolumeMl).InclusiveBetween(50, 1000);
    }
}

public sealed class IssueBloodBagValidator : AbstractValidator<IssueBloodBagRequest>
{
    public IssueBloodBagValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.BloodBagInventoryId).NotEmpty();
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.CrossMatchStatus).NotEmpty().MaximumLength(40);
    }
}

public sealed class ApplyStaffLeaveValidator : AbstractValidator<ApplyStaffLeaveRequest>
{
    public ApplyStaffLeaveValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.StaffMemberId).NotEmpty();
        RuleFor(x => x.EndDate).GreaterThanOrEqualTo(x => x.StartDate);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

public sealed class UpsertSalaryStructureValidator : AbstractValidator<UpsertSalaryStructureRequest>
{
    public UpsertSalaryStructureValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.StaffMemberId).NotEmpty();
        RuleFor(x => x.BasicSalary).GreaterThan(0m);
        RuleFor(x => x.HraAllowance).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.MedicalAllowance).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.TaxDeduction).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.PfDeduction).GreaterThanOrEqualTo(0m);
    }
}

public sealed class RunPayrollValidator : AbstractValidator<RunPayrollRequest>
{
    public RunPayrollValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.Year).InclusiveBetween(2020, 2100);
        RuleFor(x => x.Month).InclusiveBetween(1, 12);
    }
}

public sealed class DispatchAmbulanceValidator : AbstractValidator<DispatchAmbulanceRequest>
{
    public DispatchAmbulanceValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.AmbulanceVehicleId).NotEmpty();
        RuleFor(x => x.PickupLocation).NotEmpty().MaximumLength(300);
        RuleFor(x => x.DropLocation).NotEmpty().MaximumLength(300);
    }
}

public sealed class CreateMaintenanceTicketValidator : AbstractValidator<CreateMaintenanceTicketRequest>
{
    public CreateMaintenanceTicketValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(1000);
    }
}

public sealed class CreateBiomedicalWasteLogValidator : AbstractValidator<CreateBiomedicalWasteLogRequest>
{
    public CreateBiomedicalWasteLogValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.WasteCategory).NotEmpty().MaximumLength(100);
        RuleFor(x => x.WeightKg).GreaterThan(0m);
        RuleFor(x => x.DisposedByVendor).NotEmpty().MaximumLength(200);
    }
}

public sealed class ScheduleTelemedicineSessionValidator : AbstractValidator<ScheduleTelemedicineSessionRequest>
{
    public ScheduleTelemedicineSessionValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.DoctorId).NotEmpty();
    }
}

public sealed class SubmitPatientFeedbackValidator : AbstractValidator<SubmitPatientFeedbackRequest>
{
    public SubmitPatientFeedbackValidator()
    {
        RuleFor(x => x.Rating).InclusiveBetween(1, 5);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Comments).NotEmpty().MinimumLength(4).MaximumLength(1000);
    }
}

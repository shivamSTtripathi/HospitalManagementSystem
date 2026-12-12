using FluentValidation;
using HMS.Application.DTOs;

namespace HMS.Application.Validators;

public sealed class CreateTaxConfigurationValidator : AbstractValidator<CreateTaxConfigurationRequest>
{
    public CreateTaxConfigurationValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(40).Matches("^[A-Za-z0-9_-]+$");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.RatePercentage).InclusiveBetween(0m, 100m);
    }
}

public sealed class CreateBillingPackageValidator : AbstractValidator<CreateBillingPackageRequest>
{
    public CreateBillingPackageValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(40).Matches("^[A-Za-z0-9_-]+$");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Category).IsInEnum();
        RuleFor(x => x.PackagePrice).GreaterThan(0m);
        RuleFor(x => x.Items).NotEmpty();
        RuleForEach(x => x.Items).ChildRules(i =>
        {
            i.RuleFor(x => x.ServiceCode).NotEmpty().MaximumLength(40);
            i.RuleFor(x => x.Description).NotEmpty().MaximumLength(250);
            i.RuleFor(x => x.DefaultQuantity).GreaterThan(0);
            i.RuleFor(x => x.AllocatedAmount).GreaterThanOrEqualTo(0m);
        });
    }
}

public sealed class CreateInvoiceValidator : AbstractValidator<CreateInvoiceRequest>
{
    public CreateInvoiceValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.Category).IsInEnum();
        RuleFor(x => x.Items)
            .NotEmpty()
            .When(x => !x.BillingPackageId.HasValue)
            .WithMessage("Either a billing package or at least one invoice item is required.");
        RuleForEach(x => x.Items).ChildRules(i =>
        {
            i.RuleFor(x => x.ServiceCode).NotEmpty().MaximumLength(40);
            i.RuleFor(x => x.Description).NotEmpty().MaximumLength(250);
            i.RuleFor(x => x.Quantity).GreaterThan(0m);
            i.RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0m);
            i.RuleFor(x => x.TaxRatePercentage).InclusiveBetween(0m, 100m);
        });
    }
}

public sealed class GenerateEncounterInvoiceValidator : AbstractValidator<GenerateEncounterInvoiceRequest>
{
    public GenerateEncounterInvoiceValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.Category).IsInEnum();
        RuleFor(x => x)
            .Must(x => x.OpdRegistrationId.HasValue || x.AdmissionId.HasValue || x.LabOrderId.HasValue || x.RadiologyOrderId.HasValue || x.PharmacySaleId.HasValue)
            .WithMessage("An encounter or order reference (OPD, Admission, Lab, Radiology, or Pharmacy Sale) is required.");
    }
}

public sealed class ApplyInvoiceDiscountValidator : AbstractValidator<ApplyInvoiceDiscountRequest>
{
    public ApplyInvoiceDiscountValidator()
    {
        RuleFor(x => x.DiscountAmount).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(300);
    }
}

public sealed class CancelInvoiceValidator : AbstractValidator<CancelInvoiceRequest>
{
    public CancelInvoiceValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

public sealed class ReceivePatientDepositValidator : AbstractValidator<ReceivePatientDepositRequest>
{
    public ReceivePatientDepositValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0m);
        RuleFor(x => x.PaymentMethod).IsInEnum();
    }
}

public sealed class RecordPaymentValidator : AbstractValidator<RecordPaymentRequest>
{
    public RecordPaymentValidator()
    {
        RuleFor(x => x.Amount).GreaterThan(0m);
        RuleFor(x => x.PaymentMethod).IsInEnum();
    }
}

public sealed class CreateRefundValidator : AbstractValidator<CreateRefundRequest>
{
    public CreateRefundValidator()
    {
        RuleFor(x => x.Amount).GreaterThan(0m);
        RuleFor(x => x.PaymentMethod).IsInEnum();
        RuleFor(x => x.Reason).NotEmpty().MinimumLength(4).MaximumLength(500);
    }
}

public sealed class CreateInsuranceProviderValidator : AbstractValidator<CreateInsuranceProviderRequest>
{
    public CreateInsuranceProviderValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(40).Matches("^[A-Za-z0-9_-]+$");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.ProviderType).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
    }
}

public sealed class CreatePatientInsurancePolicyValidator : AbstractValidator<CreatePatientInsurancePolicyRequest>
{
    public CreatePatientInsurancePolicyValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.InsuranceProviderId).NotEmpty();
        RuleFor(x => x.PolicyNumber).NotEmpty().MaximumLength(80);
        RuleFor(x => x.CoverageLimit).GreaterThan(0m);
        RuleFor(x => x.CopayPercentage).InclusiveBetween(0m, 100m);
        RuleFor(x => x.ValidTo).GreaterThanOrEqualTo(x => x.ValidFrom);
    }
}

public sealed class CreateInsuranceClaimValidator : AbstractValidator<CreateInsuranceClaimRequest>
{
    public CreateInsuranceClaimValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.PatientInsurancePolicyId).NotEmpty();
        RuleFor(x => x.RequestedAmount).GreaterThan(0m);
    }
}

public sealed class CreateAccountValidator : AbstractValidator<CreateAccountRequest>
{
    public CreateAccountValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(40).Matches("^[A-Za-z0-9_-]+$");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.AccountType).IsInEnum();
    }
}

public sealed class CreateJournalEntryValidator : AbstractValidator<CreateJournalEntryRequest>
{
    public CreateJournalEntryValidator()
    {
        RuleFor(x => x.HospitalId).NotEmpty();
        RuleFor(x => x.Description).NotEmpty().MaximumLength(500);
        RuleFor(x => x.Lines).Must(l => l.Count >= 2).WithMessage("Double-entry journal requires at least 2 lines.");
        RuleForEach(x => x.Lines).ChildRules(l =>
        {
            l.RuleFor(x => x.AccountId).NotEmpty();
            l.RuleFor(x => x.DebitAmount).GreaterThanOrEqualTo(0m);
            l.RuleFor(x => x.CreditAmount).GreaterThanOrEqualTo(0m);
            l.RuleFor(x => x).Must(x => (x.DebitAmount > 0m) ^ (x.CreditAmount > 0m))
                .WithMessage("Each journal line must contain either a positive Debit OR a positive Credit (never both or zero).");
        });
        RuleFor(x => x)
            .Must(x => Math.Round(x.Lines.Sum(l => l.DebitAmount), 2) == Math.Round(x.Lines.Sum(l => l.CreditAmount), 2))
            .WithMessage("Double-entry journal must be balanced: Total Debit must equal Total Credit.");
    }
}

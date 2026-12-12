using FluentAssertions;
using HMS.Application.DTOs;
using HMS.Application.Validators;
using HMS.Domain.Constants;
using HMS.Domain.Enums;

namespace HMS.Tests.Unit;

public sealed class Phase8UnitTests
{
    [Fact]
    public void PermissionCatalog_ShouldContainAllPhase8BillingInsuranceAndAccountsPermissions()
    {
        var expected = new[]
        {
            "Billing.Invoice.View",
            "Billing.Invoice.Create",
            "Billing.Invoice.Approve",
            "Billing.Invoice.Cancel",
            "Billing.Payment.Create",
            "Billing.Refund.Approve",
            "Billing.Discount.Approve",
            "Billing.Tax.Manage",
            "Insurance.Provider.Manage",
            "Insurance.Claim.View",
            "Insurance.Claim.Create",
            "Insurance.Claim.Approve",
            "Insurance.Claim.Reject",
            "Accounts.Account.View",
            "Accounts.Account.Manage",
            "Accounts.Journal.View",
            "Accounts.Journal.Post"
        };

        var codes = PermissionCatalog.All.Select(p => p.Code).ToHashSet(StringComparer.Ordinal);
        foreach (var code in expected)
        {
            codes.Should().Contain(code);
        }
    }

    [Fact]
    public void Phase8Validators_ShouldRejectUnbalancedJournalsAndInvalidBillingInputs()
    {
        new CreateJournalEntryValidator().Validate(new CreateJournalEntryRequest
        {
            HospitalId = Guid.NewGuid(),
            Description = "Out of balance entry",
            Lines =
            [
                new JournalLineInput { AccountId = Guid.NewGuid(), DebitAmount = 500m, CreditAmount = 0m },
                new JournalLineInput { AccountId = Guid.NewGuid(), DebitAmount = 0m, CreditAmount = 450m }
            ]
        }).IsValid.Should().BeFalse();

        new CreateJournalEntryValidator().Validate(new CreateJournalEntryRequest
        {
            HospitalId = Guid.NewGuid(),
            Description = "Balanced entry",
            Lines =
            [
                new JournalLineInput { AccountId = Guid.NewGuid(), DebitAmount = 500m, CreditAmount = 0m },
                new JournalLineInput { AccountId = Guid.NewGuid(), DebitAmount = 0m, CreditAmount = 500m }
            ]
        }).IsValid.Should().BeTrue();

        new CreateRefundValidator().Validate(new CreateRefundRequest
        {
            Amount = 0m,
            Reason = "No"
        }).IsValid.Should().BeFalse();

        new CreateTaxConfigurationValidator().Validate(new CreateTaxConfigurationRequest
        {
            HospitalId = Guid.NewGuid(),
            Code = "GST",
            Name = "Invalid Rate",
            RatePercentage = 150m
        }).IsValid.Should().BeFalse();

        new CreatePatientInsurancePolicyValidator().Validate(new CreatePatientInsurancePolicyRequest
        {
            HospitalId = Guid.NewGuid(),
            PatientId = Guid.NewGuid(),
            InsuranceProviderId = Guid.NewGuid(),
            PolicyNumber = "POL-1",
            CoverageLimit = 1000m,
            ValidFrom = new DateOnly(2026, 12, 31),
            ValidTo = new DateOnly(2026, 1, 1)
        }).IsValid.Should().BeFalse();
    }
}

using FluentAssertions;
using HMS.Application.DTOs;
using HMS.Application.Validators;
using HMS.Domain.Constants;
using HMS.Infrastructure.Services.Diagnostics;

namespace HMS.Tests.Unit;

public sealed class Phase6UnitTests
{
    [Fact]
    public void PermissionCatalog_ShouldContainAllPhase6LabAndRadiologyPermissions()
    {
        var expected = new[]
        {
            "Laboratory.TestMaster.View",
            "Laboratory.TestMaster.Manage",
            "Laboratory.Order.View",
            "Laboratory.Order.Create",
            "Laboratory.Sample.Collect",
            "Laboratory.Result.Process",
            "Laboratory.Result.Verify",
            "Laboratory.Result.Approve",
            "Laboratory.CriticalAlert.Acknowledge",
            "Laboratory.Report.Print",
            "Radiology.Service.View",
            "Radiology.Service.Manage",
            "Radiology.Order.View",
            "Radiology.Order.Create",
            "Radiology.Order.Schedule",
            "Radiology.Report.Create",
            "Radiology.Report.Verify",
            "Radiology.Report.Approve"
        };

        var codes = PermissionCatalog.All.Select(p => p.Code).ToHashSet(StringComparer.Ordinal);
        foreach (var code in expected)
        {
            codes.Should().Contain(code);
        }
    }

    [Fact]
    public void LabValidators_ShouldEnforceRangeConsistencyOrderItemsAndResultPresence()
    {
        var testValidator = new CreateLabTestMasterValidator();
        testValidator.Validate(new CreateLabTestMasterRequest
        {
            HospitalId = Guid.NewGuid(),
            Code = "K_SERUM",
            Name = "Serum Potassium",
            NormalRangeLow = 5.5m,
            NormalRangeHigh = 3.5m,
            Price = 200m
        }).IsValid.Should().BeFalse();

        var orderValidator = new CreateLabOrderValidator();
        orderValidator.Validate(new CreateLabOrderRequest
        {
            HospitalId = Guid.NewGuid(),
            BranchId = Guid.NewGuid(),
            DepartmentId = Guid.NewGuid(),
            PatientId = Guid.NewGuid(),
            DoctorId = Guid.NewGuid()
        }).IsValid.Should().BeFalse();

        var resultValidator = new EnterLabResultValidator();
        resultValidator.Validate(new EnterLabResultRequest()).IsValid.Should().BeFalse();
        resultValidator.Validate(new EnterLabResultRequest { NumericResult = 4.2m }).IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task DefaultPacsDicomAdapter_ShouldGenerateValidDicomOidAndStudyUrl()
    {
        var adapter = new DefaultPacsDicomAdapter();
        var result = await adapter.RegisterStudyAcquisitionAsync("HOSP1-ACC-00001", "CT", null);

        result.StudyInstanceUid.Should().StartWith("2.25.");
        result.PacsStudyUrl.Should().Contain("HOSP1-ACC-00001").And.Contain("CT");
    }
}

using FluentAssertions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Validators;
using HMS.Domain.Entities;
using HMS.Domain.Enums;
using HMS.Domain.Exceptions;

namespace HMS.Tests.Unit;

public sealed class DomainFoundationTests
{
    [Fact]
    public void SystemSetting_ReadOnly_ShouldThrowDomainExceptionOnUpdate()
    {
        var setting = new SystemSetting(
            "Platform.ImmutableKey",
            "locked",
            "Platform",
            SettingDataType.String,
            isEditable: false);

        var act = () => setting.UpdateValue("new-value");

        act.Should().Throw<DomainException>()
            .Where(ex => ex.Code == "SETTING_READ_ONLY");
    }

    [Fact]
    public void FeatureFlag_ShouldNormalizeCodeToUpperInvariant()
    {
        var flag = new FeatureFlag("telemedicine", "Telemedicine", true, FeatureScope.Hospital);

        flag.Code.Should().Be("TELEMEDICINE");
        flag.IsEnabled.Should().BeTrue();
        flag.Scope.Should().Be(FeatureScope.Hospital);
    }

    [Fact]
    public void CreateSystemSettingValidator_ShouldRejectInvalidCharactersInKey()
    {
        var validator = new CreateSystemSettingValidator();
        var request = new CreateSystemSettingRequest("Invalid Key!", "val", "General");

        var result = validator.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateSystemSettingRequest.Key));
    }

    [Fact]
    public void ApiResponse_Ok_ShouldPopulateEnvelopeFields()
    {
        var response = ApiResponse<string>.Ok("healthy", "OK", "trace-123");

        response.Success.Should().BeTrue();
        response.Message.Should().Be("OK");
        response.Data.Should().Be("healthy");
        response.Errors.Should().BeEmpty();
        response.TraceId.Should().Be("trace-123");
    }
}

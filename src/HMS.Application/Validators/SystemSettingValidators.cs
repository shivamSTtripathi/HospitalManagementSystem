using FluentValidation;
using HMS.Application.DTOs;

namespace HMS.Application.Validators;

public sealed class CreateSystemSettingValidator : AbstractValidator<CreateSystemSettingRequest>
{
    public CreateSystemSettingValidator()
    {
        RuleFor(x => x.Key)
            .NotEmpty().WithMessage("Setting key is required.")
            .MaximumLength(150).WithMessage("Setting key must not exceed 150 characters.")
            .Matches("^[A-Za-z0-9._:-]+$").WithMessage("Setting key may contain only letters, digits, '.', '_', ':', or '-'.");

        RuleFor(x => x.Value)
            .NotNull().WithMessage("Setting value is required.")
            .MaximumLength(4000).WithMessage("Setting value must not exceed 4000 characters.");

        RuleFor(x => x.Category)
            .NotEmpty().WithMessage("Category is required.")
            .MaximumLength(100).WithMessage("Category must not exceed 100 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(500).When(x => x.Description is not null);
    }
}

public sealed class UpdateSystemSettingValidator : AbstractValidator<UpdateSystemSettingRequest>
{
    public UpdateSystemSettingValidator()
    {
        RuleFor(x => x.Value)
            .NotNull().WithMessage("Setting value is required.")
            .MaximumLength(4000).WithMessage("Setting value must not exceed 4000 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(500).When(x => x.Description is not null);
    }
}

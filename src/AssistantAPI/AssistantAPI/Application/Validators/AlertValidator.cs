using AssistantAPI.Application.DTOs;
using FluentValidation;

namespace AssistantAPI.Application.Validators;

public class CreateAlertRequestValidator : AbstractValidator<CreateAlertRequest>
{
    public CreateAlertRequestValidator()
    {
        RuleFor(x => x.Message).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.TriggerAt)
            .Must(t => t != default)
            .WithMessage("TriggerAt is required.");
    }
}

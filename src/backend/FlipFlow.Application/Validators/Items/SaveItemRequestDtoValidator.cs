using FlipFlow.Application.Contracts.Items;
using FluentValidation;

namespace FlipFlow.Application.Validators.Items;

public sealed class SaveItemRequestDtoValidator : AbstractValidator<SaveItemRequestDto>
{
    public SaveItemRequestDtoValidator()
    {
        // Fast entry: only the title (and a condition, which always has a value) is required.
        // Everything else may be filled in later, or by the AI draft in M4.
        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(150);

        RuleFor(x => x.Brand)
            .MaximumLength(100);

        RuleFor(x => x.Model)
            .MaximumLength(100);

        RuleFor(x => x.Category)
            .MaximumLength(100);

        RuleFor(x => x.Description)
            .MaximumLength(4000);

        RuleFor(x => x.AskingPrice)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x.Condition)
            .IsInEnum();

        RuleFor(x => x.Status)
            .IsInEnum();
    }
}

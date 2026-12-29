using FlipFlow.Application.Contracts.Content;
using FluentValidation;

namespace FlipFlow.Application.Validators.Content;

public sealed class DraftContentValidator : AbstractValidator<DraftContent>
{
    public DraftContentValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(DraftContent.MaxDescriptionLength);
        RuleFor(x => x.Brand).MaximumLength(100);
        RuleFor(x => x.Model).MaximumLength(100);
        RuleFor(x => x.Category).MaximumLength(100);
        RuleFor(x => x.ConditionNotes).MaximumLength(DraftContent.MaxConditionNotesLength);
        RuleFor(x => x.MissingInfo).NotNull();
        RuleForEach(x => x.MissingInfo).NotEmpty();
    }
}

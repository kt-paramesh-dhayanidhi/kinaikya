using FluentValidation;
using KinAikya.Domain.Families;

namespace KinAikya.Application.Features.Families;

public sealed class CreateFamilyValidator : AbstractValidator<CreateFamilyRequest>
{
    public CreateFamilyValidator()
    {
        // Length is checked after trimming; whitespace-only counts as empty.
        RuleFor(x => x.Name)
            .Must(n => !string.IsNullOrWhiteSpace(n))
            .WithMessage("Family name is required.")
            .Must(n => n is null || n.Trim().Length <= Family.NameMaxLength)
            .WithMessage($"Family name must be at most {Family.NameMaxLength} characters.");
    }
}

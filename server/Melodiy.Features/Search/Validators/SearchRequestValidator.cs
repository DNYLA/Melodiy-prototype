namespace Melodiy.Features.Search.Validators;

using FluentValidation;

public sealed class SearchRequestValidator : AbstractValidator<string>
{
    public SearchRequestValidator()
    {
        RuleFor(term => term)
            .NotEmpty()
            .WithMessage("Search term is required")
            .MinimumLength(3)
            .WithMessage("Search term must contain a minimum of three characters");
    }
}

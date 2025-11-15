namespace Melodiy.Features.Album.Validators;

using FluentValidation;

using Melodiy.Features.Album.Models;

public sealed class CreateAlbumRequestValidator : AbstractValidator<CreateAlbumRequest>
{
    public CreateAlbumRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .WithMessage("Title is required")
            .MaximumLength(200)
            .WithMessage("Title must not exceed 200 characters");

        RuleFor(x => x.ArtistId)
            .NotEmpty()
            .WithMessage("ArtistId is required");

        RuleFor(x => x.Timestamp)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Timestamp must be a positive value");
    }
}

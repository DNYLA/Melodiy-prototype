namespace Melodiy.Features.Track.Validators;

using FluentValidation;

using Melodiy.Features.Track.Models;

public sealed class CreateTrackRequestValidator : AbstractValidator<CreateTrackRequest>
{
    public CreateTrackRequestValidator()
    {
        RuleFor(x => x.Audio)
            .NotNull()
            .WithMessage("Audio file is required");

        RuleFor(x => x.Title)
            .NotEmpty()
            .WithMessage("Title is required")
            .MaximumLength(200)
            .WithMessage("Title must not exceed 200 characters");

        // Validate that either ArtistId or ArtistName is provided, but not both
        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.ArtistId) || !string.IsNullOrWhiteSpace(x.ArtistName))
            .WithMessage("Either ArtistId or ArtistName must be provided")
            .Must(x => string.IsNullOrWhiteSpace(x.ArtistId) || string.IsNullOrWhiteSpace(x.ArtistName))
            .WithMessage("Provide either ArtistId or ArtistName, not both");

        // Validate that either AlbumId or AlbumTitle is provided (or neither), but not both
        RuleFor(x => x)
            .Must(x => string.IsNullOrWhiteSpace(x.AlbumId) || string.IsNullOrWhiteSpace(x.AlbumTitle))
            .WithMessage("Provide either AlbumId or AlbumTitle, not both");

        When(x => !string.IsNullOrWhiteSpace(x.AlbumTitle), () =>
        {
            RuleFor(x => x.AlbumTitle)
                .MaximumLength(200)
                .WithMessage("Album title must not exceed 200 characters");
        });
    }
}

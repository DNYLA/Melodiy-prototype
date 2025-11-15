namespace Melodiy.Features.Artist;

using MediatR;

using Melodiy.Features.Artist.Command;
using Melodiy.Features.Artist.Models;
using Melodiy.Features.Artist.Query;
using Melodiy.Features.Common;
using Melodiy.Features.Common.Extensions;
using Melodiy.Features.Common.Filters;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Controller for managing artists in the music catalog.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[Tags("Artists")]
public class ArtistController(IMediator mediator) : BaseController
{
    private readonly IMediator _mediator = mediator;

    /// <summary>
    /// Creates a new artist.
    /// </summary>
    /// <param name="name">The name of the artist.</param>
    /// <param name="image">Optional artist image file.</param>
    /// <returns>The created artist details.</returns>
    /// <response code="200">Returns the newly created artist.</response>
    /// <response code="400">If the artist name is invalid.</response>
    /// <response code="401">If the user is not authenticated.</response>
    [RequireUser]
    [HttpPost]
    [ProducesResponseType(typeof(ArtistViewModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ArtistViewModel>> Create(string name, [FromForm] IFormFile? image)
    {
        var user = HttpContext.GetCurrentUser();

        var response = await _mediator.Send(new CreateArtistCommand
        {
            Name = name,
            UserId = user.Id,
            Image = image
        });

        return response.ToViewModel();
    }

    /// <summary>
    /// Gets detailed information about an artist by their ID.
    /// </summary>
    /// <param name="id">The artist's unique identifier (slug).</param>
    /// <returns>Detailed artist information including albums and top tracks.</returns>
    /// <response code="200">Returns the artist details.</response>
    /// <response code="404">If the artist is not found.</response>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(FullArtistViewModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FullArtistViewModel>> Get(string id)
    {
        var response = await _mediator.Send(new GetArtistDetailsQuery(id, true));

        if (response == null)
        {
            return NotFoundWithMessage($"Artist with ID '{id}' not found");
        }

        return new FullArtistViewModel
        {
            Id = response.Slug,
            Name = response.Name,
            Verified = response.Verified,
            Image = response.Image.GetUrl(),
            CreatedAt = response.CreatedAt,
            Description = response.Description,
            MonthlyListeners = response.MonthlyListeners,
            Albums = response.Albums.Select(album => album.ToViewModel()).ToList(),
            UserAlbums = response.UserAlbums.Select(album => album.ToViewModel()).ToList(),
            Singles = response.Singles.Select(album => album.ToViewModel()).ToList(),
            TopTracks = response.TopTracks.Select(track => track.ToViewModel()).ToList()
        };
    }
}
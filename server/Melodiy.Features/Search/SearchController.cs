namespace Melodiy.Features.Search;

using MediatR;

using Melodiy.Features.Album.Query;
using Melodiy.Features.Artist.Query;
using Melodiy.Features.Common;
using Melodiy.Features.Common.Extensions;
using Melodiy.Features.Common.Filters;
using Melodiy.Features.Search.Models;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Controller for searching music content (artists, albums, tracks).
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[Tags("Search")]
public class SearchController(ISearchService searchService, IMediator mediator) : BaseController
{
    /// <summary>
    /// Searches the authenticated user's content.
    /// </summary>
    /// <param name="term">The search term (minimum 3 characters).</param>
    /// <param name="artistId">Optional artist ID to filter results.</param>
    /// <param name="type">The type of content to search for.</param>
    /// <returns>Search results matching the criteria.</returns>
    /// <response code="200">Returns the search results.</response>
    /// <response code="400">If the search term is invalid or required parameters are missing.</response>
    /// <response code="401">If the user is not authenticated.</response>
    [RequireUser]
    [HttpGet("me")]
    [ProducesResponseType(typeof(SearchResultViewModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<SearchResultViewModel>> SearchUserContent(
        [FromQuery] string term,
        [FromQuery] string? artistId,
        [FromQuery] SearchType? type)
    {
        ValidateSearchTerm(term);

        var user = HttpContext.GetCurrentUser();
        type ??= SearchType.All;
        var result = new SearchResultViewModel();

        switch (type)
        {
            case SearchType.Album when string.IsNullOrWhiteSpace(artistId):
                return BadRequestWithMessage("ArtistId is required when searching for albums created by an artist");

            case SearchType.Album:
                var response = await mediator.Send(new SearchAlbumsQuery(term, 5, artistId, user.Id));
                result.Albums = response.Select(album => album.ToViewModel()).ToList();
                break;

            default:
                return BadRequestWithMessage($"SearchType '{type}' is not currently supported for user content search");
        }

        return result;
    }

    /// <summary>
    /// Searches public music content.
    /// </summary>
    /// <param name="term">The search term (minimum 3 characters).</param>
    /// <param name="type">The type of content to search for (defaults to All).</param>
    /// <returns>Search results matching the criteria.</returns>
    /// <response code="200">Returns the search results.</response>
    /// <response code="400">If the search term is invalid.</response>
    [HttpGet]
    [ProducesResponseType(typeof(SearchResultViewModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SearchResultViewModel>> Search(
        [FromQuery] string term,
        [FromQuery] SearchType? type)
    {
        ValidateSearchTerm(term);

        type ??= SearchType.All;
        var results = new SearchResultViewModel();

        switch (type)
        {
            case SearchType.All:
                var allResults = await searchService.Search(term);
                return new SearchResultViewModel
                {
                    Albums = allResults.Albums.Select(album => album.ToViewModel()).ToList(),
                    Artists = allResults.Artists.Select(artist => artist.ToViewModel()).ToList(),
                    Tracks = allResults.Tracks.Select(track => track.ToViewModel()).ToList()
                };

            case SearchType.Artist:
                var artistResults = await mediator.Send(new SearchArtistsQuery(term, 5, true));
                results.Artists = artistResults.Select(artist => artist.ToViewModel()).ToList();
                break;

            default:
                return BadRequestWithMessage($"SearchType '{type}' is not currently supported");
        }

        return results;
    }

    /// <summary>
    /// Validates the search term.
    /// </summary>
    private void ValidateSearchTerm(string? term)
    {
        if (string.IsNullOrWhiteSpace(term) || term.Length < 3)
        {
            BadRequestWithMessage("Search term must contain a minimum of three characters");
        }
    }
}
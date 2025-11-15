namespace Melodiy.Features.Playlist;

using Melodiy.Features.Common;
using Melodiy.Features.Common.Extensions;
using Melodiy.Features.Common.Filters;
using Melodiy.Features.Playlist.Models;
using Melodiy.Features.Track.Models;
using Melodiy.Features.User;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Controller for managing user playlists.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[Tags("Playlists")]
public sealed class PlaylistController(IPlaylistService playlistService, IUserService userService) : BaseController
{
    private readonly IPlaylistService _playlistService = playlistService;
    private readonly IUserService _userService = userService;

    /// <summary>
    /// Creates a new playlist.
    /// </summary>
    /// <param name="title">The playlist title.</param>
    /// <param name="isPublic">Whether the playlist is public.</param>
    /// <param name="image">Optional playlist cover image.</param>
    /// <returns>The created playlist.</returns>
    /// <response code="200">Returns the newly created playlist.</response>
    /// <response code="400">If the playlist data is invalid.</response>
    /// <response code="401">If the user is not authenticated.</response>
    [RequireUser]
    [HttpPost]
    [ProducesResponseType(typeof(PlaylistViewModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PlaylistViewModel>> Create(
        [FromQuery] string title,
        [FromQuery(Name = "public")] bool isPublic,
        [FromForm] IFormFile? image)
    {
        var user = HttpContext.GetCurrentUser();

        var request = new CreatePlaylistRequest
        {
            Title = title,
            Public = isPublic,
            Image = image,
            UserId = user.Id
        };

        var response = await _playlistService.Create(request);
        return response.ToViewModel();
    }

    /// <summary>
    /// Gets a playlist by ID.
    /// </summary>
    /// <param name="id">The playlist ID.</param>
    /// <returns>The playlist details.</returns>
    /// <response code="200">Returns the playlist.</response>
    /// <response code="404">If the playlist is not found.</response>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(PlaylistViewModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PlaylistViewModel>> Get(string id)
    {
        var user = await GetCurrentUserOrDefaultAsync(_userService);
        var response = await _playlistService.Get(id, user?.Id);

        return response.ToViewModel();
    }

    /// <summary>
    /// Gets all playlists for the authenticated user.
    /// </summary>
    /// <returns>List of user's playlists.</returns>
    /// <response code="200">Returns the user's playlists.</response>
    /// <response code="401">If the user is not authenticated.</response>
    [RequireUser]
    [HttpGet]
    [ProducesResponseType(typeof(List<PlaylistViewModel>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<PlaylistViewModel>>> GetAll()
    {
        var user = HttpContext.GetCurrentUser();
        var response = await _playlistService.GetAll(user.Id, includePrivate: true);

        return response.Select(playlist => playlist.ToViewModel()).ToList();
    }

    /// <summary>
    /// Adds a track to a playlist.
    /// </summary>
    /// <param name="id">The playlist ID.</param>
    /// <param name="trackId">The track ID to add.</param>
    /// <returns>The added track details.</returns>
    /// <response code="200">Returns the added track.</response>
    /// <response code="400">If the track or playlist is invalid.</response>
    /// <response code="401">If the user is not authenticated.</response>
    /// <response code="404">If the playlist or track is not found.</response>
    [RequireUser]
    [HttpPost("{id}/tracks")]
    [ProducesResponseType(typeof(TrackViewModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TrackViewModel>> AddTrack(string id, [FromQuery] string trackId)
    {
        var user = HttpContext.GetCurrentUser();
        var response = await _playlistService.AddTrack(id, trackId, user.Id);

        return response.ToViewModel();
    }

    /// <summary>
    /// Removes a track from a playlist.
    /// </summary>
    /// <param name="id">The playlist ID.</param>
    /// <param name="trackId">The track ID to remove.</param>
    /// <returns>The removed track details.</returns>
    /// <response code="200">Returns the removed track.</response>
    /// <response code="400">If the track or playlist is invalid.</response>
    /// <response code="401">If the user is not authenticated.</response>
    /// <response code="404">If the playlist or track is not found.</response>
    [RequireUser]
    [HttpDelete("{id}/tracks")]
    [ProducesResponseType(typeof(TrackViewModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TrackViewModel>> RemoveTrack(string id, [FromQuery] string trackId)
    {
        var user = HttpContext.GetCurrentUser();
        var response = await _playlistService.RemoveTrack(id, trackId, user.Id);

        return response.ToViewModel();
    }
}
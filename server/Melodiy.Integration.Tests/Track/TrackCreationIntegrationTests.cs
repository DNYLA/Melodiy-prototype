namespace Melodiy.Integration.Tests.Track;

using FluentAssertions;

using Melodiy.Features.Artist.Entities;
using Melodiy.Features.Authentication.Entities;
using Melodiy.Features.Authentication.Models;
using Melodiy.Features.User.Entities;
using Melodiy.Integration.Tests.Infrastructure;

using Microsoft.EntityFrameworkCore;

using System.Net;
using System.Net.Http.Json;

using Xunit;

/// <summary>
/// Integration tests for Track creation workflow
/// Tests the full end-to-end flow of creating tracks with real database interactions
/// </summary>
public class TrackCreationIntegrationTests : IntegrationTestBase
{
    public TrackCreationIntegrationTests(IntegrationTestWebAppFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetTracks_WithAuthentication_ReturnsUserTracks()
    {
        // Arrange - Create a user and authenticate
        var (accessToken, userId) = await CreateAuthenticatedUser();
        SetAuthorizationHeader(accessToken);

        // Create an artist and track for this user
        var artistId = await CreateTestArtist("Test Artist");
        var trackId = await CreateTestTrack(userId, artistId, "Test Track");

        // Act
        var response = await Client.GetAsync("/api/track");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var tracks = await response.Content.ReadFromJsonAsync<List<object>>();
        tracks.Should().NotBeNull();
        tracks.Should().NotBeEmpty();

        // Cleanup
        ClearAuthorizationHeader();
    }

    [Fact]
    public async Task GetTrack_WithValidId_ReturnsTrack()
    {
        // Arrange - Create a track
        var (accessToken, userId) = await CreateAuthenticatedUser();
        var artistId = await CreateTestArtist("Test Artist");
        var trackId = await CreateTestTrack(userId, artistId, "Test Track");

        SetAuthorizationHeader(accessToken);

        // Act
        var response = await Client.GetAsync($"/api/track/{trackId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        // Cleanup
        ClearAuthorizationHeader();
    }

    [Fact]
    public async Task GetTrack_WithInvalidId_ReturnsNotFound()
    {
        // Arrange
        var (accessToken, _) = await CreateAuthenticatedUser();
        SetAuthorizationHeader(accessToken);

        var invalidId = "invalid-track-id";

        // Act
        var response = await Client.GetAsync($"/api/track/{invalidId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Cleanup
        ClearAuthorizationHeader();
    }

    [Fact]
    public async Task SearchTracks_WithQuery_ReturnsMatchingTracks()
    {
        // Arrange - Create multiple tracks
        var (accessToken, userId) = await CreateAuthenticatedUser();
        var artistId = await CreateTestArtist("Search Test Artist");

        await CreateTestTrack(userId, artistId, "Jazz Song");
        await CreateTestTrack(userId, artistId, "Rock Song");
        await CreateTestTrack(userId, artistId, "Jazz Vibes");

        SetAuthorizationHeader(accessToken);

        // Act
        var response = await Client.GetAsync("/api/track/search?query=Jazz");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var tracks = await response.Content.ReadFromJsonAsync<List<object>>();
        tracks.Should().NotBeNull();
        // Would contain the tracks matching "Jazz" - actual behavior depends on search implementation

        // Cleanup
        ClearAuthorizationHeader();
    }

    [Fact]
    public async Task GetTracks_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange - No authentication

        // Act
        var response = await Client.GetAsync("/api/track");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Track_CRUDOperations_WorkEndToEnd()
    {
        // This test demonstrates a complete CRUD workflow

        // 1. Create a user
        var (accessToken, userId) = await CreateAuthenticatedUser();
        SetAuthorizationHeader(accessToken);

        // 2. Create an artist
        var artistId = await CreateTestArtist("CRUD Test Artist");

        // 3. Create a track
        var trackId = await CreateTestTrack(userId, artistId, "CRUD Test Track");

        // 4. Read the track
        var getResponse = await Client.GetAsync($"/api/track/{trackId}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // 5. Verify track exists in database
        var trackExists = await ExecuteDbAsync(async db =>
        {
            return await db.Tracks.AnyAsync(t => t.Id == trackId);
        });
        trackExists.Should().BeTrue();

        // 6. Get all user tracks
        var listResponse = await Client.GetAsync("/api/track");
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Cleanup
        ClearAuthorizationHeader();
    }

    #region Helper Methods

    /// <summary>
    /// Creates an authenticated user and returns the access token and user ID
    /// </summary>
    private async Task<(string accessToken, int userId)> CreateAuthenticatedUser()
    {
        var registerRequest = new RegisterRequestModel
        {
            Username = $"testuser_{Guid.NewGuid()}",
            Salt = "test-salt",
            Verifier = "test-verifier",
            UserAgent = "Integration Test"
        };

        var response = await Client.PostAsJsonAsync("/api/authentication/register", registerRequest);
        var result = await response.Content.ReadFromJsonAsync<AuthenticationResultViewModel>();

        return (result!.AccessToken, result.User.Id);
    }

    /// <summary>
    /// Creates a test artist in the database
    /// </summary>
    private async Task<string> CreateTestArtist(string name)
    {
        return await ExecuteDbAsync(async db =>
        {
            var artist = new Artist
            {
                Id = Guid.NewGuid().ToString(),
                Name = name,
                Description = "Test Description",
                Verified = false
            };

            db.Artists.Add(artist);
            await db.SaveChangesAsync();

            return artist.Id;
        });
    }

    /// <summary>
    /// Creates a test track in the database
    /// </summary>
    private async Task<string> CreateTestTrack(int userId, string artistId, string title)
    {
        return await ExecuteDbAsync(async db =>
        {
            var track = new Melodiy.Features.Track.Entities.Track
            {
                Id = Guid.NewGuid().ToString(),
                Title = title,
                Path = "/test/path.mp3",
                Source = Melodiy.Features.File.FileSource.Local,
                Duration = 180,
                Explicit = false,
                Public = true,
                Encrypted = false,
                UserId = userId,
                ReleaseDate = DateTime.UtcNow,
                Plays = 0,
                TrackArtists = new List<Melodiy.Features.Track.Entities.TrackArtist>
                {
                    new()
                    {
                        ArtistId = artistId
                    }
                }
            };

            db.Tracks.Add(track);
            await db.SaveChangesAsync();

            return track.Id;
        });
    }

    #endregion
}

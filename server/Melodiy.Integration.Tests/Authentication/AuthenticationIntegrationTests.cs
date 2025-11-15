namespace Melodiy.Integration.Tests.Authentication;

using FluentAssertions;

using Melodiy.Features.Authentication.Entities;
using Melodiy.Features.Authentication.Models;
using Melodiy.Features.User.Entities;
using Melodiy.Integration.Tests.Infrastructure;

using Microsoft.EntityFrameworkCore;

using System.Net;
using System.Net.Http.Json;

using Xunit;

/// <summary>
/// Integration tests for Authentication endpoints
/// These tests use a real database (via TestContainers) and test the full API workflow
/// </summary>
public class AuthenticationIntegrationTests : IntegrationTestBase
{
    public AuthenticationIntegrationTests(IntegrationTestWebAppFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Register_WithValidData_CreatesUserAndReturnsTokens()
    {
        // Arrange
        var request = new RegisterRequestModel
        {
            Username = $"testuser_{Guid.NewGuid()}",
            Salt = "test-salt-value",
            Verifier = "test-verifier-value",
            UserAgent = "Integration Test Agent"
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/authentication/register", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<AuthenticationResultViewModel>();
        result.Should().NotBeNull();
        result!.User.Should().NotBeNull();
        result.User.Username.Should().Be(request.Username);
        result.AccessToken.Should().NotBeNullOrEmpty();
        result.RefreshToken.Should().NotBeNull();
        result.RefreshToken.Token.Should().NotBeNullOrEmpty();

        // Verify user was created in database
        var userExists = await ExecuteDbAsync(async db =>
        {
            return await db.Users.AnyAsync(u => u.Username == request.Username);
        });

        userExists.Should().BeTrue();
    }

    [Fact]
    public async Task Register_WithDuplicateUsername_ReturnsConflict()
    {
        // Arrange - Create a user first
        var username = $"duplicateuser_{Guid.NewGuid()}";
        await ExecuteDbAsync(async db =>
        {
            var user = new UserResponse
            {
                Username = username,
                Role = Role.User,
                Avatar = null,
                AuthenticationDetails = new AuthenticationDetails
                {
                    Salt = "existing-salt",
                    Verifier = "existing-verifier"
                }
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();
        });

        var request = new RegisterRequestModel
        {
            Username = username,
            Salt = "new-salt",
            Verifier = "new-verifier",
            UserAgent = "Test Agent"
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/authentication/register", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task RefreshToken_WithValidToken_ReturnsNewTokens()
    {
        // Arrange - Register a user first
        var registerRequest = new RegisterRequestModel
        {
            Username = $"refreshtest_{Guid.NewGuid()}",
            Salt = "test-salt",
            Verifier = "test-verifier",
            UserAgent = "Test Agent"
        };

        var registerResponse = await Client.PostAsJsonAsync("/api/authentication/register", registerRequest);
        var registerResult = await registerResponse.Content.ReadFromJsonAsync<AuthenticationResultViewModel>();

        var refreshRequest = new
        {
            refreshToken = registerResult!.RefreshToken.Token
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/authentication/refresh", refreshRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<AuthenticationResultViewModel>();
        result.Should().NotBeNull();
        result!.AccessToken.Should().NotBeNullOrEmpty();
        result.AccessToken.Should().NotBe(registerResult.AccessToken); // Should be a new token
        result.RefreshToken.Token.Should().NotBe(registerResult.RefreshToken.Token); // Should be a new refresh token
    }

    [Fact]
    public async Task RefreshToken_WithInvalidToken_ReturnsUnauthorized()
    {
        // Arrange
        var refreshRequest = new
        {
            refreshToken = "invalid-refresh-token"
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/authentication/refresh", refreshRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task RefreshToken_WithExpiredToken_ReturnsUnauthorized()
    {
        // Arrange - Create a user with an expired refresh token
        var username = $"expiredtoken_{Guid.NewGuid()}";
        var expiredToken = "expired-token";

        await ExecuteDbAsync(async db =>
        {
            var user = new UserResponse
            {
                Username = username,
                Role = Role.User,
                AuthenticationDetails = new AuthenticationDetails
                {
                    Salt = "salt",
                    Verifier = "verifier"
                }
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();

            var refreshToken = new RefreshToken
            {
                Token = expiredToken,
                UserId = user.Id,
                Expires = DateTime.UtcNow.AddDays(-1), // Expired yesterday
                UserAgent = "Test Agent"
            };
            db.RefreshTokens.Add(refreshToken);
            await db.SaveChangesAsync();
        });

        var refreshRequest = new
        {
            refreshToken = expiredToken
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/authentication/refresh", refreshRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // Verify expired token was cleaned up
        var tokenExists = await ExecuteDbAsync(async db =>
        {
            return await db.RefreshTokens.AnyAsync(rt => rt.Token == expiredToken);
        });

        tokenExists.Should().BeFalse();
    }

    [Fact]
    public async Task Logout_WithValidToken_RemovesRefreshToken()
    {
        // Arrange - Register a user
        var registerRequest = new RegisterRequestModel
        {
            Username = $"logouttest_{Guid.NewGuid()}",
            Salt = "test-salt",
            Verifier = "test-verifier",
            UserAgent = "Test Agent"
        };

        var registerResponse = await Client.PostAsJsonAsync("/api/authentication/register", registerRequest);
        var registerResult = await registerResponse.Content.ReadFromJsonAsync<AuthenticationResultViewModel>();

        // Set authorization header
        SetAuthorizationHeader(registerResult!.AccessToken);

        var logoutRequest = new
        {
            refreshToken = registerResult.RefreshToken.Token
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/authentication/logout", logoutRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        // Verify refresh token was removed from database
        var tokenExists = await ExecuteDbAsync(async db =>
        {
            return await db.RefreshTokens.AnyAsync(rt => rt.Token == registerResult.RefreshToken.Token);
        });

        tokenExists.Should().BeFalse();

        // Cleanup
        ClearAuthorizationHeader();
    }

    [Fact]
    public async Task CreateKey_WithAuthentication_CreatesUserKey()
    {
        // Arrange - Register a user
        var registerRequest = new RegisterRequestModel
        {
            Username = $"keytest_{Guid.NewGuid()}",
            Salt = "test-salt",
            Verifier = "test-verifier",
            UserAgent = "Test Agent"
        };

        var registerResponse = await Client.PostAsJsonAsync("/api/authentication/register", registerRequest);
        var registerResult = await registerResponse.Content.ReadFromJsonAsync<AuthenticationResultViewModel>();

        SetAuthorizationHeader(registerResult!.AccessToken);

        var createKeyRequest = new CreateKeyRequestModel
        {
            PublicKey = "test-public-key",
            PrivateKey = "test-private-key",
            Salt = "key-salt"
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/authentication/key", createKeyRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        // Verify key was created in database
        var keyExists = await ExecuteDbAsync(async db =>
        {
            return await db.UserKeys.AnyAsync(k =>
                k.UserId == registerResult.User.Id &&
                k.PublicKey == createKeyRequest.PublicKey);
        });

        keyExists.Should().BeTrue();

        // Cleanup
        ClearAuthorizationHeader();
    }
}

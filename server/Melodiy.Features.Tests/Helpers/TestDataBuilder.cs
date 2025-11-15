namespace Melodiy.Features.Tests.Helpers;

using Melodiy.Features.Authentication.Entities;
using Melodiy.Features.User.Entities;

/// <summary>
/// Helper class for building test data objects
/// </summary>
public static class TestDataBuilder
{
    public static UserResponse CreateTestUser(
        int id = 1,
        string username = "testuser",
        string? avatar = null,
        Role role = Role.User)
    {
        return new UserResponse
        {
            Id = id,
            Username = username,
            Avatar = avatar,
            Role = role,
            AuthenticationDetails = new AuthenticationDetails
            {
                Salt = "test-salt",
                Verifier = "test-verifier",
                UserId = id
            }
        };
    }

    public static RefreshToken CreateTestRefreshToken(
        int userId = 1,
        string? token = null,
        DateTime? expires = null,
        string? userAgent = null)
    {
        return new RefreshToken
        {
            Id = 1,
            Token = token ?? "test-refresh-token",
            Expires = expires ?? DateTime.UtcNow.AddDays(7),
            UserId = userId,
            UserAgent = userAgent ?? "Test User Agent",
            User = CreateTestUser(userId)
        };
    }

    public static AuthenticationDetails CreateTestAuthenticationDetails(
        int userId = 1,
        string salt = "test-salt",
        string verifier = "test-verifier")
    {
        return new AuthenticationDetails
        {
            UserId = userId,
            Salt = salt,
            Verifier = verifier
        };
    }
}

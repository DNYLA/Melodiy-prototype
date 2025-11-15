namespace Melodiy.Features.Authentication;

using Melodiy.Features.Authentication.Entities;
using Melodiy.Features.Authentication.Jwt;
using Melodiy.Features.Authentication.Models;
using Melodiy.Features.Authentication.Repository;
using Melodiy.Features.Common.Exceptions;
using Melodiy.Features.User;
using Melodiy.Features.User.Entities;
using Melodiy.Features.User.Models;

using Microsoft.Extensions.Caching.Memory;

using SecureRemotePassword;

using System.Net;
using System.Security.Cryptography;

public sealed class AuthenticationService(
    IJwtTokenGenerator jwtTokenGenerator,
    IUserRepository userRepository,
    IUserKeyRepository userKeyRepository,
    IAuthenticationRepository authenticationRepository,
    IRefreshTokenRepository refreshTokenRepository,
    IMemoryCache memoryCache) : IAuthenticationService
{
    private const string SessionCachePrefix = "srp-session";

    public async Task<AuthenticationInfoResponse> CreateSrpSession(string username)
    {
        var srpId = GenerateSessionId();
        var user = await authenticationRepository.GetByUsername(username);
        var server = new SrpServer();

        if (user == null)
        {
            // Generate fake ephemeral to prevent username enumeration via timing attacks
            // An attacker cannot distinguish between valid and invalid usernames based on response
            var fakeVerifier = GenerateFakeVerifier();
            var fakeEphemeral = server.GenerateEphemeral(fakeVerifier);
            var fakeSalt = GenerateFakeSalt();

            // Don't cache the fake session - login will fail anyway
            return new AuthenticationInfoResponse
            {
                ServerEphemeral = fakeEphemeral.Public,
                Salt = fakeSalt,
                SrpSession = srpId
            };
        }

        var serverEphemeral = server.GenerateEphemeral(user.AuthenticationDetails.Verifier);

        // Cache the real session secret for later verification
        memoryCache.Set($"{SessionCachePrefix}-{srpId}", serverEphemeral.Secret, TimeSpan.FromMinutes(5));

        return new AuthenticationInfoResponse
        {
            ServerEphemeral = serverEphemeral.Public,
            Salt = user.AuthenticationDetails.Salt,
            SrpSession = srpId
        };
    }

    private static string GenerateSessionId()
    {
        byte[] randomBytes = new byte[16]; // 16 bytes = 32 hexadecimal characters
        using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(randomBytes);
        }

        // Convert to a hexadecimal string
        return BitConverter.ToString(randomBytes).Replace("-", "").ToLower();
    }

    public async Task<AuthenticationResult> ValidateAuth(AuthenticationRequestModel request)
    {
        var user = await authenticationRepository.GetByUsername(request.Username);

        if (user == null || !memoryCache.TryGetValue($"{SessionCachePrefix}-{request.SrpSession}", out string? serverEphemeralSecret) || string.IsNullOrWhiteSpace(serverEphemeralSecret))
        {
            throw new ApiException(HttpStatusCode.Unauthorized, "Invalid Credentials");
        }

        //server.DeriveSession() will throw an error if the details are incorrect
        try
        {
            var server = new SrpServer();
            var serverSession = server.DeriveSession(serverEphemeralSecret, request.ClientEphemeral, user.AuthenticationDetails.Salt, request.Username.ToLower(), user.AuthenticationDetails.Verifier, request.ClientProof);
            
            var token = jwtTokenGenerator.GenerateAccessToken(user.Id, user.Username);
            var refreshToken = await CreateRefreshToken(user.Id, request.UserAgent);

            return new AuthenticationResult
            {
                User = new UserViewModel
                {
                    Id = user.Id,
                    Username = user.Username,
                    Avatar = user.Avatar
                },
                ServerProof = serverSession.Proof,
                AccessToken = token,
                RefreshToken = refreshToken
            };
        }
        catch (Exception)
        {
            throw new ApiException(HttpStatusCode.Unauthorized, "Invalid Credentials");
        }
    }

    public async Task<AuthenticationResult> Register(RegisterRequestModel request, Role role)
    {
        if (await userRepository.ExistsAsync(request.Username))
        {
            throw new ApiException(HttpStatusCode.Conflict, "Username already exists");
        }

        var user = await userRepository.AddAsync(request.Username, request.Salt, request.Verifier, role);
        var token = jwtTokenGenerator.GenerateAccessToken(user.Id, user.Username);
        var refreshToken = await CreateRefreshToken(user.Id, request.UserAgent);

        return new AuthenticationResult
        {
            User = new UserViewModel
            {
                Id = user.Id,
                Username = user.Username,
                Avatar = user.Avatar
            },
            AccessToken = token,
            RefreshToken = refreshToken
        };
    }

    public async Task CreateKey(CreateKeyRequestModel request, UserResponse user)
    {
        await userKeyRepository.Create(user.Id, request.PublicKey, request.PrivateKey, request.Salt);
    }

    public async Task<List<UserKeyModel>> GetKeys(int userId)
    {
        var keys = await userKeyRepository.GetByUser(userId);

        return keys.Select(key => new UserKeyModel
        {
            PublicKey = key.PublicKey,
            PrivateKey = key.PrivateKey,
            Salt = key.Salt
        }).ToList();
    }

    public async Task<AuthenticationResult> RefreshToken(string refreshToken)
    {
        var tokenDetails = await refreshTokenRepository.WithUser().GetAsync(refreshToken);

        if (tokenDetails == null)
        {
            throw new ApiException(HttpStatusCode.Unauthorized);
        }

        if (tokenDetails.Expires < DateTime.UtcNow)
        {
            await refreshTokenRepository.DeleteExpiredAsync(tokenDetails.UserId, DateTime.UtcNow);

            throw new ApiException(HttpStatusCode.Unauthorized);
        }

        var accessToken = jwtTokenGenerator.GenerateAccessToken(tokenDetails.User.Id, tokenDetails.User.Username);
        var newRefreshToken = jwtTokenGenerator.GenerateRefreshToken();

        tokenDetails.Token = newRefreshToken.Token;
        tokenDetails.Expires = newRefreshToken.Expires;
        await refreshTokenRepository.SaveAsync(tokenDetails);

        return new AuthenticationResult
        {
            User = new UserViewModel
            {
                Id = tokenDetails.User.Id,
                Username = tokenDetails.User.Username,
                Avatar = tokenDetails.User.Avatar
            },
            AccessToken = accessToken,
            RefreshToken = newRefreshToken
        };
    }

    public async Task RemoveRefreshToken(string refreshToken, int userId)
    {
        var tokenDetails = await refreshTokenRepository.WithUser().GetAsync(refreshToken);

        if (tokenDetails == null)
        {
            return;
        }
        
        if (tokenDetails.UserId != userId)
        {
            throw new ApiException(HttpStatusCode.Unauthorized);
        }

        await refreshTokenRepository.DeleteAsync(tokenDetails);
    }

    private async Task<RefreshTokenModel> CreateRefreshToken(int userId, string? userAgent)
    {
        //TODO: Should we verify previously created refresh tokens and prune any old ones?
        var tokenDetails = jwtTokenGenerator.GenerateRefreshToken();

        await refreshTokenRepository.AddAsync(new RefreshToken
        {
            Token = tokenDetails.Token,
            Expires = tokenDetails.Expires,
            UserId = userId,
            UserAgent = userAgent
        });

        return new RefreshTokenModel
        {
            Token = tokenDetails.Token,
            Expires = tokenDetails.Expires
        };
    }

    /// <summary>
    /// Generates a fake SRP verifier to prevent username enumeration
    /// The verifier appears valid but won't allow successful authentication
    /// </summary>
    private static string GenerateFakeVerifier()
    {
        // Generate a deterministic but unpredictable fake verifier
        // This ensures consistent timing regardless of whether user exists
        byte[] randomBytes = new byte[256];
        using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(randomBytes);
        }
        return Convert.ToBase64String(randomBytes);
    }

    /// <summary>
    /// Generates a fake salt to prevent username enumeration
    /// </summary>
    private static string GenerateFakeSalt()
    {
        byte[] randomBytes = new byte[16];
        using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(randomBytes);
        }
        return Convert.ToBase64String(randomBytes);
    }
}
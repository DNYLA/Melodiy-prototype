namespace Melodiy.Features.Tests.Authentication;

using FluentAssertions;

using Melodiy.Features.Authentication;
using Melodiy.Features.Authentication.Entities;
using Melodiy.Features.Authentication.Jwt;
using Melodiy.Features.Authentication.Models;
using Melodiy.Features.Authentication.Repository;
using Melodiy.Features.Common.Exceptions;
using Melodiy.Features.Tests.Helpers;
using Melodiy.Features.User;
using Melodiy.Features.User.Entities;

using Microsoft.Extensions.Caching.Memory;

using Moq;

using System.Net;

using Xunit;

/// <summary>
/// Unit tests for AuthenticationService
/// Demonstrates how to:
/// - Mock dependencies using Moq
/// - Test business logic in isolation
/// - Use FluentAssertions for readable assertions
/// - Test both success and error scenarios
/// </summary>
public class AuthenticationServiceTests
{
    private readonly Mock<IJwtTokenGenerator> _mockJwtGenerator;
    private readonly Mock<IUserRepository> _mockUserRepository;
    private readonly Mock<IUserKeyRepository> _mockUserKeyRepository;
    private readonly Mock<IAuthenticationRepository> _mockAuthRepository;
    private readonly Mock<IRefreshTokenRepository> _mockRefreshTokenRepository;
    private readonly IMemoryCache _memoryCache;
    private readonly AuthenticationService _sut; // System Under Test

    public AuthenticationServiceTests()
    {
        // Arrange: Set up mocks and dependencies
        _mockJwtGenerator = new Mock<IJwtTokenGenerator>();
        _mockUserRepository = new Mock<IUserRepository>();
        _mockUserKeyRepository = new Mock<IUserKeyRepository>();
        _mockAuthRepository = new Mock<IAuthenticationRepository>();
        _mockRefreshTokenRepository = new Mock<IRefreshTokenRepository>();
        _memoryCache = new MemoryCache(new MemoryCacheOptions());

        // Create the service with mocked dependencies
        _sut = new AuthenticationService(
            _mockJwtGenerator.Object,
            _mockUserRepository.Object,
            _mockUserKeyRepository.Object,
            _mockAuthRepository.Object,
            _mockRefreshTokenRepository.Object,
            _memoryCache
        );
    }

    #region Register Tests

    [Fact]
    public async Task Register_WithValidData_ReturnsAuthenticationResult()
    {
        // Arrange
        var request = new RegisterRequestModel
        {
            Username = "newuser",
            Salt = "test-salt",
            Verifier = "test-verifier",
            UserAgent = "Test Agent"
        };

        var expectedUser = TestDataBuilder.CreateTestUser(id: 1, username: request.Username);
        var expectedAccessToken = "test-access-token";
        var expectedRefreshToken = new RefreshTokenModel
        {
            Token = "test-refresh-token",
            Expires = DateTime.UtcNow.AddDays(7)
        };

        _mockUserRepository
            .Setup(x => x.ExistsAsync(request.Username))
            .ReturnsAsync(false);

        _mockUserRepository
            .Setup(x => x.AddAsync(request.Username, request.Salt, request.Verifier, Role.User))
            .ReturnsAsync(expectedUser);

        _mockJwtGenerator
            .Setup(x => x.GenerateAccessToken(expectedUser.Id, expectedUser.Username))
            .Returns(expectedAccessToken);

        _mockJwtGenerator
            .Setup(x => x.GenerateRefreshToken())
            .Returns(expectedRefreshToken);

        _mockRefreshTokenRepository
            .Setup(x => x.AddAsync(It.IsAny<RefreshToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _sut.Register(request, Role.User);

        // Assert
        result.Should().NotBeNull();
        result.User.Should().NotBeNull();
        result.User.Id.Should().Be(expectedUser.Id);
        result.User.Username.Should().Be(expectedUser.Username);
        result.AccessToken.Should().Be(expectedAccessToken);
        result.RefreshToken.Should().BeEquivalentTo(expectedRefreshToken);

        // Verify all expected calls were made
        _mockUserRepository.Verify(x => x.ExistsAsync(request.Username), Times.Once);
        _mockUserRepository.Verify(x => x.AddAsync(request.Username, request.Salt, request.Verifier, Role.User), Times.Once);
        _mockJwtGenerator.Verify(x => x.GenerateAccessToken(expectedUser.Id, expectedUser.Username), Times.Once);
        _mockRefreshTokenRepository.Verify(x => x.AddAsync(It.IsAny<RefreshToken>()), Times.Once);
    }

    [Fact]
    public async Task Register_WithExistingUsername_ThrowsApiException()
    {
        // Arrange
        var request = new RegisterRequestModel
        {
            Username = "existinguser",
            Salt = "test-salt",
            Verifier = "test-verifier",
            UserAgent = "Test Agent"
        };

        _mockUserRepository
            .Setup(x => x.ExistsAsync(request.Username))
            .ReturnsAsync(true);

        // Act
        Func<Task> act = async () => await _sut.Register(request, Role.User);

        // Assert
        await act.Should().ThrowAsync<ApiException>()
            .Where(e => e.StatusCode == HttpStatusCode.Conflict)
            .Where(e => e.Message == "Username already exists");

        // Verify AddAsync was never called
        _mockUserRepository.Verify(x => x.AddAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Role>()), Times.Never);
    }

    #endregion

    #region RefreshToken Tests

    [Fact]
    public async Task RefreshToken_WithValidToken_ReturnsNewAuthenticationResult()
    {
        // Arrange
        var refreshToken = "valid-refresh-token";
        var testUser = TestDataBuilder.CreateTestUser();
        var testRefreshToken = TestDataBuilder.CreateTestRefreshToken(
            userId: testUser.Id,
            token: refreshToken,
            expires: DateTime.UtcNow.AddDays(7)
        );
        testRefreshToken.User = testUser;

        var newAccessToken = "new-access-token";
        var newRefreshTokenModel = new RefreshTokenModel
        {
            Token = "new-refresh-token",
            Expires = DateTime.UtcNow.AddDays(7)
        };

        _mockRefreshTokenRepository
            .Setup(x => x.WithUser())
            .Returns(_mockRefreshTokenRepository.Object);

        _mockRefreshTokenRepository
            .Setup(x => x.GetAsync(refreshToken))
            .ReturnsAsync(testRefreshToken);

        _mockJwtGenerator
            .Setup(x => x.GenerateAccessToken(testUser.Id, testUser.Username))
            .Returns(newAccessToken);

        _mockJwtGenerator
            .Setup(x => x.GenerateRefreshToken())
            .Returns(newRefreshTokenModel);

        _mockRefreshTokenRepository
            .Setup(x => x.SaveAsync(It.IsAny<RefreshToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _sut.RefreshToken(refreshToken);

        // Assert
        result.Should().NotBeNull();
        result.AccessToken.Should().Be(newAccessToken);
        result.RefreshToken.Token.Should().Be(newRefreshTokenModel.Token);
        result.User.Id.Should().Be(testUser.Id);

        _mockRefreshTokenRepository.Verify(x => x.SaveAsync(It.Is<RefreshToken>(
            rt => rt.Token == newRefreshTokenModel.Token)), Times.Once);
    }

    [Fact]
    public async Task RefreshToken_WithExpiredToken_ThrowsApiException()
    {
        // Arrange
        var refreshToken = "expired-refresh-token";
        var testUser = TestDataBuilder.CreateTestUser();
        var expiredRefreshToken = TestDataBuilder.CreateTestRefreshToken(
            userId: testUser.Id,
            token: refreshToken,
            expires: DateTime.UtcNow.AddDays(-1) // Expired
        );
        expiredRefreshToken.User = testUser;

        _mockRefreshTokenRepository
            .Setup(x => x.WithUser())
            .Returns(_mockRefreshTokenRepository.Object);

        _mockRefreshTokenRepository
            .Setup(x => x.GetAsync(refreshToken))
            .ReturnsAsync(expiredRefreshToken);

        _mockRefreshTokenRepository
            .Setup(x => x.DeleteExpiredAsync(testUser.Id, It.IsAny<DateTime>()))
            .Returns(Task.CompletedTask);

        // Act
        Func<Task> act = async () => await _sut.RefreshToken(refreshToken);

        // Assert
        await act.Should().ThrowAsync<ApiException>()
            .Where(e => e.StatusCode == HttpStatusCode.Unauthorized);

        _mockRefreshTokenRepository.Verify(
            x => x.DeleteExpiredAsync(testUser.Id, It.IsAny<DateTime>()),
            Times.Once);
    }

    [Fact]
    public async Task RefreshToken_WithInvalidToken_ThrowsApiException()
    {
        // Arrange
        var invalidToken = "invalid-token";

        _mockRefreshTokenRepository
            .Setup(x => x.WithUser())
            .Returns(_mockRefreshTokenRepository.Object);

        _mockRefreshTokenRepository
            .Setup(x => x.GetAsync(invalidToken))
            .ReturnsAsync((RefreshToken?)null);

        // Act
        Func<Task> act = async () => await _sut.RefreshToken(invalidToken);

        // Assert
        await act.Should().ThrowAsync<ApiException>()
            .Where(e => e.StatusCode == HttpStatusCode.Unauthorized);
    }

    #endregion

    #region RemoveRefreshToken Tests

    [Fact]
    public async Task RemoveRefreshToken_WithValidTokenAndUser_DeletesToken()
    {
        // Arrange
        var refreshToken = "valid-token";
        var userId = 1;
        var testRefreshToken = TestDataBuilder.CreateTestRefreshToken(userId: userId, token: refreshToken);

        _mockRefreshTokenRepository
            .Setup(x => x.WithUser())
            .Returns(_mockRefreshTokenRepository.Object);

        _mockRefreshTokenRepository
            .Setup(x => x.GetAsync(refreshToken))
            .ReturnsAsync(testRefreshToken);

        _mockRefreshTokenRepository
            .Setup(x => x.DeleteAsync(testRefreshToken))
            .Returns(Task.CompletedTask);

        // Act
        await _sut.RemoveRefreshToken(refreshToken, userId);

        // Assert
        _mockRefreshTokenRepository.Verify(x => x.DeleteAsync(testRefreshToken), Times.Once);
    }

    [Fact]
    public async Task RemoveRefreshToken_WithMismatchedUser_ThrowsApiException()
    {
        // Arrange
        var refreshToken = "valid-token";
        var userId = 1;
        var differentUserId = 2;
        var testRefreshToken = TestDataBuilder.CreateTestRefreshToken(userId: userId, token: refreshToken);

        _mockRefreshTokenRepository
            .Setup(x => x.WithUser())
            .Returns(_mockRefreshTokenRepository.Object);

        _mockRefreshTokenRepository
            .Setup(x => x.GetAsync(refreshToken))
            .ReturnsAsync(testRefreshToken);

        // Act
        Func<Task> act = async () => await _sut.RemoveRefreshToken(refreshToken, differentUserId);

        // Assert
        await act.Should().ThrowAsync<ApiException>()
            .Where(e => e.StatusCode == HttpStatusCode.Unauthorized);

        _mockRefreshTokenRepository.Verify(x => x.DeleteAsync(It.IsAny<RefreshToken>()), Times.Never);
    }

    [Fact]
    public async Task RemoveRefreshToken_WithNonExistentToken_DoesNotThrow()
    {
        // Arrange
        var refreshToken = "non-existent-token";
        var userId = 1;

        _mockRefreshTokenRepository
            .Setup(x => x.WithUser())
            .Returns(_mockRefreshTokenRepository.Object);

        _mockRefreshTokenRepository
            .Setup(x => x.GetAsync(refreshToken))
            .ReturnsAsync((RefreshToken?)null);

        // Act
        Func<Task> act = async () => await _sut.RemoveRefreshToken(refreshToken, userId);

        // Assert - Should not throw
        await act.Should().NotThrowAsync();
        _mockRefreshTokenRepository.Verify(x => x.DeleteAsync(It.IsAny<RefreshToken>()), Times.Never);
    }

    #endregion

    #region GetKeys Tests

    [Fact]
    public async Task GetKeys_WithValidUserId_ReturnsUserKeys()
    {
        // Arrange
        var userId = 1;
        var expectedKeys = new List<UserKey>
        {
            new() { Id = 1, UserId = userId, PublicKey = "public-key-1", PrivateKey = "private-key-1", Salt = "salt-1" },
            new() { Id = 2, UserId = userId, PublicKey = "public-key-2", PrivateKey = "private-key-2", Salt = "salt-2" }
        };

        _mockUserKeyRepository
            .Setup(x => x.GetByUser(userId))
            .ReturnsAsync(expectedKeys);

        // Act
        var result = await _sut.GetKeys(userId);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(2);
        result[0].PublicKey.Should().Be("public-key-1");
        result[1].PublicKey.Should().Be("public-key-2");

        _mockUserKeyRepository.Verify(x => x.GetByUser(userId), Times.Once);
    }

    [Fact]
    public async Task GetKeys_WithNoKeys_ReturnsEmptyList()
    {
        // Arrange
        var userId = 1;
        var emptyKeys = new List<UserKey>();

        _mockUserKeyRepository
            .Setup(x => x.GetByUser(userId))
            .ReturnsAsync(emptyKeys);

        // Act
        var result = await _sut.GetKeys(userId);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    #endregion
}

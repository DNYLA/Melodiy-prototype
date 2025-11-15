namespace Melodiy.Features.Tests.Track;

using FluentAssertions;

using MediatR;

using Melodiy.Features.Album.Query;
using Melodiy.Features.Artist.Models;
using Melodiy.Features.Artist.Query;
using Melodiy.Features.Common.Exceptions;
using Melodiy.Features.Common.Services;
using Melodiy.Features.File;
using Melodiy.Features.Image.Models;
using Melodiy.Features.Track.Command;
using Melodiy.Features.Track.Entities;

using Microsoft.AspNetCore.Http;

using Moq;

using System.Net;

using Xunit;

/// <summary>
/// Unit tests for CreateTrackCommandHandler
/// Demonstrates how to:
/// - Test MediatR command handlers
/// - Mock IMediator for nested queries
/// - Test file upload scenarios
/// - Verify repository interactions
/// </summary>
public class CreateTrackCommandHandlerTests
{
    private readonly Mock<ITrackRepository> _mockTrackRepository;
    private readonly Mock<IFileService> _mockFileService;
    private readonly Mock<IDateTimeProvider> _mockDateTimeProvider;
    private readonly Mock<IMediator> _mockMediator;
    private readonly CreateTrackCommandHandler _sut;

    public CreateTrackCommandHandlerTests()
    {
        _mockTrackRepository = new Mock<ITrackRepository>();
        _mockFileService = new Mock<IFileService>();
        _mockDateTimeProvider = new Mock<IDateTimeProvider>();
        _mockMediator = new Mock<IMediator>();

        _sut = new CreateTrackCommandHandler(
            _mockTrackRepository.Object,
            _mockFileService.Object,
            _mockDateTimeProvider.Object,
            _mockMediator.Object
        );
    }

    [Fact]
    public async Task Handle_WithValidCommand_CreatesTrack()
    {
        // Arrange
        var mockAudioFile = new Mock<IFormFile>();
        var mockImageFile = new Mock<IFormFile>();
        var now = DateTime.UtcNow;

        var command = new CreateTrackCommand
        {
            Title = "Test Track",
            ArtistId = "artist-123",
            Audio = mockAudioFile.Object,
            Image = mockImageFile.Object,
            Public = true,
            Explicit = false,
            Encrypted = false,
            UserId = 1
        };

        var expectedArtist = new ArtistResponse
        {
            Id = "artist-123",
            Name = "Test Artist"
        };

        var expectedFileUpload = new FileUploadResponse
        {
            Path = "/uploads/test.mp3",
            Source = FileSource.Local
        };

        var expectedImage = new ImageResponse
        {
            Id = "image-123",
            Url = "/images/test.jpg"
        };

        // Setup mocks
        _mockMediator
            .Setup(x => x.Send(It.Is<GetArtistQuery>(q => q.Id == command.ArtistId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedArtist);

        _mockFileService
            .Setup(x => x.UploadAudio(command.Audio, command.Public))
            .ReturnsAsync(expectedFileUpload);

        _mockFileService
            .Setup(x => x.GetAudioDuration(command.Audio))
            .ReturnsAsync(180); // 3 minutes

        _mockFileService
            .Setup(x => x.UploadImage(command.Image))
            .ReturnsAsync(expectedImage);

        _mockDateTimeProvider
            .Setup(x => x.UtcNow)
            .Returns(now);

        _mockTrackRepository
            .Setup(x => x.SaveAsync(It.IsAny<Entities.Track>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Title.Should().Be(command.Title);
        result.Duration.Should().Be(180);
        result.Public.Should().BeTrue();

        // Verify all services were called correctly
        _mockMediator.Verify(x => x.Send(It.Is<GetArtistQuery>(q => q.Id == command.ArtistId), It.IsAny<CancellationToken>()), Times.Once);
        _mockFileService.Verify(x => x.UploadAudio(command.Audio, command.Public), Times.Once);
        _mockFileService.Verify(x => x.GetAudioDuration(command.Audio), Times.Once);
        _mockFileService.Verify(x => x.UploadImage(command.Image), Times.Once);
        _mockTrackRepository.Verify(x => x.SaveAsync(It.Is<Entities.Track>(
            t => t.Title == command.Title &&
                 t.Path == expectedFileUpload.Path &&
                 t.ImageId == expectedImage.Id &&
                 t.Duration == 180)), Times.Once);
    }

    [Fact]
    public async Task Handle_WithInvalidArtist_ThrowsApiException()
    {
        // Arrange
        var mockAudioFile = new Mock<IFormFile>();

        var command = new CreateTrackCommand
        {
            Title = "Test Track",
            ArtistId = "invalid-artist",
            Audio = mockAudioFile.Object,
            Public = true,
            Explicit = false,
            Encrypted = false,
            UserId = 1
        };

        _mockMediator
            .Setup(x => x.Send(It.Is<GetArtistQuery>(q => q.Id == command.ArtistId), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ArtistResponse?)null);

        // Act
        Func<Task> act = async () => await _sut.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ApiException>()
            .Where(e => e.StatusCode == HttpStatusCode.NotFound)
            .Where(e => e.Message.Contains($"[Artist]: Id {command.ArtistId} not found"));

        // Verify file services were never called
        _mockFileService.Verify(x => x.UploadAudio(It.IsAny<IFormFile>(), It.IsAny<bool>()), Times.Never);
        _mockTrackRepository.Verify(x => x.SaveAsync(It.IsAny<Entities.Track>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WithoutImage_CreatesTrackWithoutImage()
    {
        // Arrange
        var mockAudioFile = new Mock<IFormFile>();
        var now = DateTime.UtcNow;

        var command = new CreateTrackCommand
        {
            Title = "Test Track",
            ArtistId = "artist-123",
            Audio = mockAudioFile.Object,
            Image = null, // No image
            Public = true,
            Explicit = false,
            Encrypted = false,
            UserId = 1
        };

        var expectedArtist = new ArtistResponse
        {
            Id = "artist-123",
            Name = "Test Artist"
        };

        var expectedFileUpload = new FileUploadResponse
        {
            Path = "/uploads/test.mp3",
            Source = FileSource.Local
        };

        _mockMediator
            .Setup(x => x.Send(It.Is<GetArtistQuery>(q => q.Id == command.ArtistId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedArtist);

        _mockFileService
            .Setup(x => x.UploadAudio(command.Audio, command.Public))
            .ReturnsAsync(expectedFileUpload);

        _mockFileService
            .Setup(x => x.GetAudioDuration(command.Audio))
            .ReturnsAsync(240);

        _mockDateTimeProvider
            .Setup(x => x.UtcNow)
            .Returns(now);

        _mockTrackRepository
            .Setup(x => x.SaveAsync(It.IsAny<Entities.Track>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.ImageId.Should().BeNull();

        // Verify image upload was never called
        _mockFileService.Verify(x => x.UploadImage(It.IsAny<IFormFile>()), Times.Never);
        _mockTrackRepository.Verify(x => x.SaveAsync(It.Is<Entities.Track>(
            t => t.ImageId == null)), Times.Once);
    }

    [Fact]
    public async Task Handle_WithAlbumId_AssociatesTrackWithAlbum()
    {
        // Arrange
        var mockAudioFile = new Mock<IFormFile>();
        var now = DateTime.UtcNow;

        var command = new CreateTrackCommand
        {
            Title = "Test Track",
            ArtistId = "artist-123",
            AlbumId = "album-456",
            Audio = mockAudioFile.Object,
            Public = true,
            Explicit = false,
            Encrypted = false,
            UserId = 1
        };

        var expectedArtist = new ArtistResponse
        {
            Id = "artist-123",
            Name = "Test Artist"
        };

        var expectedAlbum = new Melodiy.Features.Album.Models.AlbumResponse
        {
            Id = "album-456",
            Title = "Test Album"
        };

        var expectedFileUpload = new FileUploadResponse
        {
            Path = "/uploads/test.mp3",
            Source = FileSource.Local
        };

        _mockMediator
            .Setup(x => x.Send(It.Is<GetArtistQuery>(q => q.Id == command.ArtistId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedArtist);

        _mockMediator
            .Setup(x => x.Send(It.Is<GetAlbumQuery>(q => q.Id == command.AlbumId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedAlbum);

        _mockFileService
            .Setup(x => x.UploadAudio(command.Audio, command.Public))
            .ReturnsAsync(expectedFileUpload);

        _mockFileService
            .Setup(x => x.GetAudioDuration(command.Audio))
            .ReturnsAsync(200);

        _mockDateTimeProvider
            .Setup(x => x.UtcNow)
            .Returns(now);

        _mockTrackRepository
            .Setup(x => x.SaveAsync(It.IsAny<Entities.Track>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();

        // Verify album query was called
        _mockMediator.Verify(x => x.Send(It.Is<GetAlbumQuery>(q => q.Id == command.AlbumId), It.IsAny<CancellationToken>()), Times.Once);

        // Verify track was saved with album association
        _mockTrackRepository.Verify(x => x.SaveAsync(It.Is<Entities.Track>(
            t => t.AlbumTrack != null && t.AlbumTrack.AlbumId == expectedAlbum.Id)), Times.Once);
    }

    [Fact]
    public async Task Handle_WithInvalidAlbumId_CreatesTrackWithoutAlbum()
    {
        // Arrange
        var mockAudioFile = new Mock<IFormFile>();
        var now = DateTime.UtcNow;

        var command = new CreateTrackCommand
        {
            Title = "Test Track",
            ArtistId = "artist-123",
            AlbumId = "invalid-album",
            Audio = mockAudioFile.Object,
            Public = true,
            Explicit = false,
            Encrypted = false,
            UserId = 1
        };

        var expectedArtist = new ArtistResponse
        {
            Id = "artist-123",
            Name = "Test Artist"
        };

        var expectedFileUpload = new FileUploadResponse
        {
            Path = "/uploads/test.mp3",
            Source = FileSource.Local
        };

        _mockMediator
            .Setup(x => x.Send(It.Is<GetArtistQuery>(q => q.Id == command.ArtistId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedArtist);

        _mockMediator
            .Setup(x => x.Send(It.Is<GetAlbumQuery>(q => q.Id == command.AlbumId), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Melodiy.Features.Album.Models.AlbumResponse?)null);

        _mockFileService
            .Setup(x => x.UploadAudio(command.Audio, command.Public))
            .ReturnsAsync(expectedFileUpload);

        _mockFileService
            .Setup(x => x.GetAudioDuration(command.Audio))
            .ReturnsAsync(150);

        _mockDateTimeProvider
            .Setup(x => x.UtcNow)
            .Returns(now);

        _mockTrackRepository
            .Setup(x => x.SaveAsync(It.IsAny<Entities.Track>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();

        // Verify track was saved without album association
        _mockTrackRepository.Verify(x => x.SaveAsync(It.Is<Entities.Track>(
            t => t.AlbumTrack == null)), Times.Once);
    }
}

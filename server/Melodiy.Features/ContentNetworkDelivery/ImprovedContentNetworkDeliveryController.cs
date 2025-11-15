namespace Melodiy.Features.ContentNetworkDelivery;

using Melodiy.Features.Common.Exceptions;
using Melodiy.Features.Track;
using Melodiy.Features.User;
using Melodiy.Integrations.Common;
using Melodiy.Integrations.Common.File;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Net.Http.Headers;

using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using System.Text;

/// <summary>
/// Modern CDN controller with streaming, range requests, ETags, and proper caching
/// </summary>
[ApiController]
[Route("api/cdn")]
public class ImprovedContentNetworkDeliveryController(
    IDistributedCache cache,
    ITrackRepository trackRepository,
    IUserService userService,
    IFileRepository fileRepository,
    ILogger<ImprovedContentNetworkDeliveryController> logger) : ControllerBase
{
    private readonly IDistributedCache _cache = cache;
    private readonly ITrackRepository _trackRepository = trackRepository;
    private readonly IUserService _userService = userService;
    private readonly IFileRepository _fileRepository = fileRepository;
    private readonly ILogger<ImprovedContentNetworkDeliveryController> _logger = logger;
    private static readonly FileExtensionContentTypeProvider _contentTypeProvider = new();

    /// <summary>
    /// Serves files with proper streaming, range requests, ETags, and caching
    /// </summary>
    [HttpGet("{*subPath}")]
    [ResponseCache(Duration = 3600, VaryByHeader = "Range", Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> Get(string subPath, CancellationToken cancellationToken = default)
    {
        using var activity = Activity.Current?.Source.StartActivity("CDN.GetFile");
        activity?.SetTag("file.path", subPath);

        try
        {
            var bucket = GetBucketType(subPath);
            activity?.SetTag("file.bucket", bucket.ToString());

            // Check access for private tracks BEFORE loading file
            if (bucket == StorageBucket.TracksPrivate && !await HasAccess(subPath, cancellationToken))
            {
                _logger.LogWarning("Unauthorized access attempt to private track: {Path}", subPath);
                return Unauthorized();
            }

            // Get file stream from repository
            var fileStream = await GetFileStream(subPath, bucket, cancellationToken);
            if (fileStream == null)
            {
                _logger.LogWarning("File not found: {Path}", subPath);
                return NotFound();
            }

            // Generate ETag for cache validation
            var etag = await GenerateETag(subPath, bucket);

            // Check if client has cached version
            if (Request.Headers.IfNoneMatch.ToString() == etag)
            {
                fileStream.Dispose();
                return StatusCode(304); // Not Modified
            }

            // Determine content type
            var contentType = GetContentType(subPath);

            // Set cache headers based on bucket type
            SetCacheHeaders(bucket, etag);

            // Handle range requests (essential for audio/video streaming)
            if (Request.Headers.Range.Count > 0)
            {
                return await HandleRangeRequest(fileStream, contentType, etag, cancellationToken);
            }

            // Return full file with streaming
            return File(fileStream, contentType, enableRangeProcessing: true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error serving file: {Path}", subPath);
            return StatusCode(500, "Error serving file");
        }
    }

    /// <summary>
    /// Health check endpoint for CDN
    /// </summary>
    [HttpGet("health")]
    public IActionResult Health()
    {
        return Ok(new { status = "healthy", timestamp = DateTime.UtcNow });
    }

    private static StorageBucket GetBucketType(string subPath)
    {
        if (subPath.StartsWith("images", StringComparison.OrdinalIgnoreCase))
        {
            return StorageBucket.Images;
        }

        if (subPath.StartsWith("tracks-private", StringComparison.OrdinalIgnoreCase))
        {
            return StorageBucket.TracksPrivate;
        }

        if (subPath.StartsWith("tracks", StringComparison.OrdinalIgnoreCase))
        {
            return StorageBucket.TrackPublic;
        }

        throw new ApiException(HttpStatusCode.NotFound);
    }

    private async Task<Stream?> GetFileStream(string fileName, StorageBucket bucket, CancellationToken cancellationToken)
    {
        try
        {
            // Try to get from IFileRepository (supports multiple backends)
            // This is a placeholder - you'll need to add GetFileStream to IFileRepository interface
            return await GetFileStreamFromDisk(fileName, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading file stream: {FileName}", fileName);
            return null;
        }
    }

    private static async Task<Stream?> GetFileStreamFromDisk(string fileName, CancellationToken cancellationToken)
    {
        try
        {
            var filePath = Path.Join(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "Melodiy",
                fileName);

            if (!File.Exists(filePath))
            {
                return null;
            }

            // Use FileStream with async support and proper buffering
            return new FileStream(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 81920, // 80KB buffer for optimal streaming
                useAsync: true);
        }
        catch
        {
            return null;
        }
    }

    private async Task<bool> HasAccess(string fileName, CancellationToken cancellationToken)
    {
        var strippedPath = fileName.Replace("tracks-private/", string.Empty, StringComparison.OrdinalIgnoreCase);

        var user = await _userService.GetUserDetails();
        if (user == null) return false;

        // Check cache first to avoid DB query
        var cacheKey = $"access:{user.Id}:{strippedPath}";
        var cachedAccess = await _cache.GetStringAsync(cacheKey, cancellationToken);
        if (cachedAccess != null)
        {
            return bool.Parse(cachedAccess);
        }

        var hasAccess = await _trackRepository.AsQueryable().AnyAsync(x =>
            x.Path != null &&
            x.Path.Equals(strippedPath, StringComparison.OrdinalIgnoreCase) &&
            x.UserId == user.Id &&
            x.Source == SourceType.Local &&
            !x.Public, cancellationToken);

        // Cache the access result for 5 minutes
        await _cache.SetStringAsync(
            cacheKey,
            hasAccess.ToString(),
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5) },
            cancellationToken);

        return hasAccess;
    }

    private async Task<string> GenerateETag(string subPath, StorageBucket bucket)
    {
        // Try to get from cache first
        var cacheKey = $"etag:{subPath}";
        var cachedETag = await _cache.GetStringAsync(cacheKey);
        if (cachedETag != null)
        {
            return cachedETag;
        }

        // Generate ETag based on file path and last modified time
        var filePath = Path.Join(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "Melodiy",
            subPath);

        if (!File.Exists(filePath))
        {
            return string.Empty;
        }

        var fileInfo = new FileInfo(filePath);
        var etagSource = $"{subPath}:{fileInfo.LastWriteTimeUtc.Ticks}:{fileInfo.Length}";
        var hash = MD5.HashData(Encoding.UTF8.GetBytes(etagSource));
        var etag = $"\"{Convert.ToHexString(hash)}\"";

        // Cache ETag for 30 minutes
        await _cache.SetStringAsync(
            cacheKey,
            etag,
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30) });

        return etag;
    }

    private static string GetContentType(string path)
    {
        if (_contentTypeProvider.TryGetContentType(path, out var contentType))
        {
            return contentType;
        }

        // Default content types for common audio formats
        var extension = Path.GetExtension(path).ToLowerInvariant();
        return extension switch
        {
            ".mp3" => "audio/mpeg",
            ".flac" => "audio/flac",
            ".wav" => "audio/wav",
            ".m4a" => "audio/mp4",
            ".ogg" => "audio/ogg",
            ".opus" => "audio/opus",
            ".webm" => "audio/webm",
            _ => "application/octet-stream"
        };
    }

    private void SetCacheHeaders(StorageBucket bucket, string etag)
    {
        Response.Headers.ETag = etag;

        if (bucket != StorageBucket.TracksPrivate)
        {
            // Public files - aggressive caching
            Response.Headers.CacheControl = "public, max-age=3600, immutable";
            Response.Headers.Expires = DateTime.UtcNow.AddHours(1).ToString("R");
        }
        else
        {
            // Private files - no cache
            Response.Headers.CacheControl = "private, no-cache, no-store, must-revalidate";
            Response.Headers.Pragma = "no-cache";
            Response.Headers.Expires = "0";
        }

        Response.Headers.AcceptRanges = "bytes";
    }

    private async Task<IActionResult> HandleRangeRequest(
        Stream fileStream,
        string contentType,
        string etag,
        CancellationToken cancellationToken)
    {
        var rangeHeader = Request.Headers.Range.ToString();
        var fileSize = fileStream.Length;

        // Parse range header (format: "bytes=0-1023" or "bytes=1024-")
        var rangeMatch = System.Text.RegularExpressions.Regex.Match(rangeHeader, @"bytes=(\d+)-(\d*)");
        if (!rangeMatch.Success)
        {
            fileStream.Dispose();
            return BadRequest("Invalid range header");
        }

        var start = long.Parse(rangeMatch.Groups[1].Value);
        var end = string.IsNullOrEmpty(rangeMatch.Groups[2].Value)
            ? fileSize - 1
            : long.Parse(rangeMatch.Groups[2].Value);

        if (start >= fileSize || end >= fileSize || start > end)
        {
            fileStream.Dispose();
            Response.Headers.ContentRange = $"bytes */{fileSize}";
            return StatusCode(416); // Range Not Satisfiable
        }

        var length = end - start + 1;

        // Seek to start position
        fileStream.Seek(start, SeekOrigin.Begin);

        // Set range response headers
        Response.StatusCode = 206; // Partial Content
        Response.Headers.ContentRange = $"bytes {start}-{end}/{fileSize}";
        Response.Headers.ContentLength = length;
        Response.Headers.ETag = etag;

        // Return partial content with limited stream
        return File(new LimitedStream(fileStream, length), contentType);
    }
}

/// <summary>
/// Helper stream that limits reading to a specific number of bytes
/// </summary>
public class LimitedStream : Stream
{
    private readonly Stream _baseStream;
    private long _remainingBytes;

    public LimitedStream(Stream baseStream, long maxBytes)
    {
        _baseStream = baseStream;
        _remainingBytes = maxBytes;
    }

    public override bool CanRead => _baseStream.CanRead;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => _remainingBytes;
    public override long Position
    {
        get => _baseStream.Position;
        set => throw new NotSupportedException();
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        if (_remainingBytes <= 0) return 0;

        var toRead = (int)Math.Min(count, _remainingBytes);
        var bytesRead = _baseStream.Read(buffer, offset, toRead);
        _remainingBytes -= bytesRead;
        return bytesRead;
    }

    public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
    {
        if (_remainingBytes <= 0) return 0;

        var toRead = (int)Math.Min(count, _remainingBytes);
        var bytesRead = await _baseStream.ReadAsync(buffer.AsMemory(offset, toRead), cancellationToken);
        _remainingBytes -= bytesRead;
        return bytesRead;
    }

    public override void Flush() => _baseStream.Flush();
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _baseStream?.Dispose();
        }
        base.Dispose(disposing);
    }
}

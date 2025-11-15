namespace Melodiy.Integrations.Minio;

using Melodiy.Integrations.Common;
using Melodiy.Integrations.Common.File;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Minio;
using Minio.DataModel.Args;
using Minio.Exceptions;

/// <summary>
/// MinIO-based file repository with .NET Aspire support
/// Provides S3-compatible object storage with built-in CDN features
/// </summary>
public sealed class MinioFileRepository : IFileRepository
{
    private readonly IMinioClient _minioClient;
    private readonly MinioSettings _settings;
    private readonly IHashService _hashService;
    private readonly ILogger<MinioFileRepository> _logger;

    public MinioFileRepository(
        IMinioClient minioClient,
        IOptions<MinioSettings> settings,
        IHashService hashService,
        ILogger<MinioFileRepository> logger)
    {
        _minioClient = minioClient;
        _settings = settings.Value;
        _hashService = hashService;
        _logger = logger;
    }

    public async Task<FileResponse> UploadFile(IFormFile file, string subPath, StorageBucket bucket)
    {
        var bucketName = BucketName(bucket);

        using MemoryStream memoryStream = new();
        await file.CopyToAsync(memoryStream);

        var fileHash = _hashService.File(memoryStream);
        var fileName = fileHash + Path.GetExtension(file.FileName);
        var fullPath = $"{subPath}/{fileName}";

        var model = new FileResponse
        {
            Url = string.Empty,
            Path = fullPath,
            Source = SourceType.Minio
        };

        try
        {
            // Check if file already exists
            if (!await IsDuplicate(fullPath, bucketName))
            {
                // Reset stream position before upload
                memoryStream.Position = 0;

                var contentType = GetContentType(file.FileName);

                var putObjectArgs = new PutObjectArgs()
                    .WithBucket(bucketName)
                    .WithObject(fullPath)
                    .WithStreamData(memoryStream)
                    .WithObjectSize(memoryStream.Length)
                    .WithContentType(contentType);

                await _minioClient.PutObjectAsync(putObjectArgs);

                _logger.LogInformation("Uploaded file to MinIO: {Bucket}/{Path}", bucketName, fullPath);
            }
            else
            {
                _logger.LogInformation("File already exists in MinIO: {Bucket}/{Path}", bucketName, fullPath);
            }

            model.Url = await GetUrl(fullPath, bucket);
            return model;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading file to MinIO: {Bucket}/{Path}", bucketName, fullPath);
            throw;
        }
    }

    public async Task<bool> DeleteFile(string subPath, StorageBucket bucket)
    {
        var bucketName = BucketName(bucket);

        try
        {
            var removeObjectArgs = new RemoveObjectArgs()
                .WithBucket(bucketName)
                .WithObject(subPath);

            await _minioClient.RemoveObjectAsync(removeObjectArgs);

            _logger.LogInformation("Deleted file from MinIO: {Bucket}/{Path}", bucketName, subPath);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting file from MinIO: {Bucket}/{Path}", bucketName, subPath);
            return false;
        }
    }

    public async Task<string> GetUrl(string subPath, StorageBucket bucket)
    {
        var bucketName = BucketName(bucket);

        try
        {
            if (bucket != StorageBucket.TracksPrivate)
            {
                // Public URL for public buckets
                // If using MinIO with a public endpoint, construct direct URL
                if (!string.IsNullOrEmpty(_settings.PublicEndpoint))
                {
                    return $"{_settings.PublicEndpoint}/{bucketName}/{subPath}";
                }

                // Otherwise generate presigned URL with long expiration
                var presignedArgs = new PresignedGetObjectArgs()
                    .WithBucket(bucketName)
                    .WithObject(subPath)
                    .WithExpiry(60 * 60 * 24 * 7); // 7 days

                return await _minioClient.PresignedGetObjectAsync(presignedArgs);
            }
            else
            {
                // Private files - short-lived presigned URL (2 hours)
                var presignedArgs = new PresignedGetObjectArgs()
                    .WithBucket(bucketName)
                    .WithObject(subPath)
                    .WithExpiry(60 * 120); // 2 hours

                return await _minioClient.PresignedGetObjectAsync(presignedArgs);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating URL for MinIO object: {Bucket}/{Path}", bucketName, subPath);
            return string.Empty;
        }
    }

    /// <summary>
    /// Gets a stream for reading a file (used by CDN controller)
    /// </summary>
    public async Task<Stream?> GetFileStream(string subPath, StorageBucket bucket)
    {
        var bucketName = BucketName(bucket);

        try
        {
            var memoryStream = new MemoryStream();

            var getObjectArgs = new GetObjectArgs()
                .WithBucket(bucketName)
                .WithObject(subPath)
                .WithCallbackStream(async (stream) =>
                {
                    await stream.CopyToAsync(memoryStream);
                });

            await _minioClient.GetObjectAsync(getObjectArgs);

            memoryStream.Position = 0;
            return memoryStream;
        }
        catch (ObjectNotFoundException)
        {
            _logger.LogWarning("File not found in MinIO: {Bucket}/{Path}", bucketName, subPath);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving file stream from MinIO: {Bucket}/{Path}", bucketName, subPath);
            return null;
        }
    }

    public async Task Initialise()
    {
        try
        {
            var publicImageBucket = BucketName(StorageBucket.Images);
            var publicTrackBucket = BucketName(StorageBucket.TrackPublic);
            var privateTrackBucket = BucketName(StorageBucket.TracksPrivate);

            await EnsureBucketExists(publicImageBucket, isPublic: true);
            await EnsureBucketExists(publicTrackBucket, isPublic: true);
            await EnsureBucketExists(privateTrackBucket, isPublic: false);

            _logger.LogInformation("MinIO buckets initialized successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error initializing MinIO buckets");
            throw;
        }
    }

    public SourceType GetSourceType() => SourceType.Minio;

    private async Task EnsureBucketExists(string bucketName, bool isPublic)
    {
        try
        {
            var beArgs = new BucketExistsArgs()
                .WithBucket(bucketName);

            bool found = await _minioClient.BucketExistsAsync(beArgs);

            if (!found)
            {
                var mbArgs = new MakeBucketArgs()
                    .WithBucket(bucketName);

                await _minioClient.MakeBucketAsync(mbArgs);

                _logger.LogInformation("Created MinIO bucket: {Bucket}", bucketName);

                // Set bucket policy if public
                if (isPublic)
                {
                    await SetPublicPolicy(bucketName);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error ensuring bucket exists: {Bucket}", bucketName);
            throw;
        }
    }

    private async Task SetPublicPolicy(string bucketName)
    {
        try
        {
            // Public read-only policy
            var policy = $$"""
            {
                "Version": "2012-10-17",
                "Statement": [
                    {
                        "Effect": "Allow",
                        "Principal": {
                            "AWS": ["*"]
                        },
                        "Action": ["s3:GetObject"],
                        "Resource": ["arn:aws:s3:::{{bucketName}}/*"]
                    }
                ]
            }
            """;

            var setPolicyArgs = new SetPolicyArgs()
                .WithBucket(bucketName)
                .WithPolicy(policy);

            await _minioClient.SetPolicyAsync(setPolicyArgs);

            _logger.LogInformation("Set public policy for bucket: {Bucket}", bucketName);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not set public policy for bucket: {Bucket}", bucketName);
            // Don't throw - policy setting is optional
        }
    }

    private async Task<bool> IsDuplicate(string path, string bucketName)
    {
        try
        {
            var statObjectArgs = new StatObjectArgs()
                .WithBucket(bucketName)
                .WithObject(path);

            await _minioClient.StatObjectAsync(statObjectArgs);
            return true; // Object exists
        }
        catch (ObjectNotFoundException)
        {
            return false; // Object doesn't exist
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking for duplicate: {Bucket}/{Path}", bucketName, path);
            return false;
        }
    }

    private static string BucketName(StorageBucket bucket)
    {
        return bucket switch
        {
            StorageBucket.Images => "images",
            StorageBucket.TrackPublic => "tracks",
            StorageBucket.TracksPrivate => "tracks-private",
            _ => throw new Exception("Unknown StorageBucket type")
        };
    }

    private static string GetContentType(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return extension switch
        {
            ".mp3" => "audio/mpeg",
            ".flac" => "audio/flac",
            ".wav" => "audio/wav",
            ".m4a" => "audio/mp4",
            ".ogg" => "audio/ogg",
            ".opus" => "audio/opus",
            ".webm" => "audio/webm",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            _ => "application/octet-stream"
        };
    }
}

/// <summary>
/// MinIO configuration settings
/// </summary>
public class MinioSettings
{
    public const string SectionName = "Minio";

    public string Endpoint { get; set; } = "localhost:9000";
    public string AccessKey { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
    public bool UseSSL { get; set; } = false;
    public string PublicEndpoint { get; set; } = string.Empty; // Optional: public-facing URL
}

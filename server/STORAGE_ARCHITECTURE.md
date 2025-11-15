# Storage Backend Architecture

## How the Storage System Works

### Overview

The storage system uses **Dependency Injection** to automatically select the correct storage backend based on configuration. No code changes needed - just configure `appsettings.json`!

---

## Architecture Diagram

```
┌─────────────────────────────────────────────────────────────┐
│                    Application Layer                         │
│  (Controllers, Services - don't know about storage details)  │
└───────────────────────┬─────────────────────────────────────┘
                        │
                        ▼
           ┌────────────────────────┐
           │   IFileRepository      │  ← Interface (abstraction)
           │  (Dependency Injection) │
           └────────────┬────────────┘
                        │
        ┌───────────────┼───────────────┐
        │               │               │
        ▼               ▼               ▼
┌──────────────┐ ┌──────────────┐ ┌──────────────┐
│    Local     │ │    MinIO     │ │  Supabase    │  ← Implementations
│ FileRepo     │ │ FileRepo     │ │ FileRepo     │
└──────┬───────┘ └──────┬───────┘ └──────┬───────┘
       │                │                │
       ▼                ▼                ▼
┌──────────────┐ ┌──────────────┐ ┌──────────────┐
│ Local Disk   │ │ MinIO S3     │ │ Supabase     │  ← Storage
│ /var/lib/... │ │ Buckets      │ │ Cloud        │
└──────────────┘ └──────────────┘ └──────────────┘
```

---

## Dependency Injection Selection

### Configuration Priority

```csharp
// server/Melodiy.Integrations/DependencyInjection.cs

public static IServiceCollection RegisterFileRepository(
    this IServiceCollection services,
    ConfigurationManager configuration)
{
    // 1. Check for MinIO configuration
    if (configuration.GetSection(MinioSettings.SectionName).GetChildren().Any())
    {
        return services.AddMinioFileRepository(configuration);
    }

    // 2. Check for Supabase configuration
    if (configuration.GetSection(SupabaseSettings.SectionName).GetChildren().Any())
    {
        return services.AddSupabaseFileRepository(configuration);
    }

    // 3. Default to local storage
    return services.AddDefaultFileProvider();
}
```

**Only ONE implementation gets registered!**

---

## Configuration Examples

### Option 1: Local Storage (Default)

**appsettings.json**:
```json
{
  // No Minio section
  // No Supabase section
}
```

**What happens**:
```
RegisterFileRepository() called
  ↓
MinIO config exists? NO
  ↓
Supabase config exists? NO
  ↓
Use LocalFileRepository
  ↓
DI Container registers: IFileRepository → LocalFileRepository
```

**Files stored in**: `/var/lib/Melodiy/` (or configured path)

---

### Option 2/3: MinIO Storage

**appsettings.json**:
```json
{
  "Minio": {
    "Endpoint": "localhost:9000",
    "AccessKey": "melodiy",
    "SecretKey": "melodiy123",
    "UseSSL": false,
    "PublicEndpoint": "http://localhost:9000"
  }
}
```

**What happens**:
```
RegisterFileRepository() called
  ↓
MinIO config exists? YES ✓
  ↓
Use MinioFileRepository
  ↓
DI Container registers: IFileRepository → MinioFileRepository
```

**Files stored in**: MinIO S3 buckets (localhost:9000)

---

### Alternative: Supabase Storage

**appsettings.json**:
```json
{
  "Supabase": {
    "Url": "https://xxx.supabase.co",
    "ServiceRole": "your-service-role-key"
  }
}
```

**What happens**:
```
RegisterFileRepository() called
  ↓
MinIO config exists? NO
  ↓
Supabase config exists? YES ✓
  ↓
Use SupabaseFileRepository
  ↓
DI Container registers: IFileRepository → SupabaseFileRepository
```

**Files stored in**: Supabase cloud storage

---

## Code Flow Examples

### Example 1: Uploading a File

```csharp
// In your upload service/controller
public class TrackService
{
    private readonly IFileRepository _fileRepository;

    // DI automatically injects the correct implementation!
    public TrackService(IFileRepository fileRepository)
    {
        _fileRepository = fileRepository;
    }

    public async Task<Track> UploadTrack(IFormFile file)
    {
        // This calls the correct implementation based on config
        var fileResponse = await _fileRepository.UploadFile(
            file,
            "tracks",
            StorageBucket.TrackPublic
        );

        // LocalFileRepository:  saves to /var/lib/Melodiy/tracks/
        // MinioFileRepository:  saves to MinIO bucket "tracks"
        // SupabaseFileRepository: saves to Supabase bucket "tracks"

        // Your code doesn't need to know which!
        return new Track { Path = fileResponse.Path };
    }
}
```

---

### Example 2: Streaming a File (CDN)

```csharp
// In ImprovedContentNetworkDeliveryController
public class ImprovedContentNetworkDeliveryController : ControllerBase
{
    private readonly IFileRepository _fileRepository;

    // DI automatically injects the correct implementation!
    public ImprovedContentNetworkDeliveryController(IFileRepository fileRepository)
    {
        _fileRepository = fileRepository;
    }

    [HttpGet("{*subPath}")]
    public async Task<IActionResult> Get(string subPath)
    {
        var bucket = GetBucketType(subPath);

        // This calls the correct implementation based on config
        var stream = await _fileRepository.GetFileStream(subPath, bucket);

        // LocalFileRepository:  opens FileStream from disk
        // MinioFileRepository:  downloads from MinIO and returns stream
        // SupabaseFileRepository: downloads from Supabase and returns stream

        if (stream == null) return NotFound();

        return File(stream, "audio/mpeg", enableRangeProcessing: true);
    }
}
```

---

## Implementation Details

### LocalFileRepository (Option 1)

```csharp
public class LocalFileRepository : IFileRepository
{
    public async Task<Stream?> GetFileStream(string subPath, StorageBucket bucket)
    {
        var bucketPath = BucketPath(bucket); // e.g., /var/lib/Melodiy/tracks/
        var fullPath = Path.Join(bucketPath, subPath);

        if (!File.Exists(fullPath)) return null;

        // Direct file stream from disk
        return new FileStream(
            fullPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 81920,
            useAsync: true
        );
    }
}
```

**Pros**:
- Simple, no external dependencies
- Fast for single-server deployments

**Cons**:
- Docker volume mounting challenges
- Doesn't scale to multiple servers
- No S3 compatibility

---

### MinioFileRepository (Option 2/3)

```csharp
public class MinioFileRepository : IFileRepository
{
    private readonly IMinioClient _minioClient;

    public async Task<Stream?> GetFileStream(string subPath, StorageBucket bucket)
    {
        var bucketName = BucketName(bucket); // e.g., "tracks"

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
            return null;
        }
    }
}
```

**Pros**:
- S3-compatible API (industry standard)
- Works perfectly in Docker
- Can scale to multiple servers
- Can migrate to AWS S3 later without code changes
- Self-hosted (no cloud required)

**Cons**:
- Requires MinIO service running
- Slightly more complex setup

---

### SupabaseFileRepository (Alternative)

```csharp
public class SupabaseFileRepository : IFileRepository
{
    private readonly Client _client;

    public async Task<Stream?> GetFileStream(string subPath, StorageBucket bucket)
    {
        var bucketName = BucketName(bucket);

        try
        {
            var bytes = await _client.Storage
                .From(bucketName)
                .Download(subPath);

            if (bytes == null || bytes.Length == 0) return null;

            return new MemoryStream(bytes);
        }
        catch
        {
            return null;
        }
    }
}
```

**Pros**:
- Fully managed (no infrastructure to maintain)
- Global CDN included
- Built-in authentication

**Cons**:
- Requires cloud subscription
- Not self-hosted
- Vendor lock-in

---

## Switching Between Storage Backends

### No Code Changes Required!

Just update `appsettings.json`:

```bash
# Start with local storage
# (no config)

# Switch to MinIO
cat >> appsettings.json <<EOF
{
  "Minio": {
    "Endpoint": "localhost:9000",
    "AccessKey": "melodiy",
    "SecretKey": "melodiy123"
  }
}
EOF

# Restart application
# Files now go to MinIO automatically!
```

---

## Data Migration Between Backends

If you want to migrate existing files:

### Local → MinIO

```bash
# Install MinIO CLI
brew install minio/stable/mc

# Configure
mc alias set local http://localhost:9000 melodiy melodiy123

# Copy files
mc cp --recursive /var/lib/Melodiy/tracks/ local/tracks/
mc cp --recursive /var/lib/Melodiy/images/ local/images/
mc cp --recursive /var/lib/Melodiy/tracks-private/ local/tracks-private/

# Update appsettings.json to use MinIO
# Restart application
```

### MinIO → Local (reverse)

```bash
# Copy files back
mc cp --recursive local/tracks/ /var/lib/Melodiy/tracks/
mc cp --recursive local/images/ /var/lib/Melodiy/images/
mc cp --recursive local/tracks-private/ /var/lib/Melodiy/tracks-private/

# Remove Minio section from appsettings.json
# Restart application
```

---

## Testing with Different Backends

### Unit Tests (Mock)

```csharp
[Test]
public async Task UploadTrack_CallsFileRepository()
{
    // Arrange
    var mockRepo = new Mock<IFileRepository>();
    mockRepo
        .Setup(x => x.UploadFile(It.IsAny<IFormFile>(), It.IsAny<string>(), It.IsAny<StorageBucket>()))
        .ReturnsAsync(new FileResponse { Path = "tracks/test.mp3" });

    var service = new TrackService(mockRepo.Object);

    // Act
    var result = await service.UploadTrack(mockFile);

    // Assert
    mockRepo.Verify(x => x.UploadFile(...), Times.Once);
}
```

### Integration Tests (Different Backends)

```csharp
[TestFixture]
public class LocalStorageIntegrationTests
{
    private IFileRepository _repository;

    [SetUp]
    public void SetUp()
    {
        _repository = new LocalFileRepository(...);
    }

    [Test]
    public async Task CanUploadAndRetrieveFile()
    {
        var response = await _repository.UploadFile(...);
        var stream = await _repository.GetFileStream(response.Path, bucket);
        Assert.That(stream, Is.Not.Null);
    }
}

[TestFixture]
public class MinioStorageIntegrationTests
{
    private IFileRepository _repository;

    [SetUp]
    public void SetUp()
    {
        _repository = new MinioFileRepository(...);
    }

    [Test]
    public async Task CanUploadAndRetrieveFile()
    {
        // Same test, different implementation!
        var response = await _repository.UploadFile(...);
        var stream = await _repository.GetFileStream(response.Path, bucket);
        Assert.That(stream, Is.Not.Null);
    }
}
```

---

## Summary

### Key Principles

1. **Interface Segregation**: `IFileRepository` defines the contract
2. **Dependency Injection**: Runtime selects implementation based on config
3. **Single Responsibility**: Each repository handles ONE storage type
4. **Open/Closed**: Add new storage backends without changing existing code

### Why This Design?

✅ **Flexibility**: Switch storage without code changes
✅ **Testability**: Easy to mock for unit tests
✅ **Maintainability**: Each class has one job
✅ **Scalability**: Can add new backends (Azure Blob, AWS S3, etc.)
✅ **Clean Architecture**: Business logic doesn't know about storage details

### User Choice

Users configure their preference in `appsettings.json`:
- **Local** (default): No config needed, files on disk
- **MinIO**: Add Minio section, files in S3-compatible storage
- **Supabase**: Add Supabase section, files in cloud

**The application code never changes!**

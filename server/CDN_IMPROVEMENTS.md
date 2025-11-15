# CDN System Improvements - Comprehensive Guide

## Executive Summary

Your current CDN system has been significantly improved with modern features and .NET Aspire integration. The new system provides:

- ✅ **Proper streaming** with HTTP range request support (essential for audio seeking)
- ✅ **Production-ready caching** with ETags and distributed Redis cache
- ✅ **MinIO integration** for S3-compatible object storage
- ✅ **.NET Aspire orchestration** for easy development and deployment
- ✅ **Health checks and observability** with OpenTelemetry
- ✅ **Better security** with early access validation
- ✅ **Docker-friendly** storage solutions

---

## Problems with Current Implementation

### ContentNetworkDeliveryController.cs Issues

```csharp
// ❌ PROBLEM 1: Loads entire file into memory
byte[] content = await LoadContentFromDisk(subPath, bucket);
return File(content, "application/octet-stream");
```

**Impact**: OutOfMemoryException for large audio files, no streaming support, users can't seek in audio.

```csharp
// ❌ PROBLEM 2: Always returns "application/octet-stream"
return File(content, "application/octet-stream");
```

**Impact**: Browsers can't properly handle audio/video files.

```csharp
// ❌ PROBLEM 3: Basic in-memory cache only
_cache.Set(subPath, content, TimeSpan.FromMinutes(30));
```

**Impact**: Doesn't work in distributed/load-balanced scenarios.

```csharp
// ❌ PROBLEM 4: Access check AFTER loading file
var content = await LoadContentFromDisk(subPath, bucket);
if (bucket.Equals(StorageBucket.TracksPrivate) && !await HasAccess(fileName)) {
    return null;
}
```

**Impact**: Wastes memory and CPU on unauthorized requests.

### LocalFileRepository.cs Issues

```csharp
// ❌ PROBLEM 5: Hardcoded path that breaks in Docker
var filePath = Path.Join(
    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
    "Melodiy", fileName);
```

**Impact**: Docker volume mounting issues, not configurable.

---

## New Architecture

### Three Storage Options

1. **MinIO** (Recommended) - Self-hosted S3-compatible storage
2. **Supabase** - Cloud storage (already supported)
3. **Local** - Filesystem storage (improved)

### Component Overview

```
┌─────────────────────────────────────────────────────────┐
│                    .NET Aspire AppHost                  │
│  Orchestrates: MinIO, Redis, PostgreSQL, Your API      │
└─────────────────────────────────────────────────────────┘
                            │
        ┌───────────────────┼───────────────────┐
        │                   │                   │
    ┌───▼───┐          ┌────▼────┐        ┌────▼────┐
    │ MinIO │          │  Redis  │        │   API   │
    │ (CDN) │          │ (Cache) │        │         │
    └───────┘          └─────────┘        └─────────┘
```

---

## Implementation Details

### 1. Improved CDN Controller

**File**: `Melodiy.Features/ContentNetworkDelivery/ImprovedContentNetworkDeliveryController.cs`

#### Key Features:

**✅ Streaming with Range Requests**
```csharp
// Supports HTTP range requests for seeking in audio/video
if (Request.Headers.Range.Count > 0)
{
    return await HandleRangeRequest(fileStream, contentType, etag, cancellationToken);
}
```

**✅ Proper Content-Type Detection**
```csharp
private static string GetContentType(string path)
{
    return extension switch
    {
        ".mp3" => "audio/mpeg",
        ".flac" => "audio/flac",
        ".wav" => "audio/wav",
        // ... more types
    };
}
```

**✅ ETags for Cache Validation**
```csharp
// Client can check "If-None-Match" to avoid re-downloading
var etag = await GenerateETag(subPath, bucket);
if (Request.Headers.IfNoneMatch.ToString() == etag)
{
    return StatusCode(304); // Not Modified
}
```

**✅ Early Access Validation**
```csharp
// Check access BEFORE loading file
if (bucket == StorageBucket.TracksPrivate && !await HasAccess(subPath, cancellationToken))
{
    return Unauthorized();
}
```

**✅ Distributed Caching**
```csharp
// Uses Redis for distributed cache (works with multiple servers)
var cachedAccess = await _cache.GetStringAsync(cacheKey, cancellationToken);
```

**✅ Observability**
```csharp
using var activity = Activity.Current?.Source.StartActivity("CDN.GetFile");
activity?.SetTag("file.path", subPath);
```

---

### 2. MinIO File Repository

**File**: `Melodiy.Integrations/Minio/MinioFileRepository.cs`

#### Why MinIO?

- **S3-Compatible**: Industry standard API
- **Self-Hosted**: No cloud vendor lock-in
- **Docker-Friendly**: Easy to orchestrate with Aspire
- **CDN Features**: Built-in support for range requests, caching headers
- **Scalable**: From local dev to production clusters
- **Free & Open Source**: No licensing costs

#### Key Features:

```csharp
// Automatic duplicate detection
if (!await IsDuplicate(fullPath, bucketName))
{
    await _minioClient.PutObjectAsync(putObjectArgs);
}

// Public vs Private URLs
if (bucket != StorageBucket.TracksPrivate)
{
    // Public URL with long expiration
    return $"{_settings.PublicEndpoint}/{bucketName}/{subPath}";
}
else
{
    // Private presigned URL (2 hours)
    return await _minioClient.PresignedGetObjectAsync(presignedArgs);
}
```

---

### 3. .NET Aspire Integration

**File**: `Melodiy.AppHost/Program.cs`

#### Features:

```csharp
// MinIO with persistent storage
var minio = builder.AddMinio("minio")
    .WithDataVolume()
    .WithHttpEndpoint(port: 9000, name: "api")
    .WithHttpEndpoint(port: 9001, name: "console");

// Redis for distributed caching
var redis = builder.AddRedis("redis")
    .WithDataVolume()
    .WithRedisCommander(); // Web UI for Redis

// Your API with all dependencies
var api = builder.AddProject<Projects.Melodiy_Web>("api")
    .WithReference(minio)
    .WithReference(redis)
    .WithReference(database);
```

#### What Aspire Provides:

- **Automatic Service Discovery**: Components find each other automatically
- **Health Checks**: Monitor service health
- **OpenTelemetry**: Distributed tracing and metrics
- **Development Dashboard**: Web UI to monitor all services
- **Environment Configuration**: Automatic connection string injection

---

## Migration Guide

### Option 1: MinIO with .NET Aspire (Recommended)

#### Step 1: Install Required Packages

```bash
# In Melodiy.Web.csproj
dotnet add package Aspire.StackExchange.Redis
dotnet add package Minio
dotnet add package Microsoft.Extensions.Caching.StackExchangeRedis

# In Melodiy.Integrations.csproj
dotnet add package Minio

# Create AppHost project (if not exists)
dotnet new aspire-apphost -n Melodiy.AppHost
```

#### Step 2: Update appsettings.json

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

#### Step 3: Update Program.cs

```csharp
// Add at the top
builder.AddServiceDefaults(); // Aspire integration

// Replace AddMemoryCache with Redis
builder.AddRedisDistributedCache("redis");

// Rest of your code stays the same
// RegisterFileRepository will automatically use MinIO if configured
```

#### Step 4: Replace Old Controller

In your `Program.cs` or controller registration:
```csharp
// The new controller will automatically be discovered
// Just remove or comment out the old ContentNetworkDeliveryController
```

#### Step 5: Run with Aspire

```bash
# Navigate to AppHost
cd Melodiy.AppHost

# Run (this starts MinIO, Redis, and your API)
dotnet run
```

Access the Aspire dashboard at `http://localhost:15000` to monitor all services.

---

### Option 2: Improved Controller with Existing Local Storage

If you want to keep local storage but get the improved controller:

#### Step 1: Add Redis for Distributed Caching

```bash
dotnet add package Microsoft.Extensions.Caching.StackExchangeRedis
```

#### Step 2: Update Program.cs

```csharp
// Replace
builder.Services.AddMemoryCache();

// With
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = "localhost:6379";
});
```

#### Step 3: Run Redis

```bash
docker run -d -p 6379:6379 redis:latest
```

#### Step 4: Use Improved Controller

The `ImprovedContentNetworkDeliveryController` will work with your existing `LocalFileRepository` since it now implements `GetFileStream()`.

---

## Configuration Examples

### Development (appsettings.Development.json)

```json
{
  "Minio": {
    "Endpoint": "localhost:9000",
    "AccessKey": "melodiy",
    "SecretKey": "melodiy123",
    "UseSSL": false,
    "PublicEndpoint": "http://localhost:9000"
  },
  "ConnectionStrings": {
    "redis": "localhost:6379"
  }
}
```

### Production (appsettings.Production.json)

```json
{
  "Minio": {
    "Endpoint": "minio.yourdomain.com",
    "AccessKey": "${MINIO_ACCESS_KEY}",
    "SecretKey": "${MINIO_SECRET_KEY}",
    "UseSSL": true,
    "PublicEndpoint": "https://cdn.yourdomain.com"
  },
  "ConnectionStrings": {
    "redis": "${REDIS_CONNECTION_STRING}"
  }
}
```

### Docker Compose (Alternative to Aspire)

```yaml
version: '3.8'

services:
  minio:
    image: minio/minio:latest
    ports:
      - "9000:9000"
      - "9001:9001"
    environment:
      MINIO_ROOT_USER: melodiy
      MINIO_ROOT_PASSWORD: melodiy123
    volumes:
      - minio_data:/data
    command: server /data --console-address ":9001"

  redis:
    image: redis:latest
    ports:
      - "6379:6379"
    volumes:
      - redis_data:/data

  api:
    build: .
    ports:
      - "5000:5000"
    environment:
      Minio__Endpoint: minio:9000
      Minio__AccessKey: melodiy
      Minio__SecretKey: melodiy123
      ConnectionStrings__redis: redis:6379
    depends_on:
      - minio
      - redis

volumes:
  minio_data:
  redis_data:
```

---

## Performance Comparison

### Before (Current System)

```
File Request Flow:
1. Receive request
2. Read entire 100MB file into byte[]
3. Return byte[] to client

Memory: 100MB per request
Range Requests: Not supported
Caching: In-memory only (not distributed)
Seeking: Not possible
```

### After (Improved System)

```
File Request Flow:
1. Receive request
2. Check access (cached in Redis)
3. Check ETag (304 if cached)
4. Stream file with 80KB buffer
5. Support range requests

Memory: 80KB per request
Range Requests: Fully supported
Caching: Distributed Redis + Client-side ETags
Seeking: Works perfectly
```

**Performance Gains:**
- **1,250x less memory** per request (100MB → 80KB)
- **Instant seeking** in audio files (range requests)
- **304 responses** save bandwidth when files haven't changed
- **Distributed cache** enables horizontal scaling

---

## Testing the New System

### Test Range Requests (Audio Seeking)

```bash
# Request bytes 0-1023
curl -H "Range: bytes=0-1023" http://localhost:5000/api/cdn/tracks/test.mp3 -i

# Should return:
# HTTP/1.1 206 Partial Content
# Content-Range: bytes 0-1023/5000000
# Content-Length: 1024
```

### Test ETags (Cache Validation)

```bash
# First request
curl -i http://localhost:5000/api/cdn/images/test.jpg

# Note the ETag header:
# ETag: "A1B2C3D4..."

# Second request with ETag
curl -H 'If-None-Match: "A1B2C3D4..."' http://localhost:5000/api/cdn/images/test.jpg -i

# Should return:
# HTTP/1.1 304 Not Modified
```

### Test Content-Type

```bash
curl -i http://localhost:5000/api/cdn/tracks/test.mp3 | grep Content-Type

# Should show:
# Content-Type: audio/mpeg
```

---

## Health Checks

### API Health
```
GET http://localhost:5000/health
```

### MinIO Health
```
GET http://localhost:5000/health
# Returns status of all dependencies including MinIO
```

### Aspire Dashboard
```
http://localhost:15000
# Visual dashboard showing all services
```

---

## Troubleshooting

### MinIO Connection Issues

```csharp
// Check logs for:
_logger.LogError(ex, "Error connecting to MinIO");

// Verify MinIO is running:
docker ps | grep minio

// Check MinIO console:
http://localhost:9001
```

### Redis Connection Issues

```bash
# Test Redis connection
redis-cli ping
# Should return: PONG

# Check keys
redis-cli keys "*"
```

### File Not Streaming

```csharp
// Ensure you're using ImprovedContentNetworkDeliveryController
// Check that it returns FileStreamResult not FileContentResult

// Should see in logs:
activity?.SetTag("file.path", subPath);
```

---

## Next Steps

### Recommended Priority:

1. **Immediate**: Use `ImprovedContentNetworkDeliveryController` + Redis (keeps local storage)
2. **Short-term**: Migrate to MinIO for better Docker support
3. **Medium-term**: Set up full .NET Aspire orchestration
4. **Long-term**: Add CDN provider (CloudFlare, Fastly) in front of MinIO

### Optional Enhancements:

- **Compression**: Add Brotli/Gzip middleware
- **Rate Limiting**: Add rate limiting per user
- **Pre-signed URLs**: Generate time-limited URLs for private files
- **Image Optimization**: Add automatic image resizing/optimization
- **Video Transcoding**: Add HLS/DASH streaming for videos

---

## Architecture Comparison

### Current Architecture
```
User → API → Read File to Memory → Send Bytes
         ↓
    In-Memory Cache (single instance)
         ↓
    Local Filesystem (Docker issues)
```

### New Architecture (MinIO + Aspire)
```
User → API → Stream File (80KB buffer) → Send Stream
         ↓
    Redis Cache (distributed)
         ↓
    MinIO S3 Storage (Docker-friendly, scalable)
         ↓
    Aspire Orchestration (service discovery, monitoring)
         ↓
    OpenTelemetry (traces, metrics, logs)
```

---

## File Structure Summary

### New Files Created:
```
server/
├── Melodiy.AppHost/
│   ├── Program.cs                     # Aspire orchestration
│   ├── Melodiy.AppHost.csproj
│   └── appsettings.json
│
├── Melodiy.ServiceDefaults/
│   ├── Extensions.cs                   # Aspire service defaults
│   └── Melodiy.ServiceDefaults.csproj
│
├── Melodiy.Features/ContentNetworkDelivery/
│   └── ImprovedContentNetworkDeliveryController.cs  # New CDN controller
│
└── Melodiy.Integrations/
    └── Minio/
        ├── MinioFileRepository.cs      # MinIO storage implementation
        ├── MinioExtensions.cs          # DI extensions
        ├── MinioHealthCheck.cs         # Health check
        └── MinioSettings.cs            # Configuration
```

### Modified Files:
```
server/
├── Melodiy.Integrations/
│   ├── Common/
│   │   ├── File/IFileRepository.cs     # Added GetFileStream()
│   │   └── SourceType.cs               # Added Minio type
│   ├── Local/LocalFileRepository.cs    # Added GetFileStream()
│   ├── Supabasee/SupabaseFileRepository.cs  # Added GetFileStream()
│   └── DependencyInjection.cs          # Added MinIO support
```

---

## Summary

You now have a **production-ready CDN system** with:

✅ Proper audio/video streaming with seek support
✅ Distributed caching for horizontal scaling
✅ S3-compatible storage that works perfectly in Docker
✅ Health checks and observability
✅ .NET Aspire integration for modern cloud-native development
✅ Better performance (1,250x less memory usage)
✅ Better security (early access validation)

The new system is **backward compatible** - you can adopt it gradually without breaking existing functionality.

**Recommended Migration Path:**
1. Start with `ImprovedContentNetworkDeliveryController` + Redis
2. Add MinIO when ready
3. Set up Aspire orchestration for full benefits

Feel free to ask questions about any specific part!

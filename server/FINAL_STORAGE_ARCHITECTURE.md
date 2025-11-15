# Final Storage Architecture

## Simple, Modern Storage Strategy

**MinIO IS the local storage solution. No legacy filesystem repository.**

---

## Two Storage Options Only

### **1. MinIO (Default - Local S3-Compatible Storage)**

Self-hosted object storage with S3 API compatibility.

**Use cases:**
- Self-hosting
- On-premises deployment
- Full data control
- Development

**Benefits:**
- ✅ S3-compatible API (industry standard)
- ✅ Docker-friendly (no volume mounting issues)
- ✅ Works with .NET Aspire orchestration
- ✅ Can migrate to AWS S3 later without code changes
- ✅ Self-hosted (no cloud required)

---

### **2. Supabase (Optional - Cloud Storage)**

Managed cloud storage service.

**Use cases:**
- Cloud deployment
- Don't want to manage infrastructure
- Need global CDN
- Want managed backups

**Benefits:**
- ✅ Fully managed
- ✅ Global CDN included
- ✅ Built-in authentication
- ✅ Automatic backups

---

## Storage Selection Priority

```csharp
1. Supabase configured in appsettings.json?
   └─> Use Supabase

2. MinIO available via Aspire? (connection string auto-injected)
   └─> Use Aspire-managed MinIO

3. MinIO configured in appsettings.json?
   └─> Use manually configured MinIO

4. Nothing configured?
   └─> Use MinIO with default localhost:9000 settings
```

**MinIO is ALWAYS used unless Supabase is explicitly configured.**

---

## How It Works

### **Scenario 1: Aspire (Recommended - Zero Config)**

**Start Aspire:**
```bash
cd server/Melodiy.AppHost
dotnet run
```

**What happens:**
1. Aspire starts MinIO container automatically
2. Connection string injected: `ConnectionStrings:minio = "minio:9000"`
3. App auto-detects and connects to MinIO
4. **No appsettings.json config needed!**

**Files stored in:** MinIO buckets managed by Aspire

---

### **Scenario 2: Manual MinIO (Without Aspire)**

**Start MinIO manually:**
```bash
docker run -d -p 9000:9000 -p 9001:9001 \
  -e MINIO_ROOT_USER=melodiy \
  -e MINIO_ROOT_PASSWORD=melodiy123 \
  minio/minio server /data --console-address ":9001"
```

**Option A: Configure appsettings.json**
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

**Option B: Use defaults** (no config needed)
- App assumes MinIO at `localhost:9000`
- Uses default credentials: `melodiy / melodiy123`

**Start API:**
```bash
cd server/Melodiy.Web
dotnet run
```

**Files stored in:** MinIO buckets on localhost

---

### **Scenario 3: Cloud Storage (Supabase)**

**Configure appsettings.json:**
```json
{
  "Supabase": {
    "Url": "https://yourproject.supabase.co",
    "ServiceRole": "your-service-role-key"
  }
}
```

**Start API:**
```bash
cd server/Melodiy.Web
dotnet run
```

**Files stored in:** Supabase cloud storage

**Note:** Supabase config takes priority over MinIO

---

## Dependency Injection Flow

```csharp
// server/Melodiy.Integrations/DependencyInjection.cs

public static IServiceCollection RegisterFileRepository(services, configuration)
{
    // Priority 1: Check for Supabase
    if (Supabase configured)
        return services.AddSupabaseFileRepository(configuration);

    // Priority 2: Check for Aspire-managed MinIO
    var minioConnection = configuration.GetConnectionString("minio");
    if (minioConnection exists)
        return services.AddMinioFileRepositoryFromAspire(minioConnection);

    // Priority 3: Check for manual MinIO config
    if (Minio section in appsettings.json)
        return services.AddMinioFileRepository(configuration);

    // Priority 4: Default to MinIO with localhost:9000
    return services.AddDefaultMinioFileProvider();
}
```

**Result:** `IFileRepository` → `MinioFileRepository` (unless Supabase configured)

---

## Complete File Flow

### **Upload**

```
POST /api/files/upload
    ↓
FileService.UploadAudio(file, isPublic)
    ↓
Injected: IFileRepository (= MinioFileRepository)
    ↓
await _fileRepository.UploadFile(file, "username", StorageBucket.TrackPublic)
    ↓
MinioFileRepository.UploadFile() executes
    ↓
Connects to MinIO (via Aspire or localhost:9000)
    ↓
Uploads to bucket "tracks"
    ↓
Returns: FileResponse { Path = "username/abc123.mp3", Source = Minio }
    ↓
Database stores path and source
```

### **Download/Stream**

```
GET /api/cdn/tracks/username/abc123.mp3
    ↓
ImprovedContentNetworkDeliveryController.Get(subPath)
    ↓
Injected: IFileRepository (= MinioFileRepository)
    ↓
await _fileRepository.GetFileStream("username/abc123.mp3", StorageBucket.TrackPublic)
    ↓
MinioFileRepository.GetFileStream() executes
    ↓
Connects to MinIO
    ↓
Downloads from bucket "tracks"
    ↓
Returns stream with range request support
    ↓
User receives audio stream (can seek!)
```

**Both upload and download use the same MinIO backend automatically!**

---

## Architecture Diagram

```
┌──────────────────────────────────────────────────────────┐
│           Application Startup (Program.cs)               │
│  RegisterFileRepository(services, configuration)         │
└────────────────────┬─────────────────────────────────────┘
                     │
         ┌───────────┴────────────┐
         │                        │
    Supabase?                  MinIO
         │                        │
         YES                      NO
         │                        │
         ▼                        ▼
┌──────────────────┐   ┌──────────────────────────┐
│ SupabaseFileRepo │   │   MinioFileRepository    │
└────────┬─────────┘   └────────┬─────────────────┘
         │                      │
         │              ┌───────┴────────┐
         │              │                │
         │         Aspire?          Manual/Default?
         │              │                │
         │              ▼                ▼
         │         minio:9000      localhost:9000
         │              │                │
         ▼              └────────┬───────┘
┌──────────────────────────────────────────────────────────┐
│                    Storage Backends                      │
│                                                          │
│  ├─ Supabase Cloud (if configured)                      │
│  └─ MinIO S3 Buckets (default)                          │
│      ├─ images/                                          │
│      ├─ tracks/                                          │
│      └─ tracks-private/                                  │
└──────────────────────────────────────────────────────────┘
```

---

## Why This Design?

### **✅ Simplicity**
- Only two storage options (MinIO or Supabase)
- No legacy code to maintain
- Clear decision tree

### **✅ Modern Best Practices**
- S3-compatible by default
- Container-friendly
- Industry standard API

### **✅ Flexibility**
- Self-host with MinIO
- Or use cloud with Supabase
- Easy to switch between them

### **✅ Zero Config (with Aspire)**
- Run `dotnet run` in AppHost
- MinIO starts automatically
- Just works!

### **✅ Migration Path to Cloud**
- Start with self-hosted MinIO
- Later migrate to AWS S3 (S3-compatible!)
- No code changes needed

---

## Configuration Examples

### **Recommended: Aspire (Zero Config)**

**appsettings.json:**
```json
{
  // No storage configuration needed!
}
```

**Run:**
```bash
cd server/Melodiy.AppHost
dotnet run
```

**Result:** MinIO via Aspire, fully automatic

---

### **Manual MinIO with Config**

**appsettings.json:**
```json
{
  "Minio": {
    "Endpoint": "localhost:9000",
    "AccessKey": "your-access-key",
    "SecretKey": "your-secret-key",
    "UseSSL": false,
    "PublicEndpoint": "http://localhost:9000"
  }
}
```

---

### **Manual MinIO without Config (Uses Defaults)**

**appsettings.json:**
```json
{
  // Empty - app uses default localhost:9000
}
```

**Expects:**
- MinIO running at `localhost:9000`
- Credentials: `melodiy / melodiy123`

---

### **Cloud Storage with Supabase**

**appsettings.json:**
```json
{
  "Supabase": {
    "Url": "https://yourproject.supabase.co",
    "ServiceRole": "your-service-role-key-here"
  }
}
```

**Result:** Uses Supabase instead of MinIO

---

## Production Deployment

### **Option 1: Docker Compose with MinIO**

```yaml
version: '3.8'

services:
  minio:
    image: minio/minio:latest
    ports:
      - "9000:9000"
      - "9001:9001"
    environment:
      MINIO_ROOT_USER: ${MINIO_ACCESS_KEY}
      MINIO_ROOT_PASSWORD: ${MINIO_SECRET_KEY}
    volumes:
      - minio_data:/data
    command: server /data --console-address ":9001"

  redis:
    image: redis:7-alpine
    ports:
      - "6379:6379"

  api:
    build: .
    ports:
      - "5000:5000"
    environment:
      Minio__Endpoint: minio:9000
      Minio__AccessKey: ${MINIO_ACCESS_KEY}
      Minio__SecretKey: ${MINIO_SECRET_KEY}
    depends_on:
      - minio
      - redis

volumes:
  minio_data:
```

---

### **Option 2: Aspire Deployment**

```bash
cd server/Melodiy.AppHost
dotnet run --environment Production
```

Aspire handles all orchestration automatically!

---

### **Option 3: Cloud with Supabase**

Just configure Supabase in `appsettings.Production.json`:

```json
{
  "Supabase": {
    "Url": "${SUPABASE_URL}",
    "ServiceRole": "${SUPABASE_SERVICE_ROLE}"
  }
}
```

No infrastructure to manage!

---

## Summary

| Feature | Value |
|---------|-------|
| **Default Storage** | MinIO (S3-compatible) |
| **Cloud Option** | Supabase |
| **Configuration Required** | None (with Aspire) |
| **Filesystem Storage** | ❌ Removed (not needed) |
| **Backward Compatible** | No (by design) |

**Key Principles:**
1. **MinIO is the local storage** (not an alternative)
2. **Supabase is for cloud** (optional)
3. **No legacy filesystem repository** (clean break)
4. **Works out of the box with Aspire** (zero config)

**This is a modern, production-ready storage architecture! 🚀**

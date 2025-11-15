# Correct Storage Architecture

## Understanding the Storage Strategy

### **The User's Intent (Now Correctly Implemented)**

MinIO is NOT just an alternative to local storage - **MinIO IS the local storage solution** when self-hosting with Aspire.

---

## Storage Backend Priority

```
1. Aspire-Managed MinIO (Auto-Detected) ← DEFAULT for self-hosting
   ├─ No configuration needed
   ├─ Automatically available when running with Aspire
   └─ S3-compatible, Docker-friendly

2. Supabase (Cloud Storage)
   ├─ Requires manual configuration
   └─ For users who want managed cloud storage

3. LocalFileRepository (Legacy Fallback)
   ├─ Only used if Aspire isn't running AND Supabase not configured
   └─ Direct filesystem access (Docker issues)
```

---

## How It Works

### **Scenario 1: Running with Aspire (Recommended)**

**You start the app:**
```bash
cd server/Melodiy.AppHost
dotnet run
```

**Aspire automatically:**
1. Starts MinIO container on port 9000
2. Injects connection string: `ConnectionStrings:minio = "minio:9000"`
3. App detects connection string
4. **MinIO becomes the storage backend automatically**

**No appsettings.json configuration needed!**

```csharp
// DependencyInjection.cs auto-detects:
var aspireMinioConnection = configuration.GetConnectionString("minio");
if (!string.IsNullOrWhiteSpace(aspireMinioConnection))
{
    // ✅ Aspire is running, use MinIO
    return services.AddMinioFileRepositoryFromAspire(aspireMinioConnection);
}
```

**Files stored in:** MinIO buckets (orchestrated by Aspire)

---

### **Scenario 2: Manual MinIO Setup (Without Aspire)**

**If you run MinIO separately:**

```bash
docker run -d -p 9000:9000 minio/minio server /data
```

**Configure appsettings.json:**
```json
{
  "Minio": {
    "Endpoint": "localhost:9000",
    "AccessKey": "minioadmin",
    "SecretKey": "minioadmin"
  }
}
```

**Start your API:**
```bash
cd server/Melodiy.Web
dotnet run
```

**DI detects manual config:**
```csharp
if (configuration.GetSection(MinioSettings.SectionName).GetChildren().Any())
{
    // ✅ Manual MinIO config found
    return services.AddMinioFileRepository(configuration);
}
```

**Files stored in:** MinIO buckets (manually configured)

---

### **Scenario 3: Cloud Storage with Supabase**

**For users who want managed cloud storage:**

**Configure appsettings.json:**
```json
{
  "Supabase": {
    "Url": "https://xxx.supabase.co",
    "ServiceRole": "your-service-role-key"
  }
}
```

**DI detects Supabase config:**
```csharp
if (configuration.GetSection(SupabaseSettings.SectionName).GetChildren().Any())
{
    // ✅ Supabase configured
    return services.AddSupabaseFileRepository(configuration);
}
```

**Files stored in:** Supabase cloud storage

---

### **Scenario 4: Legacy Local Filesystem (Fallback)**

**Only used if:**
- NOT running with Aspire
- NO MinIO configuration in appsettings.json
- NO Supabase configuration

**DI falls back:**
```csharp
// No MinIO, no Supabase → use legacy filesystem
return services.AddDefaultFileProvider();
```

**Files stored in:** `/var/lib/Melodiy/` (local disk)

**⚠️ Note:** This has Docker volume mounting issues - not recommended for production.

---

## Complete Flow Diagram

```
Application Startup
    ↓
RegisterFileRepository() runs
    ↓
Check #1: Is Aspire running?
    ├─ Check: configuration.GetConnectionString("minio")
    │
    ├─ YES → Connection string exists
    │    ├─ Parse connection: "minio:9000"
    │    ├─ Create settings: { Endpoint: "minio:9000", AccessKey: "melodiy", SecretKey: "melodiy123" }
    │    ├─ Register: IFileRepository → MinioFileRepository
    │    └─ ✅ Files go to Aspire-managed MinIO
    │
    └─ NO → Continue to Check #2
        ↓
Check #2: Manual MinIO config in appsettings.json?
    ├─ Check: configuration.GetSection("Minio").GetChildren().Any()
    │
    ├─ YES → MinIO section exists
    │    ├─ Parse settings from appsettings.json
    │    ├─ Register: IFileRepository → MinioFileRepository
    │    └─ ✅ Files go to manually configured MinIO
    │
    └─ NO → Continue to Check #3
        ↓
Check #3: Supabase config?
    ├─ Check: configuration.GetSection("Supabase").GetChildren().Any()
    │
    ├─ YES → Supabase section exists
    │    ├─ Parse Supabase settings
    │    ├─ Register: IFileRepository → SupabaseFileRepository
    │    └─ ✅ Files go to Supabase cloud
    │
    └─ NO → Continue to Fallback
        ↓
Fallback: LocalFileRepository
    ├─ Register: IFileRepository → LocalFileRepository
    └─ ⚠️ Files go to local filesystem (not recommended)
```

---

## File Upload & Download Flow (Aspire Mode)

### **Upload a File**

```
User uploads file via POST /api/files/upload
    ↓
FileController → FileService.UploadAudio()
    ↓
FileService has IFileRepository injected
    ↓
What's injected? MinioFileRepository (from Aspire auto-detection)
    ↓
await _fileRepository.UploadFile(file, "username", StorageBucket.TrackPublic)
    ↓
MinioFileRepository.UploadFile() executes
    ↓
Connects to MinIO at "minio:9000" (Aspire service discovery)
    ↓
Uploads file to bucket "tracks"
    ↓
Returns: FileResponse { Path = "username/abc123.mp3", Source = Minio }
    ↓
Database stores: Track { Path = "username/abc123.mp3", Source = Minio }
```

### **Download/Stream a File**

```
User plays track: GET /api/cdn/tracks/username/abc123.mp3
    ↓
ImprovedContentNetworkDeliveryController.Get()
    ↓
Controller has IFileRepository injected
    ↓
What's injected? MinioFileRepository (same as upload)
    ↓
await _fileRepository.GetFileStream("username/abc123.mp3", StorageBucket.TrackPublic)
    ↓
MinioFileRepository.GetFileStream() executes
    ↓
Connects to MinIO at "minio:9000"
    ↓
Downloads file from bucket "tracks"
    ↓
Returns stream to user with range request support
```

**Both upload and download use MinIO automatically when running with Aspire!**

---

## Why This Architecture?

### **MinIO as Default Local Storage**

✅ **No Configuration Required**
- Aspire auto-starts MinIO
- Connection string auto-injected
- Works out of the box

✅ **Docker-Friendly**
- No volume mounting issues
- Clean container orchestration
- Easy to scale

✅ **S3-Compatible**
- Industry standard API
- Can migrate to AWS S3 later
- Many tools support S3

✅ **Self-Hosted**
- No cloud vendor required
- Full data control
- Run on your own hardware

### **LocalFileRepository as Fallback Only**

⚠️ **Why it's not recommended:**
- Docker volume mounting complexity
- Doesn't scale to multiple servers
- No S3 API compatibility
- Manual path configuration needed

**Use case:** Quick testing without Aspire/Docker

---

## Configuration Examples

### **Recommended: Aspire (No Config Needed)**

**appsettings.json:**
```json
{
  // No MinIO section needed!
  // No Supabase section needed!
  // Aspire handles everything
}
```

**How to run:**
```bash
cd server/Melodiy.AppHost
dotnet run
# MinIO automatically available via Aspire
```

---

### **Alternative: Cloud Storage with Supabase**

**appsettings.json:**
```json
{
  "Supabase": {
    "Url": "https://yourproject.supabase.co",
    "ServiceRole": "your-service-role-key-here"
  }
}
```

**How to run:**
```bash
cd server/Melodiy.Web
dotnet run
# Uses Supabase, no MinIO needed
```

---

### **Legacy: Manual MinIO Setup**

**appsettings.json:**
```json
{
  "Minio": {
    "Endpoint": "localhost:9000",
    "AccessKey": "minioadmin",
    "SecretKey": "minioadmin",
    "UseSSL": false,
    "PublicEndpoint": "http://localhost:9000"
  }
}
```

**Start MinIO first:**
```bash
docker run -d -p 9000:9000 -p 9001:9001 \
  -e MINIO_ROOT_USER=minioadmin \
  -e MINIO_ROOT_PASSWORD=minioadmin \
  minio/minio server /data --console-address ":9001"
```

**Then run API:**
```bash
cd server/Melodiy.Web
dotnet run
```

---

### **Fallback: Local Filesystem (Not Recommended)**

**appsettings.json:**
```json
{
  // Completely empty - no configs
}
```

**How to run:**
```bash
cd server/Melodiy.Web
dotnet run
# Uses local filesystem at /var/lib/Melodiy/
```

---

## Key Insight

**The original confusion:**
> "Does LocalFileRepository need to upload to MinIO?"

**The correct understanding:**
> "MinIO IS the local storage when self-hosting with Aspire. LocalFileRepository is only a legacy fallback."

**Architecture principle:**
- **MinIO = Modern local storage** (S3-compatible, Docker-friendly)
- **LocalFileRepository = Legacy filesystem** (simple but limited)
- **Supabase = Cloud option** (managed service)

**When you run with Aspire:**
- MinIO container starts automatically
- No configuration needed
- All files go to MinIO by default
- LocalFileRepository never used

**This is the CORRECT way to self-host!**

---

## Summary Table

| Scenario | Storage Backend | Configuration Needed | Files Stored In |
|----------|----------------|---------------------|-----------------|
| **Aspire (Recommended)** | MinIO | None (auto-detected) | MinIO buckets via Aspire |
| **Manual MinIO** | MinIO | appsettings.json | MinIO buckets (self-managed) |
| **Cloud Storage** | Supabase | appsettings.json | Supabase cloud |
| **Legacy Fallback** | LocalFileRepository | None | Local filesystem |

**Default behavior with Aspire: MinIO is your local storage! 🎯**

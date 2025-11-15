# Aspire Implementation Guide (Option 3)

Complete step-by-step guide to implement the full Aspire-orchestrated CDN system.

---

## Prerequisites

- .NET 8 SDK installed
- Docker Desktop running
- Visual Studio 2022, Rider, or VS Code

---

## Step 1: Install .NET Aspire Workload (5 minutes)

```bash
# Update workloads
dotnet workload update

# Install Aspire
dotnet workload install aspire

# Verify installation
dotnet workload list
# Should show: aspire  9.1.0+...
```

---

## Step 2: Add NuGet Packages (5 minutes)

### A. Add packages to Melodiy.Web

```bash
cd server/Melodiy.Web

# Aspire service defaults
dotnet add reference ../Melodiy.ServiceDefaults/Melodiy.ServiceDefaults.csproj

# Redis distributed cache
dotnet add package Aspire.StackExchange.Redis

# Health checks
dotnet add package AspNetCore.HealthChecks.UI.Client
```

### B. Add packages to Melodiy.Integrations

```bash
cd ../Melodiy.Integrations

# MinIO client
dotnet add package Minio
```

### C. Verify Melodiy.AppHost packages

The AppHost project should already have these (from the files I created):
- `Aspire.Hosting.AppHost`
- `Aspire.Hosting.PostgreSQL`
- `Aspire.Hosting.Redis`

---

## Step 3: Update Melodiy.Web/Program.cs (10 minutes)

Replace your current `Program.cs` with this:

```csharp
using Melodiy.Features;
using Melodiy.Infrastructure.Extensions;
using Melodiy.Integrations;
using Melodiy.Web.Common.Middleware;
using Microsoft.Net.Http.Headers;

var builder = WebApplication.CreateBuilder(args);

// ⭐ NEW: Add Aspire service defaults
builder.AddServiceDefaults();

const string myAllowSpecificOrigins = "_myAllowSpecificOrigins";

// Add services to the container.
builder.Services.AddControllers();
var allowedHosts = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddPolicy(name: myAllowSpecificOrigins, policy =>
    {
        policy
            .WithOrigins(allowedHosts)
            .WithHeaders(HeaderNames.ContentType, "Access-Control-Allow-Headers")
            .AllowCredentials()
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblies(AppDomain.CurrentDomain.GetAssemblies()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHttpContextAccessor();

// ⭐ CHANGED: Replace AddMemoryCache with Aspire Redis
builder.AddRedisDistributedCache("redis");

// Custom Services
builder.Services
    .RegisterFileRepository(builder.Configuration)
    .RegisterSearchProvider(builder.Configuration)
    .RegisterStreamProvider(builder.Configuration)
    .AddFeatures()
    .AddMelodiyContext(builder.Configuration)
    .AddUserModule()
    .AddAuthenticationModule(builder.Configuration)
    .AddPlaylistModule()
    .AddArtistModule()
    .AddAlbumModule()
    .AddTrackModule()
    .AddSearchModule()
    .AddPlayerModule();

var app = builder.Build();

app.UseCors(myAllowSpecificOrigins);
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

if (!app.Environment.IsDevelopment())
{
    app.MapFallbackToFile("/index.html");
}

// Custom App Initialisations
app.UseMiddleware<ErrorHandlingMiddleware>();
app.RegisterMigrations();
app.InitialiseFileRepository();
app.UseStaticFiles();
app.UseMiddleware<FirstTimeSetupMiddleware>();

// ⭐ NEW: Map Aspire health check endpoints
app.MapDefaultEndpoints();

app.Run();
```

**Key Changes:**
1. Added `builder.AddServiceDefaults()` at the top
2. Replaced `builder.Services.AddMemoryCache()` with `builder.AddRedisDistributedCache("redis")`
3. Added `app.MapDefaultEndpoints()` before `app.Run()`

---

## Step 4: Update Melodiy.AppHost/Program.cs (Already Done!)

The file I created should already have this, but verify it looks like:

```csharp
var builder = DistributedApplication.CreateBuilder(args);

// Add MinIO for object storage (S3-compatible)
var minio = builder.AddMinio("minio")
    .WithDataVolume()
    .WithImage("minio/minio", "latest")
    .WithEnvironment("MINIO_ROOT_USER", "melodiy")
    .WithEnvironment("MINIO_ROOT_PASSWORD", "melodiy123")
    .WithHttpEndpoint(port: 9000, name: "api")
    .WithHttpEndpoint(port: 9001, name: "console");

// Add Redis for distributed caching
var redis = builder.AddRedis("redis")
    .WithDataVolume()
    .WithRedisCommander();

// Add PostgreSQL (if you need it for your database)
var postgres = builder.AddPostgres("postgres")
    .WithDataVolume()
    .WithPgAdmin();

var database = postgres.AddDatabase("melodiy");

// Add the main API project with all dependencies
var api = builder.AddProject<Projects.Melodiy_Web>("api")
    .WithReference(minio)
    .WithReference(redis)
    .WithReference(database)
    .WithEnvironment("ASPNETCORE_URLS", "http://+:5000")
    .WithHttpEndpoint(port: 5000);

builder.Build().Run();
```

---

## Step 5: Update appsettings.json (5 minutes)

Add MinIO configuration to `server/Melodiy.Web/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=melodiy;Username=postgres;Password=postgres"
  },
  "Minio": {
    "Endpoint": "localhost:9000",
    "AccessKey": "melodiy",
    "SecretKey": "melodiy123",
    "UseSSL": false,
    "PublicEndpoint": "http://localhost:9000"
  },
  "Authentication": {
    "Secret": "your-secret-key-here-should-be-very-long-and-secure",
    "ExpiryMinutesJwt": 15,
    "ExpiryDaysRefresh": 7,
    "Issuer": "Melodiy",
    "Audience": "Melodiy"
  },
  "Spotify": {
    "ClientId": "",
    "ClientSecret": ""
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "Profile": {},
  "AllowedOrigins": [ "http://localhost:4200", "https://melodiy.net" ]
}
```

---

## Step 6: Update ContentNetworkDeliveryController (5 minutes)

You need to replace the old controller with the new one. The easiest way:

### Option A: Rename old controller (recommended for gradual migration)

```bash
cd server/Melodiy.Features/ContentNetworkDelivery
mv ContentNetworkDeliveryController.cs ContentNetworkDeliveryController.cs.old
mv ImprovedContentNetworkDeliveryController.cs ContentNetworkDeliveryController.cs
```

Then update the class name in the file from `ImprovedContentNetworkDeliveryController` to `ContentNetworkDeliveryController`.

### Option B: Just use the new controller name

Keep both files, and ASP.NET will discover the new one. The new one has a different name so they won't conflict.

---

## Step 7: First Run! (5 minutes)

### Start Docker Desktop
Make sure Docker is running first!

### Run Aspire AppHost

```bash
cd server/Melodiy.AppHost
dotnet run
```

You should see:
```
Building...
info: Aspire.Hosting.DistributedApplication[0]
      Aspire version: 9.1.0+...
info: Aspire.Hosting.DistributedApplication[0]
      Distributed application starting.
info: Aspire.Hosting.DistributedApplication[0]
      Dashboard URL: http://localhost:15000
```

### Open Aspire Dashboard

Navigate to: **http://localhost:15000**

You should see:
- **Resources** tab showing:
  - ✅ minio (running)
  - ✅ redis (running)
  - ✅ postgres (running)
  - ✅ api (running)

---

## Step 8: Verify Everything Works (10 minutes)

### A. Check MinIO Console

1. Open http://localhost:9001
2. Login with:
   - Username: `melodiy`
   - Password: `melodiy123`
3. You should see 3 buckets created:
   - `images`
   - `tracks`
   - `tracks-private`

### B. Check API Health

```bash
curl http://localhost:5000/health
# Should return: Healthy
```

### C. Check CDN Endpoint

```bash
curl -I http://localhost:5000/api/cdn/health
# Should return: HTTP/1.1 200 OK
```

### D. Test File Upload (if you have a test file)

Use your existing upload functionality - files should now go to MinIO!

---

## Step 9: View Observability in Action (5 minutes)

### A. Generate Some Traffic

```bash
# Make a few requests
curl http://localhost:5000/health
curl http://localhost:5000/api/cdn/health
# Try uploading a file through your UI
```

### B. View Traces in Dashboard

1. Open Aspire Dashboard: http://localhost:15000
2. Click **Traces** tab
3. You should see distributed traces showing:
   ```
   GET /api/cdn/tracks/test.mp3
     ├─ Redis.Get (cache lookup)
     ├─ MinIO.GetObject (file download)
     └─ HTTP Response
   ```

### C. View Logs

1. Click **Console Logs** tab
2. Filter by service: `api`
3. See structured logs with trace IDs

### D. View Metrics

1. Click **Metrics** tab
2. See:
   - Request rates
   - Response times
   - Error rates
   - Cache hit ratios

---

## Step 10: Migrate Existing Files to MinIO (Optional)

If you have existing files in local storage:

```bash
# Install MinIO CLI
brew install minio/stable/mc  # macOS
# OR
wget https://dl.min.io/client/mc/release/linux-amd64/mc
chmod +x mc

# Configure MinIO client
mc alias set local http://localhost:9000 melodiy melodiy123

# Upload existing files
mc cp --recursive /path/to/your/Melodiy/images/ local/images/
mc cp --recursive /path/to/your/Melodiy/tracks/ local/tracks/
mc cp --recursive /path/to/your/Melodiy/tracks-private/ local/tracks-private/
```

---

## Troubleshooting

### Issue: "Docker is not running"
```bash
# Start Docker Desktop
# Wait for it to fully start
# Then run: dotnet run
```

### Issue: "Port 9000 already in use"
```bash
# Find what's using the port
lsof -i :9000  # macOS/Linux
netstat -ano | findstr :9000  # Windows

# Kill the process or change the port in AppHost/Program.cs
```

### Issue: "Cannot connect to MinIO"
```bash
# Check if MinIO container is running
docker ps | grep minio

# Check logs
docker logs <container-id>

# Restart Aspire
# Ctrl+C to stop
# dotnet run to start again
```

### Issue: "Redis connection failed"
```bash
# Check Redis is running
docker ps | grep redis

# Test Redis connection
docker exec -it <redis-container-id> redis-cli ping
# Should return: PONG
```

### Issue: "Build errors about missing packages"
```bash
# Restore all packages
cd server
dotnet restore

# If still issues, clean and rebuild
dotnet clean
dotnet build
```

---

## Development Workflow

### Daily Development

1. **Start Aspire** (starts everything):
   ```bash
   cd server/Melodiy.AppHost
   dotnet run
   ```

2. **Open Dashboard**: http://localhost:15000

3. **Code changes**:
   - Aspire watches for changes
   - API auto-restarts on code changes
   - No need to restart MinIO/Redis

4. **Stop everything**:
   - Press `Ctrl+C` in terminal
   - All containers stop automatically

### Debugging

**Visual Studio:**
1. Set `Melodiy.AppHost` as startup project
2. Press F5
3. Breakpoints work in API code
4. Can see all services in Aspire dashboard

**Rider:**
1. Right-click `Melodiy.AppHost` → "Run"
2. Debugger attaches automatically
3. Dashboard opens automatically

**VS Code:**
1. Run `dotnet run` in AppHost
2. Attach debugger to API process
3. Open dashboard manually

---

## Next Steps

### Immediate:
- ✅ Run the system and explore the dashboard
- ✅ Upload a test file
- ✅ Check that it appears in MinIO console
- ✅ Test the CDN endpoint with range requests

### Short-term:
- Set up monitoring (Prometheus + Grafana)
- Configure production environment
- Set up CI/CD pipeline
- Load testing

### Long-term:
- Add CDN (CloudFlare) in front of MinIO
- Set up clustering for high availability
- Implement image optimization
- Add video transcoding

---

## Production Deployment

### Option 1: Docker Compose (Simplest)

Generate docker-compose from Aspire:
```bash
cd server/Melodiy.AppHost
dotnet run --publisher manifest --output-path ../docker-compose
```

This creates production-ready docker-compose.yml!

### Option 2: Kubernetes

```bash
# Install aspirate
dotnet tool install -g aspirate

# Generate K8s manifests
cd server/Melodiy.AppHost
aspirate generate

# Deploy
kubectl apply -f ./aspirate-output/
```

### Option 3: Azure Container Apps

```bash
# Install Azure Developer CLI
winget install microsoft.azd

# Initialize
azd init

# Deploy
azd up
```

---

## Configuration for Different Environments

### Development (appsettings.Development.json)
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

### Staging (appsettings.Staging.json)
```json
{
  "Minio": {
    "Endpoint": "minio.staging.yourdomain.com",
    "AccessKey": "${MINIO_ACCESS_KEY}",
    "SecretKey": "${MINIO_SECRET_KEY}",
    "UseSSL": true,
    "PublicEndpoint": "https://cdn-staging.yourdomain.com"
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
  }
}
```

---

## Summary

You now have:
- ✅ Full Aspire orchestration
- ✅ MinIO for S3-compatible storage
- ✅ Redis for distributed caching
- ✅ PostgreSQL for database
- ✅ Beautiful dashboard at localhost:15000
- ✅ Distributed tracing with OpenTelemetry
- ✅ Health checks for all services
- ✅ One command to start everything

**Everything is self-hosted and under your control!**

Run `dotnet run` from `Melodiy.AppHost` and you're ready to go! 🚀

# .NET Aspire Quick Start Guide

## What is .NET Aspire?

.NET Aspire is Microsoft's opinionated stack for building **cloud-native applications**. It provides:

- 🚀 **Orchestration** - Manage multiple services (MinIO, Redis, DB, API) from one place
- 📊 **Dashboard** - Visual monitoring of all services
- 🔍 **Observability** - Built-in OpenTelemetry for traces, metrics, logs
- 🔌 **Service Discovery** - Services automatically find each other
- 🏥 **Health Checks** - Monitor service health
- 🛠️ **Development Tools** - Fast inner loop development

---

## Quick Setup (5 Minutes)

### 1. Install .NET Aspire Workload

```bash
dotnet workload update
dotnet workload install aspire
```

### 2. Install Required NuGet Packages

```bash
# In Melodiy.Web project
cd server/Melodiy.Web
dotnet add package Aspire.StackExchange.Redis
dotnet add package Minio

# In Melodiy.Integrations project
cd ../Melodiy.Integrations
dotnet add package Minio

# Add reference to ServiceDefaults
cd ../Melodiy.Web
dotnet add reference ../Melodiy.ServiceDefaults/Melodiy.ServiceDefaults.csproj
```

### 3. Update Melodiy.Web/Program.cs

Add at the very top, after `var builder = WebApplication.CreateBuilder(args);`:

```csharp
// Add .NET Aspire service defaults
builder.AddServiceDefaults();

// Add Redis distributed cache (replaces AddMemoryCache)
builder.AddRedisDistributedCache("redis");
```

Add at the bottom, after `app.Use*` calls and before `app.Run()`:

```csharp
// Map Aspire health check endpoints
app.MapDefaultEndpoints();
```

Full example:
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

builder.Services.AddControllers();
var allowedHosts = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? [];

builder.Services.AddCors(options => { /* ... existing CORS setup ... */ });

builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblies(AppDomain.CurrentDomain.GetAssemblies()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHttpContextAccessor();

// ⭐ CHANGED: Replace AddMemoryCache with Redis
builder.AddRedisDistributedCache("redis");

// Custom Services (existing code)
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

// Custom App Initialisations (existing code)
app.UseMiddleware<ErrorHandlingMiddleware>();
app.RegisterMigrations();
app.InitialiseFileRepository();
app.UseStaticFiles();
app.UseMiddleware<FirstTimeSetupMiddleware>();

// ⭐ NEW: Map Aspire health check endpoints
app.MapDefaultEndpoints();

app.Run();
```

### 4. Update appsettings.json

Add MinIO configuration:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "your-connection-string"
  },
  "Minio": {
    "Endpoint": "localhost:9000",
    "AccessKey": "melodiy",
    "SecretKey": "melodiy123",
    "UseSSL": false,
    "PublicEndpoint": "http://localhost:9000"
  },
  "Authentication": {
    /* ... existing config ... */
  }
}
```

### 5. Run with Aspire!

```bash
cd server/Melodiy.AppHost
dotnet run
```

This will:
1. Start MinIO on ports 9000 (API) and 9001 (Console)
2. Start Redis on port 6379
3. Start PostgreSQL on port 5432 (if you use it)
4. Start your API on port 5000
5. Start Aspire Dashboard on port 15000

---

## Access Points

After running `dotnet run` in AppHost:

| Service | URL | Purpose |
|---------|-----|---------|
| **Aspire Dashboard** | http://localhost:15000 | Monitor all services, traces, logs |
| **Your API** | http://localhost:5000 | Your Melodiy API |
| **MinIO Console** | http://localhost:9001 | Browse files, manage buckets |
| **Redis Commander** | http://localhost:8081 | Browse Redis cache |
| **PgAdmin** | http://localhost:5050 | Manage PostgreSQL |

---

## What Aspire Dashboard Shows

### Console Logs
View logs from all services in one place with filtering and search.

### Traces
See distributed traces across services:
```
CDN.GetFile (125ms)
  ├─ Redis.Get (5ms) - Cache lookup
  ├─ MinIO.GetObject (110ms) - File download
  └─ Response (10ms) - Send to client
```

### Metrics
- Request rates
- Error rates
- Response times
- Memory usage
- Custom metrics

### Structured Logs
```json
{
  "timestamp": "2025-01-15T10:30:00Z",
  "level": "Information",
  "service": "api",
  "message": "Uploaded file to MinIO",
  "bucket": "tracks",
  "path": "audio/xyz.mp3",
  "traceId": "abc123"
}
```

---

## Development Workflow

### Start Everything
```bash
cd server/Melodiy.AppHost
dotnet run
```

### Stop Everything
Press `Ctrl+C` in the terminal

### Debug API
Set `Melodiy.AppHost` as your startup project in Visual Studio/Rider, then F5 to debug.

### View Logs
Open http://localhost:15000 and click on "Console Logs"

### Clear Redis Cache
```bash
# Connect to Redis
docker exec -it aspire-redis-1 redis-cli

# Clear all keys
FLUSHALL
```

### Browse MinIO Files
1. Open http://localhost:9001
2. Login with `melodiy` / `melodiy123`
3. Browse buckets and files

---

## Production Deployment

### Option 1: Docker Compose (Simplest)

Create `docker-compose.yml`:

```yaml
version: '3.8'

services:
  minio:
    image: minio/minio:latest
    restart: always
    ports:
      - "9000:9000"
      - "9001:9001"
    environment:
      MINIO_ROOT_USER: ${MINIO_ROOT_USER}
      MINIO_ROOT_PASSWORD: ${MINIO_ROOT_PASSWORD}
    volumes:
      - minio_data:/data
    command: server /data --console-address ":9001"
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:9000/minio/health/live"]
      interval: 30s
      timeout: 10s
      retries: 3

  redis:
    image: redis:7-alpine
    restart: always
    ports:
      - "6379:6379"
    volumes:
      - redis_data:/data
    healthcheck:
      test: ["CMD", "redis-cli", "ping"]
      interval: 30s
      timeout: 10s
      retries: 3

  postgres:
    image: postgres:16-alpine
    restart: always
    environment:
      POSTGRES_USER: ${POSTGRES_USER}
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
      POSTGRES_DB: melodiy
    volumes:
      - postgres_data:/var/lib/postgresql/data
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U ${POSTGRES_USER}"]
      interval: 30s
      timeout: 10s
      retries: 3

  api:
    build:
      context: .
      dockerfile: Dockerfile
    restart: always
    ports:
      - "5000:5000"
    environment:
      ASPNETCORE_ENVIRONMENT: Production
      ASPNETCORE_URLS: http://+:5000
      ConnectionStrings__DefaultConnection: ${CONNECTION_STRING}
      ConnectionStrings__redis: redis:6379
      Minio__Endpoint: minio:9000
      Minio__AccessKey: ${MINIO_ROOT_USER}
      Minio__SecretKey: ${MINIO_ROOT_PASSWORD}
      Minio__UseSSL: "false"
      Minio__PublicEndpoint: https://cdn.yourdomain.com
    depends_on:
      minio:
        condition: service_healthy
      redis:
        condition: service_healthy
      postgres:
        condition: service_healthy

volumes:
  minio_data:
  redis_data:
  postgres_data:
```

Create `.env`:
```env
MINIO_ROOT_USER=your-access-key
MINIO_ROOT_PASSWORD=your-secret-key
POSTGRES_USER=postgres
POSTGRES_PASSWORD=your-db-password
CONNECTION_STRING=Host=postgres;Database=melodiy;Username=postgres;Password=your-db-password
```

Deploy:
```bash
docker-compose up -d
```

### Option 2: Kubernetes with Aspire

Aspire can generate Kubernetes manifests:

```bash
# Install Aspire manifest generation tool
dotnet tool install -g aspirate

# Generate manifests
cd server/Melodiy.AppHost
aspirate generate

# Apply to cluster
kubectl apply -f ./aspirate-output/
```

### Option 3: Azure Container Apps

Aspire has first-class support for Azure:

```bash
# Install Azure Developer CLI
winget install microsoft.azd

# Initialize
azd init

# Deploy to Azure
azd up
```

This will automatically:
- Create Azure Container Apps for each service
- Set up Azure Cache for Redis
- Configure networking and service discovery
- Set up monitoring with Application Insights

---

## Monitoring in Production

### OpenTelemetry Collector

Add to `docker-compose.yml`:

```yaml
  otel-collector:
    image: otel/opentelemetry-collector-contrib:latest
    command: ["--config=/etc/otel-collector-config.yaml"]
    volumes:
      - ./otel-collector-config.yaml:/etc/otel-collector-config.yaml
    ports:
      - "4317:4317"   # OTLP gRPC
      - "4318:4318"   # OTLP HTTP
```

Update API environment variables:
```yaml
  api:
    environment:
      OTEL_EXPORTER_OTLP_ENDPOINT: http://otel-collector:4317
```

### Prometheus + Grafana

```yaml
  prometheus:
    image: prom/prometheus:latest
    volumes:
      - ./prometheus.yml:/etc/prometheus/prometheus.yml
    ports:
      - "9090:9090"

  grafana:
    image: grafana/grafana:latest
    ports:
      - "3000:3000"
    volumes:
      - grafana_data:/var/lib/grafana
```

---

## Cost Comparison

### Current Setup (Local Files)
- Storage: Local disk (free but limited)
- Scaling: Vertical only
- Monitoring: None
- CDN: None
- **Total: $0/month but limited**

### MinIO + Redis (Self-Hosted)
- Storage: $10-50/month (DigitalOcean Spaces, S3-compatible)
- Redis: $15/month (managed Redis) or $5/month (self-hosted)
- Monitoring: Free (self-hosted) or $20/month (Datadog/New Relic)
- CDN: $0-20/month (CloudFlare free tier or paid)
- **Total: $30-100/month with production features**

### Full Cloud (Supabase + Azure)
- Supabase Storage: $25/month
- Azure Redis: $30/month
- Azure App Insights: $15/month
- Azure CDN: $20/month
- **Total: $90/month fully managed**

---

## Troubleshooting

### "Aspire dashboard not opening"

Check that port 15000 is not in use:
```bash
netstat -ano | findstr 15000
```

### "MinIO connection refused"

Check if MinIO container is running:
```bash
docker ps | grep minio
```

Check MinIO logs:
```bash
docker logs <container-id>
```

### "Redis connection timeout"

Verify Redis is running:
```bash
redis-cli ping
# Should return: PONG
```

### "Services can't find each other"

In Aspire, services use service discovery. Verify in dashboard that all services show as "Running".

---

## Performance Tips

### 1. Enable Redis Persistence

Add to `docker-compose.yml`:
```yaml
  redis:
    command: redis-server --appendonly yes
```

### 2. Configure MinIO for Performance

Add to MinIO environment:
```yaml
  minio:
    environment:
      MINIO_API_REQUESTS_MAX: 1000
      MINIO_API_REQUESTS_DEADLINE: 10s
```

### 3. Use CDN for Public Files

Put CloudFlare in front of MinIO:
```
User → CloudFlare CDN → MinIO
```

This caches files at edge locations worldwide.

### 4. Enable Compression

Add to your API:
```csharp
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
});
```

---

## Next Steps

1. ✅ Run with Aspire locally
2. ✅ Test file uploads to MinIO
3. ✅ Verify caching works with Redis
4. ✅ Check Aspire dashboard for traces
5. ⬜ Set up Docker Compose for production
6. ⬜ Configure CDN (CloudFlare/Fastly)
7. ⬜ Set up monitoring (Prometheus + Grafana)
8. ⬜ Load testing with k6 or Apache Bench

---

## Resources

- [.NET Aspire Documentation](https://learn.microsoft.com/en-us/dotnet/aspire/)
- [MinIO Documentation](https://min.io/docs/minio/linux/index.html)
- [Redis Documentation](https://redis.io/docs/)
- [OpenTelemetry .NET](https://opentelemetry.io/docs/instrumentation/net/)

---

## Summary

.NET Aspire provides a **modern development experience** with:

- 🚀 One command to start everything (`dotnet run`)
- 📊 Beautiful dashboard for monitoring
- 🔍 Distributed tracing out of the box
- 🏥 Health checks for all services
- 🐳 Docker-friendly from day one

It's the **recommended way** to build cloud-native apps with .NET 8+!

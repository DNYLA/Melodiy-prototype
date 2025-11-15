# Self-Hosted Deployment Options

## Important: Everything Can Be 100% Self-Hosted

All options support **complete self-hosting** with no external cloud dependencies. You control where everything runs.

---

## Option 1: Improved Controller + Local Files + Redis

### What Runs Where:
```
YOUR SERVER (all self-hosted):
├── Your API (serves files from local disk)
├── Redis (Docker container for caching)
└── PostgreSQL (your existing database)
```

### Storage Location:
- Files: `/var/lib/Melodiy/` on your server
- Database: Your existing PostgreSQL
- Cache: Redis on your server

### Pros:
- ✅ Simplest migration
- ✅ No new storage system
- ✅ Immediate streaming improvements
- ✅ Redis adds distributed caching

### Cons:
- ⚠️ Docker volume mounting still tricky
- ⚠️ Files tied to one server
- ⚠️ No S3 API compatibility

### Setup Time: 30 minutes

### When to Use:
- You want quick improvements
- You have one server
- You're okay with local filesystem

---

## Option 2: MinIO + Redis (Manual Docker Setup)

### What Runs Where:
```
YOUR SERVER (all self-hosted):
├── MinIO (Docker container, S3-compatible storage)
├── Redis (Docker container for caching)
├── PostgreSQL (Docker container for database)
└── Your API (Docker container)
```

### Storage Location:
- Files: MinIO volumes on your server (`/var/lib/minio/`)
- Database: PostgreSQL on your server
- Cache: Redis on your server

### Pros:
- ✅ S3-compatible API (industry standard)
- ✅ Easy Docker volume management
- ✅ Can migrate to AWS S3 later without code changes
- ✅ Better for multi-server setups
- ✅ MinIO has built-in web console

### Cons:
- ⚠️ Manual Docker Compose configuration
- ⚠️ Manual service management
- ⚠️ Basic logging only

### Setup Time: 1-2 hours

### When to Use:
- You want better architecture
- You plan to scale to multiple servers
- You want S3 compatibility
- You're comfortable with Docker Compose

### Self-Hosted Setup:

**docker-compose.yml**:
```yaml
version: '3.8'

services:
  # All running on YOUR server
  minio:
    image: minio/minio:latest
    ports:
      - "9000:9000"
      - "9001:9001"
    volumes:
      - ./data/minio:/data  # Stored on YOUR disk
    environment:
      MINIO_ROOT_USER: admin
      MINIO_ROOT_PASSWORD: yourpassword
    command: server /data --console-address ":9001"

  redis:
    image: redis:7-alpine
    ports:
      - "6379:6379"
    volumes:
      - ./data/redis:/data  # Stored on YOUR disk

  postgres:
    image: postgres:16-alpine
    volumes:
      - ./data/postgres:/var/lib/postgresql/data  # Stored on YOUR disk
    environment:
      POSTGRES_PASSWORD: yourpassword

  api:
    build: .
    ports:
      - "5000:5000"
    depends_on:
      - minio
      - redis
      - postgres
```

**Everything in `./data/` folder on your server!**

---

## Option 3: Aspire Orchestration (Better DevEx, Still Self-Hosted)

### What Runs Where:
```
YOUR SERVER (all self-hosted):
├── MinIO (managed by Aspire, still Docker)
├── Redis (managed by Aspire, still Docker)
├── PostgreSQL (managed by Aspire, still Docker)
├── Your API (managed by Aspire)
└── Aspire Dashboard (web UI at localhost:15000)
```

### Storage Location:
**SAME AS OPTION 2** - everything on your server:
- Files: MinIO volumes on your server
- Database: PostgreSQL on your server
- Cache: Redis on your server

### Pros:
- ✅ **Same infrastructure as Option 2**
- ✅ ONE command to start everything
- ✅ Beautiful monitoring dashboard
- ✅ Automatic service discovery
- ✅ Built-in observability (traces, metrics, logs)
- ✅ Automatic health checks
- ✅ Better development experience

### Cons:
- ⚠️ Requires .NET Aspire workload
- ⚠️ Learning curve for Aspire concepts

### Setup Time: Half day (includes learning)

### When to Use:
- You want the best developer experience
- You plan to scale/grow the application
- You want professional observability
- You're building for the long term

### Self-Hosted Setup:

**Development** (your laptop):
```bash
cd Melodiy.AppHost
dotnet run
# Everything runs locally in Docker
# Dashboard at http://localhost:15000
```

**Production** (your server):

**Option A: Keep using Docker Compose** (Aspire can generate it):
```bash
# Aspire generates docker-compose.yml for you
dotnet run --project Melodiy.AppHost -- --publisher manifest
# Deploy generated docker-compose.yml to your server
```

**Option B: Use Aspire in production**:
```bash
# On your server
cd Melodiy.AppHost
dotnet run --environment Production
# Everything still runs on your server, just managed by Aspire
```

**ALL DATA STAYS ON YOUR SERVER** - Aspire just manages the services!

---

## Comparison Table

| Feature | Option 1 | Option 2 | Option 3 |
|---------|----------|----------|----------|
| **Storage Location** | Your disk | Your disk | Your disk |
| **Database Location** | Your server | Your server | Your server |
| **Cache Location** | Your server | Your server | Your server |
| **External Dependencies** | None | None | None |
| **Cloud Required** | No | No | No |
| **Can Run Offline** | Yes | Yes | Yes |
| **Service Management** | Manual | Docker Compose | Aspire |
| **Monitoring Dashboard** | No | No | Yes |
| **OpenTelemetry** | No | No | Yes |
| **Service Discovery** | No | No | Yes |
| **Setup Complexity** | Low | Medium | Medium |
| **Long-term Maintainability** | Medium | Good | Excellent |

---

## Self-Hosting Scenarios

### Scenario 1: Raspberry Pi at Home
**Any option works!**
```bash
# Install Docker
curl -fsSL https://get.docker.com | sh

# Option 2 or 3
docker-compose up -d
# or
dotnet run
```

### Scenario 2: DigitalOcean VPS ($6/month)
**Any option works!**
```bash
# SSH into your VPS
ssh user@your-vps-ip

# Clone your repo
git clone https://github.com/DNYLA/Melodiy
cd Melodiy

# Run with Docker Compose (Option 2)
docker-compose up -d

# OR run with Aspire (Option 3)
cd server/Melodiy.AppHost
dotnet run
```

### Scenario 3: On-Premises Server
**Any option works!**
```bash
# Your company's server room
# Install Docker + .NET SDK
# Deploy same as above
```

### Scenario 4: Homelab (Proxmox, TrueNAS, etc.)
**Any option works!**
```bash
# Create LXC container or VM
# Install dependencies
# Deploy with Docker Compose or Aspire
```

---

## Data Sovereignty

All options keep **100% of your data** on servers you control:

### What Stays Local:
- ✅ Audio files (in MinIO volumes or filesystem)
- ✅ Images (in MinIO volumes or filesystem)
- ✅ Database (PostgreSQL on your server)
- ✅ Cache (Redis on your server)
- ✅ Logs (on your server)
- ✅ Metrics (on your server)
- ✅ Traces (on your server)

### What Goes to Cloud:
- ❌ **NOTHING** (unless you explicitly configure it)

---

## "Cloud-Native" vs "Cloud-Hosted"

### Cloud-Native Architecture (What Aspire Provides):
- 12-factor app principles
- Service discovery
- Observability (logs, metrics, traces)
- Health checks
- Containerization
- **Can run ANYWHERE** ✅

### Cloud-Hosted (What Aspire DOESN'T Require):
- Running on AWS, Azure, GCP
- Vendor lock-in
- Monthly cloud bills
- External dependencies
- **Completely OPTIONAL** ✅

---

## Migration Path for Self-Hosters

### Week 1: Improve Current Setup (Option 1)
```bash
# Add Redis to your existing setup
docker run -d -p 6379:6379 redis:alpine
# Update your API to use ImprovedContentNetworkDeliveryController
# No file migration needed!
```

### Week 2-3: Add MinIO (Option 2)
```bash
# Add MinIO alongside your existing files
docker run -d -p 9000:9000 -p 9001:9001 \
  -v ./minio-data:/data \
  minio/minio server /data --console-address ":9001"

# Gradually migrate files to MinIO
# Keep serving from both during migration
```

### Month 2: Add Aspire (Option 3) - OPTIONAL
```bash
# Install Aspire workload
dotnet workload install aspire

# Use Aspire for easier management
# All services still self-hosted!
cd Melodiy.AppHost
dotnet run
```

---

## Cost Comparison (Self-Hosted)

### Option 1: Local Files + Redis
- **Server**: $5-20/month (VPS) or $0 (existing hardware)
- **Bandwidth**: Depends on your provider
- **Storage**: Depends on your disk size
- **Total**: $5-20/month or free

### Option 2: MinIO + Redis
- **Server**: $10-40/month (VPS with more storage) or $0 (existing hardware)
- **Bandwidth**: Depends on your provider
- **Storage**: Depends on your disk size
- **Total**: $10-40/month or free

### Option 3: Aspire + MinIO + Redis
- **Server**: Same as Option 2 ($10-40/month or free)
- **Aspire**: FREE (just tooling, no hosting cost)
- **Total**: $10-40/month or free

**Cloud Alternative (for comparison):**
- AWS S3: $25/month
- Azure Blob: $30/month
- Supabase: $25/month
- Total: $50-100/month

---

## Recommended Path for Self-Hosters

### If you have ONE server:
```
Week 1: Option 1 (quick win)
  ↓
Month 2: Option 2 (better architecture)
  ↓
Month 3+: Option 3 if you want better DevEx
```

### If you plan to scale to multiple servers:
```
Skip Option 1, go straight to Option 2 or 3
(MinIO works better in distributed setups)
```

### If you're a solo developer:
```
Week 1: Option 1
Stay there until you need to scale
```

### If you're a team:
```
Go straight to Option 3
(Dashboard and observability help coordination)
```

---

## Bottom Line

**All three options are 100% self-hosted. The difference is:**

1. **Option 1**: Improved streaming + local files + Redis
2. **Option 2**: Better architecture (MinIO) + manual management
3. **Option 3**: Same as Option 2 + better tooling (Aspire)

**Option 3 is NOT "more cloud" than Option 2** - it's the same infrastructure with better developer tools.

Choose based on:
- Your time (Option 1 is fastest)
- Your architecture needs (Option 2 if you want S3 API)
- Your team size (Option 3 if you have multiple developers)

**You maintain 100% control and ownership with all options!**

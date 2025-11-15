# Random ID Generation: HashIds vs EF Core Value Generators

## TL;DR - Which Should You Use?

| Feature | **EF Core Value Generator** ⭐ | **HashIds** |
|---------|-------------------------------|-------------|
| **Database IDs** | Random 6-8 digit integers | Sequential auto-increment |
| **URL IDs** | Same as database (100000-99999999) | Encoded strings (aB3xK9qL) |
| **Setup Complexity** | Medium (one-time DbContext config) | Low (service + model binder) |
| **Performance** | ✅ Fastest (direct PK lookup) | ✅ Fast (decode then PK lookup) |
| **Storage** | ✅ 4 bytes per ID | ✅ 4 bytes per ID |
| **Collision Risk** | ⚠️ Possible (managed by retry logic) | ❌ None (deterministic) |
| **ID Visibility** | IDs are truly random in DB | IDs are sequential in DB, encoded in URLs |
| **Migration** | Requires new database/migration | Works with existing DB |
| **Recommendation** | **Best for greenfield projects** | **Best for existing projects** |

## Option 1: EF Core Value Generators (Recommended for New Projects)

### How It Works

Instead of auto-increment IDs (1, 2, 3, 4...), EF Core generates random integers:
- Database stores: `485729`, `872144`, `293847`
- URLs use same: `/track/485729`, `/artist/872144`

### Implementation

#### Step 1: Configure Entity

```csharp
// In MelodiyDbContext.cs OnModelCreating method
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    // Configure random ID generation for all entities
    modelBuilder.Entity<Track>()
        .Property(t => t.Id)
        .HasValueGenerator<SecureRandomIdValueGenerator>();

    modelBuilder.Entity<Artist>()
        .Property(a => a.Id)
        .HasValueGenerator<SecureRandomIdValueGenerator>();

    modelBuilder.Entity<Album>()
        .Property(a => a.Id)
        .HasValueGenerator<SecureRandomIdValueGenerator>();

    modelBuilder.Entity<Playlist>()
        .Property(p => p.Id)
        .HasValueGenerator<SecureRandomIdValueGenerator>();

    modelBuilder.Entity<User>()
        .Property(u => u.Id)
        .HasValueGenerator<SecureRandomIdValueGenerator>();

    // ... rest of your configuration
}
```

#### Step 2: Alternative - Global Configuration

Create an extension method for cleaner setup:

```csharp
// Common/Extensions/ModelBuilderExtensions.cs
public static class ModelBuilderExtensions
{
    public static ModelBuilder UseRandomIds(this ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            // Only apply to entities inheriting from BaseEntity
            if (typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
            {
                var idProperty = entityType.FindProperty(nameof(BaseEntity.Id));
                if (idProperty != null)
                {
                    idProperty.SetValueGeneratorFactory((p, e) =>
                        new SecureRandomIdValueGenerator());
                }
            }
        }

        return modelBuilder;
    }
}

// Then in DbContext
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.UseRandomIds();  // One line setup!

    // ... rest of configuration
}
```

#### Step 3: Create Migration

```bash
cd server/Melodiy.Features
dotnet ef migrations add UseRandomIds --startup-project ../Melodiy.Web
```

**Migration will:**
- Remove auto-increment from Id columns
- Keep Id as primary key
- No data migration (start fresh or manually migrate)

### Value Generator Options

#### 1. `RandomIdValueGenerator` - Fast, Simple

```csharp
.HasValueGenerator<RandomIdValueGenerator>();
```
- Uses `System.Random`
- Generates IDs between 100,000 - 99,999,999
- **Pros:** Fast, low overhead
- **Cons:** Not cryptographically secure, possible collisions

#### 2. `SecureRandomIdValueGenerator` - Secure ⭐ (Recommended)

```csharp
.HasValueGenerator<SecureRandomIdValueGenerator>();
```
- Uses `RandomNumberGenerator` (cryptographic)
- Same range: 100,000 - 99,999,999
- **Pros:** Unpredictable, secure
- **Cons:** Slightly slower (negligible), possible collisions

#### 3. `CollisionRetryValueGenerator` - Collision-Safe

```csharp
.HasValueGenerator<CollisionRetryValueGenerator>();
```
- Uses `RandomNumberGenerator` + collision detection
- Retries up to 10 times if ID exists
- **Pros:** Prevents duplicate key violations
- **Cons:** Slightly slower due to DB check

### Handling Collisions

**Collision Probability:**
- Range: 100,000 to 99,999,999 = ~99.9 million possible IDs
- At 1 million tracks: ~1% collision chance per insert
- At 10 million tracks: ~10% collision chance

**Solutions:**

1. **Catch and Retry (Simplest)**
```csharp
public async Task<Track> CreateTrackAsync(Track track)
{
    const int maxAttempts = 5;
    for (int attempt = 0; attempt < maxAttempts; attempt++)
    {
        try
        {
            _context.Tracks.Add(track);
            await _context.SaveChangesAsync();
            return track;
        }
        catch (DbUpdateException ex) when (IsDuplicateKeyException(ex))
        {
            if (attempt == maxAttempts - 1)
                throw;

            // EF will generate new ID on next attempt
            _context.Entry(track).State = EntityState.Detached;
        }
    }

    throw new InvalidOperationException("Failed to generate unique ID");
}
```

2. **Use CollisionRetryValueGenerator** (automatically retries)

3. **Increase Range** (change to 100,000 - 999,999,999 for 10x more IDs)

### Controller Usage

Controllers don't change at all:

```csharp
[HttpGet("{id}")]
public async Task<ActionResult<TrackViewModel>> Get(int id)
{
    var track = await _trackService.GetByIdAsync(id);
    return Ok(track);
}
```

**URLs:**
```
GET /api/track/8472951
GET /api/artist/2948571
```

### Pros & Cons

**Pros:**
- ✅ Truly random IDs in database
- ✅ No encoding/decoding overhead
- ✅ Simple URL structure
- ✅ One-time setup, works everywhere
- ✅ No extra dependencies

**Cons:**
- ⚠️ Collision risk (manageable with retry logic)
- ⚠️ Can't change range after production (like HashIds salt)
- ⚠️ Not suitable for existing databases (would need data migration)
- ⚠️ IDs are still "guessable" (not security through obscurity)

---

## Option 2: HashIds (Recommended for Existing Projects)

### How It Works

- Database stores sequential IDs: `1, 2, 3, 4, 5...`
- URLs encode them: `/track/aB3xK9qL`, `/track/xR2pQ7wM`
- Same ID always produces same HashId (deterministic)

See `HASHIDS_IMPLEMENTATION_GUIDE.md` for full implementation.

### Quick Setup

1. Install package: `dotnet add package Hashids.net`
2. Service already configured in `Program.cs`
3. Add `[HashId]` attribute to controller parameters:

```csharp
[HttpGet("{id}")]
public async Task<ActionResult<TrackViewModel>> Get([HashId] int id)
{
    // id is automatically decoded from "aB3xK9qL" → 485729
    var track = await _trackService.GetByIdAsync(id);
    return Ok(track);
}
```

### Pros & Cons

**Pros:**
- ✅ No collision risk (deterministic encoding)
- ✅ Works with existing databases (no migration)
- ✅ Can be added/removed without DB changes
- ✅ Short, URL-friendly strings

**Cons:**
- ⚠️ Database still has sequential IDs (just hidden)
- ⚠️ Encoding/decoding overhead (minimal, ~0.1ms)
- ⚠️ Can't change salt after production

---

## Comparison Example

### Same Database Record (Track ID = 485729)

| Approach | Database ID | URL | Lookup Method |
|----------|-------------|-----|---------------|
| **Auto-increment** | `485729` | `/track/485729` | PK lookup |
| **GUID Slug (old)** | `485729` | `/track/a1b2c3d4...` | String index scan ❌ |
| **Random Value Gen** | `8472951` | `/track/8472951` | PK lookup ✅ |
| **HashIds** | `485729` | `/track/aB3xK9qL` | Decode → PK lookup ✅ |

---

## My Recommendation

### For Your Melodiy Rewrite (Microservices + Aspire):

**Use EF Core Value Generators** ⭐

**Why:**
1. You're already doing a complete rewrite
2. Microservices benefit from non-sequential IDs (less predictable across services)
3. True random IDs in database (not just obfuscated)
4. Simpler architecture (no encoding/decoding layer)
5. Easier to reason about (what you see in DB = what you see in URL)

**Implementation Plan:**

```csharp
// 1. DbContext setup (one time)
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.UseRandomIds();  // Extension method for all entities

    // ... rest of configuration
}

// 2. Service layer (add retry logic)
public async Task<Track> CreateTrackAsync(CreateTrackDto dto)
{
    var track = new Track
    {
        // Don't set Id - EF will generate it
        Title = dto.Title,
        // ...
    };

    return await SaveWithRetryAsync(track);  // Handles collisions
}

// 3. Controllers (no changes needed)
[HttpGet("{id}")]
public async Task<IActionResult> Get(int id) { ... }
```

### Configuration Recommendations

**For 6-digit IDs:**
```csharp
private const int MinValue = 100_000;      // 6 digits
private const int MaxValue = 999_999;      // 6 digits
```

**For 7-digit IDs:**
```csharp
private const int MinValue = 1_000_000;    // 7 digits
private const int MaxValue = 9_999_999;    // 7 digits
```

**For 8-digit IDs (recommended):**
```csharp
private const int MinValue = 10_000_000;   // 8 digits
private const int MaxValue = 99_999_999;   // 8 digits
```

**For variable 6-8 digits (current default):**
```csharp
private const int MinValue = 100_000;      // 6 digits min
private const int MaxValue = 99_999_999;   // 8 digits max
```

### Migration Notes

Since you're rewriting the application:
1. Keep old database for reference
2. Create new database with random IDs
3. Migrate data with new random IDs
4. No URL breakage (fresh start)

---

## Final Thoughts

Both approaches solve your problem of removing GUID slugs. Choose based on:

- **New project?** → Value Generators
- **Existing database?** → HashIds
- **Maximum performance?** → Value Generators
- **Zero collision risk?** → HashIds
- **Simpler architecture?** → Value Generators
- **No database changes?** → HashIds

For Melodiy's microservices rewrite, I strongly recommend **EF Core Value Generators with SecureRandomIdValueGenerator**.

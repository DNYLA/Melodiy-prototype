# Orval Setup Guide

Orval is configured to automatically generate TypeScript types and React Query hooks from your .NET API's OpenAPI/Swagger specification.

## 📋 Prerequisites

1. **Backend API must be running** with Swagger enabled
2. Swagger JSON available at: `http://localhost:5000/swagger/v1/swagger.json`
3. Node.js and pnpm installed

## 🚀 Quick Start

### Step 1: Start Your Backend

Make sure your .NET API is running:

```bash
cd server/Melodiy.Web
dotnet run
```

Your Swagger UI should be accessible at: `http://localhost:5000/swagger`

### Step 2: Generate API Client

From the API package directory:

```bash
cd client/packages/api
pnpm generate
```

This will:
- Fetch the OpenAPI spec from your backend
- Generate TypeScript types in `src/generated/models/`
- Generate React Query hooks in `src/generated/endpoints/`
- Format the code with Prettier

### Step 3: Use in Your App

```tsx
import { useGetTracks, useCreatePlaylist } from '@melodiy/api/generated';

function TracksPage() {
  // GET request with React Query
  const { data: tracks, isLoading, error } = useGetTracks();

  // POST/PUT/DELETE with mutations
  const { mutate: createPlaylist } = useCreatePlaylist({
    onSuccess: (data) => {
      console.log('Playlist created!', data);
    },
  });

  const handleCreate = () => {
    createPlaylist({
      data: {
        name: 'My Playlist',
        description: 'A cool playlist',
      },
    });
  };

  if (isLoading) return <div>Loading...</div>;
  if (error) return <div>Error: {error.message}</div>;

  return (
    <div>
      {tracks?.map(track => (
        <div key={track.id}>{track.name}</div>
      ))}
      <button onClick={handleCreate}>Create Playlist</button>
    </div>
  );
}
```

## 📁 Generated File Structure

```
src/generated/
├── models/           # TypeScript types/interfaces
│   ├── track.ts
│   ├── playlist.ts
│   ├── album.ts
│   └── ...
├── endpoints/        # API hooks split by tags
│   ├── tracks.ts     # useGetTracks, useCreateTrack, etc.
│   ├── playlists.ts  # useGetPlaylists, useCreatePlaylist, etc.
│   ├── albums.ts
│   └── ...
└── index.ts          # Main export file
```

## ⚙️ Configuration

Configuration is in `orval.config.ts`:

### Current Setup

```typescript
{
  input: {
    target: './swagger.json',  // Local file
    // OR
    target: 'http://localhost:5000/swagger/v1/swagger.json',  // Live API
  },
  output: {
    mode: 'tags-split',        // Split by API tags
    client: 'react-query',     // Generate React Query hooks
    target: './src/generated', // Output directory
    override: {
      mutator: {
        path: './src/axios.ts', // Your custom axios instance
        name: 'AXIOS',          // Uses your auth interceptors!
      },
    },
  },
}
```

### Using Local swagger.json

If your API isn't running, you can generate from a saved spec:

1. Download the spec:
```bash
curl http://localhost:5000/swagger/v1/swagger.json > swagger.json
```

2. Update `orval.config.ts`:
```typescript
input: {
  target: './swagger.json',
}
```

3. Generate:
```bash
pnpm generate
```

### Using Live API

Update `orval.config.ts`:

```typescript
input: {
  target: 'http://localhost:5000/swagger/v1/swagger.json',
}
```

## 🔄 Watch Mode

Auto-regenerate when the API changes:

```bash
pnpm generate:watch
```

This will:
- Watch the OpenAPI spec for changes
- Auto-regenerate types and hooks
- Useful during active API development

## 🎯 Benefits

### ✅ Type Safety
- All API responses are fully typed
- TypeScript catches mismatches at compile time
- Autocomplete for all API models

### ✅ React Query Integration
- Automatic caching and refetching
- Loading/error states built-in
- Optimistic updates support
- Request cancellation

### ✅ Auth Built-In
- Uses your existing `AXIOS` instance
- JWT token interceptors work automatically
- Token refresh handled seamlessly

### ✅ DRY Principle
- Single source of truth (OpenAPI spec)
- No manual type definitions
- Backend changes auto-update frontend

## 📚 Advanced Usage

### Custom Query Options

```tsx
const { data } = useGetTracks({
  query: {
    enabled: isLoggedIn,          // Conditional fetching
    refetchInterval: 5000,        // Auto-refetch every 5s
    staleTime: 60000,             // Cache for 1 minute
    retry: 3,                     // Retry failed requests
  },
});
```

### Mutations with Options

```tsx
const { mutate, isLoading } = useCreatePlaylist({
  onSuccess: (data) => {
    // Invalidate and refetch tracks
    queryClient.invalidateQueries(['getTracks']);
  },
  onError: (error) => {
    toast.error(error.message);
  },
});
```

### Manual API Calls

If you don't want hooks, you can use the generated functions directly:

```tsx
import { getTracks, createPlaylist } from '@melodiy/api/generated';

// Manual call (returns Promise)
const tracks = await getTracks();
const playlist = await createPlaylist({ name: 'New Playlist' });
```

### TypeScript Types

```tsx
import type { Track, Playlist, Album } from '@melodiy/api/generated';

const myTrack: Track = {
  id: '123',
  name: 'My Song',
  duration: 180,
  // ... fully typed!
};
```

## 🛠️ Troubleshooting

### "Cannot find module '@melodiy/api/generated'"

Run `pnpm generate` first to create the generated code.

### "ECONNREFUSED localhost:5000"

Make sure your backend is running before generating.

### "Swagger spec not found"

Check that Swagger is enabled in `Program.cs`:
```csharp
app.UseSwagger();
app.UseSwaggerUI();
```

### Stale Types

If your API changed but types didn't update:

```bash
# Force regeneration
pnpm generate

# Clear output and regenerate
rm -rf src/generated && pnpm generate
```

## 🔗 Resources

- [Orval Documentation](https://orval.dev/)
- [React Query Documentation](https://tanstack.com/query/latest)
- [OpenAPI Specification](https://swagger.io/specification/)

## 🎬 Example Migration

### Before (Manual API)

```tsx
// Old way - manual
import { fetchUserTracks } from '@melodiy/api';

function Tracks() {
  const [tracks, setTracks] = useState([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    const load = async () => {
      const data = await fetchUserTracks();
      setTracks(data);
      setLoading(false);
    };
    load();
  }, []);

  // ... render
}
```

### After (Generated with Orval)

```tsx
// New way - generated
import { useGetUserTracks } from '@melodiy/api/generated';

function Tracks() {
  const { data: tracks, isLoading } = useGetUserTracks();

  // ... render (same, but less code!)
}
```

Benefits:
- ✅ Less boilerplate
- ✅ Automatic type safety
- ✅ Built-in caching
- ✅ Error handling
- ✅ Loading states

## 💡 Tips

1. **Commit swagger.json**: Save a copy for offline development
2. **CI/CD**: Add `pnpm generate` to your build pipeline
3. **Review Generated Code**: Check `src/generated/` to understand what's created
4. **Keep Manual APIs**: You can use both generated and manual APIs together
5. **Update Regularly**: Regenerate after backend API changes

---

**Next Steps:**
1. Start your backend API
2. Run `pnpm generate`
3. Import hooks in your components
4. Enjoy type-safe API calls! 🎉

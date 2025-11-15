# React Query Learning Guide (with Orval)

A practical guide to learning TanStack Query (React Query) using your Orval-generated API client.

## 🎯 Learning Path

### Level 1: Basic Queries (Start Here!)
### Level 2: Mutations
### Level 3: Cache Management
### Level 4: Advanced Patterns

---

## 📖 Level 1: Basic Queries (Fetching Data)

### What is React Query?

React Query manages **server state** in your React app. It handles:
- Loading states
- Error states
- Caching
- Automatic refetching
- Request deduplication

### Your First Query

**Orval generates this for you:**
```tsx
import { useGetTracks } from '@melodiy/api/generated';

function TracksList() {
  const { data, isLoading, error } = useGetTracks();

  if (isLoading) return <div>Loading...</div>;
  if (error) return <div>Error: {error.message}</div>;

  return (
    <div>
      {data?.map(track => (
        <div key={track.id}>{track.name}</div>
      ))}
    </div>
  );
}
```

**What's happening:**
1. `useGetTracks()` automatically fetches tracks when component mounts
2. Returns `{ data, isLoading, error }` - three states you need!
3. React Query caches the result
4. If you use `useGetTracks()` again elsewhere, it returns cached data instantly

### 🔍 Inspect the Generated Code

**Exercise:** Look at the generated hook to understand it:

```bash
# After running pnpm generate, check:
cat client/packages/api/src/generated/endpoints/tracks.ts
```

You'll see something like:
```tsx
export const useGetTracks = (
  options?: UseQueryOptions<Track[]>
) => {
  return useQuery<Track[]>(
    ['getTracks'],           // Query key - uniquely identifies this query
    () => getTracks(),       // Query function - fetches the data
    options                  // Options - you can override these!
  );
};
```

**Key Concepts:**
- **Query Key** `['getTracks']` - React Query uses this to cache and identify the query
- **Query Function** `() => getTracks()` - The actual API call
- **Options** - Customize behavior (we'll cover this!)

---

## 💡 Understanding Query Keys

Query keys are how React Query knows what data is what.

### Simple Query Keys
```tsx
useGetTracks()
// Query key: ['getTracks']
```

### Query Keys with Parameters
```tsx
useGetPlaylist(playlistId)
// Query key: ['getPlaylist', playlistId]

// Different IDs = Different cache entries
useGetPlaylist('1')  // Cache key: ['getPlaylist', '1']
useGetPlaylist('2')  // Cache key: ['getPlaylist', '2']
```

**Why this matters:**
- Each unique key gets its own cache entry
- Changing the key (e.g., different ID) triggers a new fetch
- You can manually invalidate by key

---

## ⚙️ Query Options (Customizing Behavior)

All Orval hooks accept an `options` parameter. Here's what you can do:

### Enable/Disable Queries

```tsx
function PlaylistPage({ playlistId, isLoggedIn }) {
  // Only fetch if user is logged in
  const { data } = useGetPlaylist(playlistId, {
    query: {
      enabled: isLoggedIn,  // Won't fetch if false!
    },
  });
}
```

**Use cases:**
- Wait for user authentication
- Conditional fetching based on other state
- Disable on specific pages

### Refetch Intervals

```tsx
// Auto-refetch every 5 seconds (live updates!)
const { data } = useGetTracks({
  query: {
    refetchInterval: 5000,
  },
});
```

**Use cases:**
- Live player queue updates
- Real-time notifications
- Dashboard metrics

### Stale Time (Caching)

```tsx
// Consider data "fresh" for 60 seconds
const { data } = useGetPlaylists({
  query: {
    staleTime: 60000,  // 60 seconds
  },
});
```

**What this means:**
- For 60 seconds, React Query won't refetch (uses cache)
- After 60 seconds, it's "stale" and will refetch on window focus
- Default is 0 (always stale)

**Use cases:**
- Data that doesn't change often (playlists)
- Reduce API calls
- Improve performance

### All Together

```tsx
const { data, isLoading, error, refetch } = useGetTracks({
  query: {
    enabled: true,           // Fetch on mount
    staleTime: 60000,        // Cache for 60 seconds
    refetchInterval: 30000,  // Refetch every 30 seconds
    retry: 3,                // Retry failed requests 3 times
    onSuccess: (data) => {   // Callback when successful
      console.log('Got tracks:', data);
    },
    onError: (error) => {    // Callback on error
      toast.error(error.message);
    },
  },
});

// Manual refetch
const handleRefresh = () => {
  refetch();
};
```

---

## 🔄 Level 2: Mutations (Creating/Updating Data)

Mutations are for POST, PUT, DELETE operations.

### Basic Mutation

```tsx
import { useCreatePlaylist } from '@melodiy/api/generated';

function CreatePlaylistButton() {
  const { mutate, isLoading } = useCreatePlaylist();

  const handleCreate = () => {
    mutate({
      data: {
        name: 'My Playlist',
        description: 'Cool songs',
      },
    });
  };

  return (
    <button onClick={handleCreate} disabled={isLoading}>
      {isLoading ? 'Creating...' : 'Create Playlist'}
    </button>
  );
}
```

**Key differences from queries:**
- Use `mutate()` function instead of automatic fetching
- Called manually (button click, form submit)
- `isLoading` tells you when mutation is in progress

### Mutation with Callbacks

```tsx
const { mutate: createPlaylist } = useCreatePlaylist({
  onSuccess: (data) => {
    // data = the created playlist
    toast.success('Playlist created!');
    navigate({ to: `/playlist/${data.id}` });
  },
  onError: (error) => {
    toast.error(`Failed: ${error.message}`);
  },
});
```

### Mutation with Form

```tsx
function CreatePlaylistForm() {
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');

  const { mutate, isLoading, error } = useCreatePlaylist({
    onSuccess: () => {
      // Clear form
      setName('');
      setDescription('');
    },
  });

  const handleSubmit = (e) => {
    e.preventDefault();
    mutate({
      data: { name, description },
    });
  };

  return (
    <form onSubmit={handleSubmit}>
      <input
        value={name}
        onChange={(e) => setName(e.target.value)}
        placeholder="Playlist name"
      />
      <textarea
        value={description}
        onChange={(e) => setDescription(e.target.value)}
        placeholder="Description"
      />
      {error && <div>Error: {error.message}</div>}
      <button type="submit" disabled={isLoading}>
        {isLoading ? 'Creating...' : 'Create'}
      </button>
    </form>
  );
}
```

---

## 💾 Level 3: Cache Management (The Important Part!)

This is where React Query shines. When you mutate data, you need to update the cache.

### Method 1: Invalidate Queries (Easiest)

When you create/update/delete, tell React Query to refetch:

```tsx
import { useQueryClient } from '@tanstack/react-query';
import { useCreatePlaylist, useDeleteTrack } from '@melodiy/api/generated';

function PlaylistActions() {
  const queryClient = useQueryClient();

  // Create playlist
  const { mutate: createPlaylist } = useCreatePlaylist({
    onSuccess: () => {
      // Refetch all playlists
      queryClient.invalidateQueries(['getPlaylists']);
    },
  });

  // Delete track
  const { mutate: deleteTrack } = useDeleteTrack({
    onSuccess: () => {
      // Refetch tracks
      queryClient.invalidateQueries(['getTracks']);
    },
  });

  return <div>...</div>;
}
```

**How it works:**
1. Mutation succeeds
2. `invalidateQueries` marks cache as stale
3. Any component using that query automatically refetches
4. UI updates with fresh data

### Method 2: Optimistic Updates (Advanced)

Update UI immediately, rollback if it fails:

```tsx
const { mutate: deleteTrack } = useDeleteTrack({
  onMutate: async (variables) => {
    // Cancel ongoing queries
    await queryClient.cancelQueries(['getTracks']);

    // Get current data
    const previousTracks = queryClient.getQueryData(['getTracks']);

    // Optimistically update
    queryClient.setQueryData(['getTracks'], (old: Track[]) =>
      old.filter(t => t.id !== variables.id)
    );

    // Return context for rollback
    return { previousTracks };
  },

  onError: (err, variables, context) => {
    // Rollback on error
    queryClient.setQueryData(['getTracks'], context.previousTracks);
    toast.error('Delete failed');
  },

  onSettled: () => {
    // Always refetch to ensure consistency
    queryClient.invalidateQueries(['getTracks']);
  },
});
```

**When to use:**
- Instant UI feedback (feels faster)
- Delete operations
- Simple updates
- When you're confident it will succeed

### Method 3: Manual Cache Update

```tsx
const { mutate: createPlaylist } = useCreatePlaylist({
  onSuccess: (newPlaylist) => {
    // Manually add to cache
    queryClient.setQueryData(['getPlaylists'], (old: Playlist[]) => [
      ...old,
      newPlaylist,
    ]);
  },
});
```

---

## 🎯 Level 4: Advanced Patterns

### Dependent Queries

Fetch data that depends on other data:

```tsx
function UserProfile({ userId }) {
  // First query
  const { data: user } = useGetUser(userId);

  // Second query only runs if user exists
  const { data: playlists } = useGetUserPlaylists(userId, {
    query: {
      enabled: !!user,  // Only fetch if user is loaded
    },
  });

  return <div>...</div>;
}
```

### Prefetching

Load data before user needs it:

```tsx
import { useQueryClient } from '@tanstack/react-query';
import { getPlaylist } from '@melodiy/api/generated';

function PlaylistCard({ playlistId }) {
  const queryClient = useQueryClient();

  const handleMouseEnter = () => {
    // Prefetch on hover - data ready when clicked!
    queryClient.prefetchQuery(
      ['getPlaylist', playlistId],
      () => getPlaylist(playlistId)
    );
  };

  return (
    <Link
      to={`/playlist/${playlistId}`}
      onMouseEnter={handleMouseEnter}
    >
      {/* ... */}
    </Link>
  );
}
```

### Parallel Queries

Fetch multiple things at once:

```tsx
function Dashboard() {
  // All run in parallel!
  const { data: tracks } = useGetTracks();
  const { data: playlists } = useGetPlaylists();
  const { data: albums } = useGetAlbums();

  // Or check if all are done
  const isLoading = !tracks || !playlists || !albums;

  return <div>...</div>;
}
```

### Pagination

```tsx
function TracksList() {
  const [page, setPage] = useState(0);

  const { data, isLoading } = useGetTracks({
    params: {
      offset: page * 20,
      limit: 20,
    },
  });

  return (
    <div>
      {data?.map(track => <TrackItem key={track.id} track={track} />)}
      <button onClick={() => setPage(p => p - 1)} disabled={page === 0}>
        Previous
      </button>
      <button onClick={() => setPage(p => p + 1)}>
        Next
      </button>
    </div>
  );
}
```

---

## 🛠️ React Query DevTools

Install and use the DevTools to visualize queries:

```tsx
import { ReactQueryDevtools } from '@tanstack/react-query-devtools';

function App() {
  return (
    <>
      {/* Your app */}
      <ReactQueryDevtools initialIsOpen={false} />
    </>
  );
}
```

**What you can see:**
- All active queries and their keys
- Cache contents
- Query states (loading, success, error)
- Refetch times
- Manually trigger refetches

---

## 📝 Common Patterns in Melodiy

### 1. Track Player with Live Updates

```tsx
function Player() {
  const player = usePlayer();

  // Auto-update queue every 10 seconds
  const { data: queue } = useGetQueue({
    query: {
      refetchInterval: 10000,
      enabled: !!player.active,
    },
  });

  return <PlayerContent queue={queue} />;
}
```

### 2. Search with Debouncing

```tsx
function SearchPage() {
  const [query, setQuery] = useState('');
  const debouncedQuery = useDebounce(query, 300);

  const { data: results } = useSearch(
    { query: debouncedQuery },
    {
      query: {
        enabled: debouncedQuery.length > 2,  // Only search if 3+ chars
      },
    }
  );

  return <div>...</div>;
}
```

### 3. Delete with Confirmation

```tsx
function DeleteTrackButton({ trackId }) {
  const queryClient = useQueryClient();

  const { mutate: deleteTrack, isLoading } = useDeleteTrack({
    onSuccess: () => {
      queryClient.invalidateQueries(['getTracks']);
      toast.success('Track deleted');
    },
  });

  const handleDelete = () => {
    if (confirm('Delete this track?')) {
      deleteTrack({ id: trackId });
    }
  };

  return (
    <button onClick={handleDelete} disabled={isLoading}>
      {isLoading ? 'Deleting...' : 'Delete'}
    </button>
  );
}
```

---

## 🎓 Learning Exercises

### Exercise 1: Inspect Generated Code
```bash
cd client/packages/api
pnpm generate
cat src/generated/endpoints/tracks.ts
```

**Questions:**
- What's the query key for `useGetTracks`?
- What parameters does `useGetTrack` accept?
- How is the query function structured?

### Exercise 2: Add Caching
Take an existing component and add stale time:

```tsx
// Before
const { data: playlists } = useGetPlaylists();

// After
const { data: playlists } = useGetPlaylists({
  query: {
    staleTime: 5 * 60 * 1000,  // 5 minutes
  },
});
```

### Exercise 3: Cache Invalidation
Add cache invalidation to a mutation:

```tsx
const queryClient = useQueryClient();

const { mutate: createPlaylist } = useCreatePlaylist({
  onSuccess: () => {
    queryClient.invalidateQueries(['getPlaylists']);
  },
});
```

### Exercise 4: DevTools Exploration
1. Add React Query DevTools
2. Trigger some queries
3. Watch the cache update
4. Try manual refetch from DevTools

---

## 📚 Resources

- [TanStack Query Docs](https://tanstack.com/query/latest/docs/react/overview)
- [TanStack Query DevTools](https://tanstack.com/query/latest/docs/react/devtools)
- [Practical React Query (Blog)](https://tkdodo.eu/blog/practical-react-query)

---

## 💡 Key Takeaways

1. **Queries** = Fetching (GET) - automatic
2. **Mutations** = Creating/Updating (POST/PUT/DELETE) - manual
3. **Query Keys** = How React Query identifies and caches data
4. **Options** = Customize behavior (staleTime, enabled, refetchInterval)
5. **Cache Invalidation** = Tell React Query to refetch after mutations
6. **DevTools** = Your best friend for debugging

---

## 🚀 Next Steps

1. **Start Simple**: Use basic queries first (`useGetTracks`, `useGetPlaylists`)
2. **Add Options**: Experiment with `staleTime`, `enabled`, `refetchInterval`
3. **Learn Mutations**: Create/update/delete with cache invalidation
4. **Install DevTools**: Watch your queries in real-time
5. **Read Generated Code**: Learn from Orval's patterns
6. **Gradually Customize**: Override options as you learn

**Don't try to learn everything at once!** Start with basic queries and build up. 🎉

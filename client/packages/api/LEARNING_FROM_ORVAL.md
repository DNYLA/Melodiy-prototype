# Learning React Query from Orval-Generated Code

This guide shows you **how to inspect and learn from** the code Orval generates.

---

## 🔍 Step 1: Generate and Inspect

### Generate the Code

```bash
cd client/packages/api
pnpm generate
```

### Look at the Generated Files

```bash
# See what was generated
ls -la src/generated/endpoints/
```

You'll see files like:
- `tracks.ts` - Track-related hooks
- `playlists.ts` - Playlist hooks
- `albums.ts` - Album hooks
- `auth.ts` - Authentication hooks

---

## 📖 Step 2: Read a Generated Hook

Open any generated file and you'll see patterns like this:

```tsx
// src/generated/endpoints/tracks.ts

import { useQuery, useMutation, UseQueryOptions, UseMutationOptions } from '@tanstack/react-query';
import type { Track } from '../models';
import { AXIOS } from '../../axios';

/**
 * GET /tracks - Get all tracks
 */
export const getTracks = async (): Promise<Track[]> => {
  const { data } = await AXIOS.get<Track[]>('/tracks');
  return data;
};

/**
 * React Query hook for getTracks
 */
export const useGetTracks = (
  options?: UseQueryOptions<Track[], Error>
) => {
  return useQuery<Track[], Error>(
    ['getTracks'],              // 👈 Query key
    () => getTracks(),          // 👈 Fetch function
    options                     // 👈 Your custom options
  );
};

/**
 * GET /tracks/{id} - Get single track
 */
export const getTrack = async (id: string): Promise<Track> => {
  const { data } = await AXIOS.get<Track>(`/tracks/${id}`);
  return data;
};

/**
 * React Query hook for getTrack
 */
export const useGetTrack = (
  id: string,
  options?: UseQueryOptions<Track, Error>
) => {
  return useQuery<Track, Error>(
    ['getTrack', id],           // 👈 Query key with parameter
    () => getTrack(id),         // 👈 Fetch function with parameter
    {
      enabled: !!id,            // 👈 Only fetch if ID exists
      ...options,
    }
  );
};

/**
 * POST /tracks - Create track
 */
export const createTrack = async (track: Partial<Track>): Promise<Track> => {
  const { data } = await AXIOS.post<Track>('/tracks', track);
  return data;
};

/**
 * React Query mutation hook for createTrack
 */
export const useCreateTrack = (
  options?: UseMutationOptions<Track, Error, Partial<Track>>
) => {
  return useMutation<Track, Error, Partial<Track>>(
    (track) => createTrack(track),  // 👈 Mutation function
    options
  );
};

/**
 * DELETE /tracks/{id} - Delete track
 */
export const deleteTrack = async (id: string): Promise<void> => {
  await AXIOS.delete(`/tracks/${id}`);
};

/**
 * React Query mutation hook for deleteTrack
 */
export const useDeleteTrack = (
  options?: UseMutationOptions<void, Error, string>
) => {
  return useMutation<void, Error, string>(
    (id) => deleteTrack(id),
    options
  );
};
```

---

## 🎓 What You Can Learn from This

### 1. Query Structure

Every query hook follows this pattern:

```tsx
export const useSomething = (params, options) => {
  return useQuery(
    ['queryKey', params],      // Unique identifier
    () => fetchFunction(),     // How to fetch
    options                    // Customization
  );
};
```

**Key lessons:**
- Query key is an array
- Parameters go in the query key
- The fetch function is just a regular async function
- Options let you customize behavior

### 2. Mutation Structure

Every mutation hook follows this pattern:

```tsx
export const useDoSomething = (options) => {
  return useMutation(
    (data) => mutateFunction(data),  // What to send
    options                          // Callbacks and options
  );
};
```

**Key lessons:**
- Mutations are for POST/PUT/DELETE
- The mutation function receives your data
- Options give you callbacks (onSuccess, onError, etc.)

### 3. Type Safety

Notice the TypeScript types:

```tsx
useQuery<Track[], Error>(...)     // Returns Track[] or Error
useMutation<Track, Error, Partial<Track>>(...)
//          ↑      ↑      ↑
//          |      |      └─ Input type (what you pass to mutate)
//          |      └──────── Error type
//          └──────────────── Success type (what you get back)
```

**Key lessons:**
- Everything is typed
- You get autocomplete for all data
- TypeScript catches errors

---

## 🛠️ Step 3: Customize the Generated Hooks

You don't edit the generated files. Instead, **wrap them** with your options:

### Example: Custom Hook with Caching

```tsx
// In your component file or custom hooks file
import { useGetTracks } from '@melodiy/api/generated';

export function useTracksWithCaching() {
  return useGetTracks({
    query: {
      staleTime: 5 * 60 * 1000,  // Cache for 5 minutes
      refetchOnWindowFocus: false, // Don't refetch on window focus
    },
  });
}

// Use it
function MyComponent() {
  const { data: tracks } = useTracksWithCaching();
  return <div>...</div>;
}
```

### Example: Mutation with Cache Invalidation

```tsx
import { useCreatePlaylist } from '@melodiy/api/generated';
import { useQueryClient } from '@tanstack/react-query';

export function useCreatePlaylistWithInvalidation() {
  const queryClient = useQueryClient();

  return useCreatePlaylist({
    onSuccess: () => {
      // Automatically refetch playlists after creating
      queryClient.invalidateQueries(['getPlaylists']);
      toast.success('Playlist created!');
    },
    onError: (error) => {
      toast.error(`Failed: ${error.message}`);
    },
  });
}

// Use it
function CreateButton() {
  const { mutate: createPlaylist, isLoading } = useCreatePlaylistWithInvalidation();

  return (
    <button onClick={() => createPlaylist({ data: { name: 'New' } })}>
      Create
    </button>
  );
}
```

---

## 📝 Step 4: Practice Exercises

### Exercise 1: Inspect a Simple Hook

```bash
# Generate the code
pnpm generate

# Look at the playlists endpoint
cat src/generated/endpoints/playlists.ts
```

**Questions to ask yourself:**
1. What's the query key for `useGetPlaylists`?
2. Does it take any parameters?
3. What TypeScript type does it return?
4. How would you add caching?

### Exercise 2: Add Options to a Hook

Find where you use `useGetTracks()` and add options:

```tsx
// Before
const { data: tracks } = useGetTracks();

// After - add logging
const { data: tracks } = useGetTracks({
  query: {
    onSuccess: (data) => {
      console.log('Loaded tracks:', data.length);
    },
  },
});
```

### Exercise 3: Cache Invalidation

Find a mutation and add cache invalidation:

```tsx
import { useCreatePlaylist } from '@melodiy/api/generated';
import { useQueryClient } from '@tanstack/react-query';

const queryClient = useQueryClient();
const { mutate } = useCreatePlaylist({
  onSuccess: () => {
    queryClient.invalidateQueries(['getPlaylists']);
  },
});
```

### Exercise 4: Compare Manual vs Generated

Look at your existing manual API:

```tsx
// Manual (old way)
export async function fetchUserTracks(): Promise<Track[]> {
  try {
    const { data } = await AXIOS.get<Track[]>(`/track/`);
    return data;
  } catch (err) {
    console.log(err);
    return [];
  }
}

// Component using it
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
```

Now look at the generated version in `src/generated/endpoints/tracks.ts`:

```tsx
// Generated (new way)
export const getTracks = async (): Promise<Track[]> => {
  const { data } = await AXIOS.get<Track[]>('/track');
  return data;
};

export const useGetTracks = (options?) => {
  return useQuery<Track[], Error>(
    ['getTracks'],
    () => getTracks(),
    options
  );
};

// Component using it
const { data: tracks, isLoading } = useGetTracks();
```

**What differences do you notice?**
- Less code in component
- No useState needed
- No useEffect needed
- Better error handling
- Automatic caching
- TypeScript types included

---

## 🎯 Step 5: Progressive Learning Path

### Week 1: Basic Queries
- Use generated hooks as-is: `useGetTracks()`, `useGetPlaylists()`
- Read the generated code to understand structure
- Practice with different endpoints

### Week 2: Add Options
- Add `staleTime` to cache data
- Use `enabled` for conditional fetching
- Add `onSuccess` callbacks for logging

### Week 3: Mutations
- Use create/update/delete hooks
- Add `onSuccess` and `onError` callbacks
- Start thinking about cache invalidation

### Week 4: Cache Management
- Learn `queryClient.invalidateQueries()`
- Understand when to invalidate
- Practice with different mutation types

### Week 5: Advanced
- Optimistic updates
- Prefetching
- Dependent queries
- Custom hooks wrapping generated ones

---

## 💡 Tips for Learning

### 1. Use DevTools

Install React Query DevTools to see what's happening:

```tsx
import { ReactQueryDevtools } from '@tanstack/react-query-devtools';

function App() {
  return (
    <>
      {children}
      <ReactQueryDevtools initialIsOpen={false} />
    </>
  );
}
```

**What you'll see:**
- All active queries
- Cache contents
- Loading states
- Refetch times
- Manually trigger actions

### 2. Console Log Everything

Add logging to understand behavior:

```tsx
const { data, isLoading, isFetching } = useGetTracks({
  query: {
    onSuccess: (data) => {
      console.log('✅ Success:', data);
    },
    onError: (error) => {
      console.log('❌ Error:', error);
    },
  },
});

console.log('Loading:', isLoading);
console.log('Fetching:', isFetching);
console.log('Data:', data);
```

### 3. Read Generated Code Regularly

Every time you generate, pick one file and read it:

```bash
pnpm generate

# Read a random endpoint
cat src/generated/endpoints/albums.ts
```

### 4. Copy Patterns

See a pattern you like in generated code? Copy it:

```tsx
// See this in generated code:
export const useGetAlbum = (id: string, options?) => {
  return useQuery(
    ['getAlbum', id],
    () => getAlbum(id),
    { enabled: !!id, ...options }
  );
};

// Copy the pattern for your custom hook:
export const useCustomData = (id: string, options?) => {
  return useQuery(
    ['customData', id],
    () => fetchCustomData(id),
    { enabled: !!id, ...options }
  );
};
```

### 5. Start Small

Don't try to learn everything. Start with:
1. Basic queries (just read data)
2. Look at the generated code
3. Add one option at a time
4. Move to mutations when comfortable

---

## 🚀 Example: Learning Journey

### Day 1: First Query

```tsx
// Just use it
const { data: tracks } = useGetTracks();
```

### Day 3: Add Loading

```tsx
// Understand the states
const { data: tracks, isLoading, error } = useGetTracks();

if (isLoading) return <div>Loading...</div>;
if (error) return <div>Error!</div>;
```

### Week 1: Add Options

```tsx
// Experiment with options
const { data: tracks } = useGetTracks({
  query: {
    staleTime: 60000,  // What does this do?
    onSuccess: (data) => console.log('Got', data.length, 'tracks'),
  },
});
```

### Week 2: Mutations

```tsx
// Try a mutation
const { mutate: deleteTrack } = useDeleteTrack({
  onSuccess: () => {
    console.log('Deleted!');
  },
});
```

### Week 3: Cache Invalidation

```tsx
// Invalidate after mutation
const queryClient = useQueryClient();

const { mutate: deleteTrack } = useDeleteTrack({
  onSuccess: () => {
    queryClient.invalidateQueries(['getTracks']);
  },
});
```

### Week 4: Custom Hooks

```tsx
// Create your own pattern
export function useDeleteTrackWithRefresh() {
  const queryClient = useQueryClient();

  return useDeleteTrack({
    onSuccess: () => {
      queryClient.invalidateQueries(['getTracks']);
      toast.success('Track deleted');
    },
    onError: (error) => {
      toast.error(error.message);
    },
  });
}
```

---

## 🎓 Resources

- **Generated Code** - Your best learning resource!
- **[REACT_QUERY_GUIDE.md](./REACT_QUERY_GUIDE.md)** - Concepts guide
- **[EXAMPLES.md](./EXAMPLES.md)** - Real-world examples
- **[TanStack Query Docs](https://tanstack.com/query/latest)** - Official docs
- **[Practical React Query](https://tkdodo.eu/blog/practical-react-query)** - Excellent blog series

---

## ✅ Summary

**Orval helps you learn React Query because:**

1. ✅ It generates working examples you can study
2. ✅ It follows best practices automatically
3. ✅ It handles the complex parts (query keys, types)
4. ✅ You can focus on learning concepts, not setup
5. ✅ You can read generated code anytime
6. ✅ It's consistent across all endpoints

**Learning strategy:**
1. Use generated hooks as-is first
2. Read the generated code to understand patterns
3. Gradually add options to customize behavior
4. Copy patterns you like
5. Build up to advanced techniques

**Don't be intimidated!** Start simple, inspect the code, and learn incrementally. The generated code is your learning material! 🚀

# Orval Usage Examples

Real-world examples of using Orval-generated hooks in your Melodiy app.

## 🎵 Tracks

### Fetch All Tracks

```tsx
import { useGetTracks } from '@melodiy/api/generated';

function TracksList() {
  const { data: tracks, isLoading, error } = useGetTracks();

  if (isLoading) return <Spinner />;
  if (error) return <Error message={error.message} />;

  return (
    <div>
      {tracks?.map(track => (
        <TrackItem key={track.id} track={track} />
      ))}
    </div>
  );
}
```

### Upload Track

```tsx
import { useUploadTrack } from '@melodiy/api/generated';
import { useQueryClient } from '@tanstack/react-query';

function UploadTrackForm() {
  const queryClient = useQueryClient();

  const { mutate: uploadTrack, isLoading } = useUploadTrack({
    onSuccess: () => {
      // Invalidate tracks to trigger refetch
      queryClient.invalidateQueries(['getTracks']);
      toast.success('Track uploaded!');
    },
    onError: (error) => {
      toast.error(error.message);
    },
  });

  const handleSubmit = (formData: FormData) => {
    uploadTrack({
      data: formData,
      params: {
        public: true,
        encrypted: false,
      },
    });
  };

  return (
    <form onSubmit={handleSubmit}>
      <input type="file" name="track" />
      <button disabled={isLoading}>
        {isLoading ? 'Uploading...' : 'Upload Track'}
      </button>
    </form>
  );
}
```

### Delete Track

```tsx
import { useDeleteTrack } from '@melodiy/api/generated';

function TrackActions({ trackId }: { trackId: string }) {
  const { mutate: deleteTrack } = useDeleteTrack({
    onSuccess: () => {
      toast.success('Track deleted!');
    },
  });

  return (
    <button onClick={() => deleteTrack({ id: trackId })}>
      Delete
    </button>
  );
}
```

## 📀 Playlists

### Get Playlists

```tsx
import { useGetPlaylists } from '@melodiy/api/generated';

function PlaylistsGrid() {
  const { data: playlists, isLoading } = useGetPlaylists();

  return (
    <div className="grid grid-cols-4 gap-4">
      {playlists?.map(playlist => (
        <PlaylistCard key={playlist.id} playlist={playlist} />
      ))}
    </div>
  );
}
```

### Get Single Playlist

```tsx
import { useGetPlaylist } from '@melodiy/api/generated';
import { useParams } from '@melodiy/router';

function PlaylistPage() {
  const { id } = useParams();
  const { data: playlist, isLoading } = useGetPlaylist(id);

  if (!playlist) return <NotFound />;

  return (
    <div>
      <h1>{playlist.name}</h1>
      <p>{playlist.description}</p>
      <TracksList tracks={playlist.tracks} />
    </div>
  );
}
```

### Create Playlist

```tsx
import { useCreatePlaylist } from '@melodiy/api/generated';

function CreatePlaylistModal() {
  const [name, setName] = useState('');

  const { mutate: createPlaylist, isLoading } = useCreatePlaylist({
    onSuccess: (playlist) => {
      navigate({ to: `/playlist/${playlist.id}` });
    },
  });

  const handleSubmit = () => {
    createPlaylist({
      data: {
        name,
        description: '',
        isPublic: false,
      },
    });
  };

  return (
    <Modal>
      <input
        value={name}
        onChange={(e) => setName(e.target.value)}
        placeholder="Playlist name"
      />
      <button onClick={handleSubmit} disabled={isLoading}>
        Create
      </button>
    </Modal>
  );
}
```

### Add Track to Playlist

```tsx
import { useAddTrackToPlaylist } from '@melodiy/api/generated';

function AddToPlaylistButton({ trackId, playlistId }) {
  const { mutate: addTrack } = useAddTrackToPlaylist({
    onSuccess: () => {
      toast.success('Added to playlist!');
    },
  });

  return (
    <button onClick={() => addTrack({
      playlistId,
      trackId,
    })}>
      Add to Playlist
    </button>
  );
}
```

## 🎤 Artists

### Search Artists

```tsx
import { useSearchArtists } from '@melodiy/api/generated';
import { useState } from 'react';

function ArtistSearch() {
  const [query, setQuery] = useState('');

  const { data: artists, isLoading } = useSearchArtists(
    { query },
    {
      query: {
        enabled: query.length > 2, // Only search if 3+ chars
        debounce: 300,              // Debounce search
      },
    }
  );

  return (
    <div>
      <input
        value={query}
        onChange={(e) => setQuery(e.target.value)}
        placeholder="Search artists..."
      />
      {isLoading && <Spinner />}
      {artists?.map(artist => (
        <ArtistCard key={artist.id} artist={artist} />
      ))}
    </div>
  );
}
```

### Get Artist with Albums

```tsx
import { useGetArtist, useGetArtistAlbums } from '@melodiy/api/generated';

function ArtistPage({ artistId }: { artistId: string }) {
  const { data: artist } = useGetArtist(artistId);
  const { data: albums } = useGetArtistAlbums(artistId);

  return (
    <div>
      <ArtistHeader artist={artist} />
      <h2>Albums</h2>
      <AlbumsGrid albums={albums} />
    </div>
  );
}
```

## 🔐 Authentication

### Login

```tsx
import { useLogin } from '@melodiy/api/generated';
import { useSession } from '@melodiy/ui/hooks';

function LoginForm() {
  const { setSession } = useSession();

  const { mutate: login, isLoading } = useLogin({
    onSuccess: (authResult) => {
      setSession(authResult.user, authResult.accessToken);
      navigate({ to: '/' });
    },
    onError: (error) => {
      toast.error('Invalid credentials');
    },
  });

  const handleSubmit = (username: string, password: string) => {
    login({
      data: { username, password },
    });
  };

  return <form>{/* ... */}</form>;
}
```

### Register

```tsx
import { useRegister } from '@melodiy/api/generated';

function RegisterForm() {
  const { mutate: register, isLoading } = useRegister({
    onSuccess: () => {
      toast.success('Account created! Please login.');
      navigate({ to: '/login' });
    },
  });

  return <form>{/* ... */}</form>;
}
```

## 🔍 Search

### Global Search

```tsx
import { useSearch } from '@melodiy/api/generated';
import { useDebounce } from '@melodiy/ui/hooks';

function GlobalSearch() {
  const [query, setQuery] = useState('');
  const debouncedQuery = useDebounce(query, 300);

  const { data: results, isLoading } = useSearch(
    { query: debouncedQuery },
    {
      query: {
        enabled: debouncedQuery.length > 0,
      },
    }
  );

  return (
    <div>
      <SearchInput value={query} onChange={setQuery} />
      {isLoading && <Spinner />}
      {results && (
        <SearchResults
          tracks={results.tracks}
          artists={results.artists}
          albums={results.albums}
          playlists={results.playlists}
        />
      )}
    </div>
  );
}
```

## 🎨 Advanced Patterns

### Optimistic Updates

```tsx
import { useUpdatePlaylist } from '@melodiy/api/generated';
import { useQueryClient } from '@tanstack/react-query';

function RenamePlaylist({ playlistId, currentName }) {
  const queryClient = useQueryClient();

  const { mutate: updatePlaylist } = useUpdatePlaylist({
    // Optimistic update
    onMutate: async (newData) => {
      await queryClient.cancelQueries(['getPlaylist', playlistId]);

      const previous = queryClient.getQueryData(['getPlaylist', playlistId]);

      queryClient.setQueryData(['getPlaylist', playlistId], (old: any) => ({
        ...old,
        name: newData.name,
      }));

      return { previous };
    },

    // Rollback on error
    onError: (err, variables, context) => {
      queryClient.setQueryData(
        ['getPlaylist', playlistId],
        context?.previous
      );
    },

    // Refetch on success
    onSettled: () => {
      queryClient.invalidateQueries(['getPlaylist', playlistId]);
    },
  });

  return <input onChange={(e) =>
    updatePlaylist({
      id: playlistId,
      data: { name: e.target.value },
    })
  } />;
}
```

### Dependent Queries

```tsx
import { useGetUser, useGetUserPlaylists } from '@melodiy/api/generated';

function UserProfile({ userId }) {
  // First query
  const { data: user } = useGetUser(userId);

  // Second query depends on first
  const { data: playlists } = useGetUserPlaylists(
    userId,
    {
      query: {
        enabled: !!user, // Only fetch if user exists
      },
    }
  );

  return <div>{/* ... */}</div>;
}
```

### Infinite Scroll

```tsx
import { useInfiniteQuery } from '@tanstack/react-query';
import { getTracks } from '@melodiy/api/generated';

function InfiniteTracksList() {
  const {
    data,
    fetchNextPage,
    hasNextPage,
    isLoading,
  } = useInfiniteQuery({
    queryKey: ['tracks'],
    queryFn: ({ pageParam = 0 }) =>
      getTracks({ offset: pageParam, limit: 20 }),
    getNextPageParam: (lastPage, pages) =>
      lastPage.hasMore ? pages.length * 20 : undefined,
  });

  return (
    <div>
      {data?.pages.map((page) =>
        page.tracks.map((track) => (
          <TrackItem key={track.id} track={track} />
        ))
      )}
      {hasNextPage && (
        <button onClick={() => fetchNextPage()}>
          Load More
        </button>
      )}
    </div>
  );
}
```

### Parallel Queries

```tsx
import {
  useGetTracks,
  useGetPlaylists,
  useGetAlbums,
} from '@melodiy/api/generated';

function Dashboard() {
  // All queries run in parallel
  const { data: tracks } = useGetTracks();
  const { data: playlists } = useGetPlaylists();
  const { data: albums } = useGetAlbums();

  return (
    <div>
      <RecentTracks tracks={tracks} />
      <PlaylistsSection playlists={playlists} />
      <AlbumsSection albums={albums} />
    </div>
  );
}
```

## 🎯 Type Safety Examples

### Using Generated Types

```tsx
import type {
  Track,
  Playlist,
  Album,
  Artist,
} from '@melodiy/api/generated';

// Type-safe function parameters
function formatTrackDuration(track: Track): string {
  return msToMinuteSeconds(track.duration);
}

// Type-safe React props
interface TrackCardProps {
  track: Track;
  onPlay: (track: Track) => void;
}

function TrackCard({ track, onPlay }: TrackCardProps) {
  return (
    <div onClick={() => onPlay(track)}>
      <h3>{track.name}</h3>
      <p>{track.artists.map(a => a.name).join(', ')}</p>
    </div>
  );
}
```

### Type Guards

```tsx
import type { SearchResult } from '@melodiy/api/generated';

function isTrack(result: SearchResult): result is Track {
  return 'duration' in result;
}

function isPlaylist(result: SearchResult): result is Playlist {
  return 'tracks' in result;
}

function renderResult(result: SearchResult) {
  if (isTrack(result)) {
    return <TrackCard track={result} />;
  }
  if (isPlaylist(result)) {
    return <PlaylistCard playlist={result} />;
  }
  // ...
}
```

---

**Pro Tips:**

1. **Always invalidate queries** after mutations to keep UI in sync
2. **Use enabled option** to control when queries run
3. **Leverage TypeScript** - let autocomplete guide you
4. **Check Network tab** to see actual API calls
5. **Use React Query DevTools** for debugging

For more patterns, see [React Query Documentation](https://tanstack.com/query/latest/docs/react/guides/queries)

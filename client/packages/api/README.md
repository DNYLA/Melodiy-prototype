# @melodiy/api

API client package for Melodiy with auto-generated TypeScript types and React Query hooks.

## 🚀 Quick Start

### Option 1: Use Generated API (Recommended)

```tsx
import { useGetTracks, useCreatePlaylist } from '@melodiy/api/generated';

function MyComponent() {
  const { data: tracks, isLoading } = useGetTracks();
  const { mutate: createPlaylist } = useCreatePlaylist();

  return <div>...</div>;
}
```

**See [ORVAL_SETUP.md](./ORVAL_SETUP.md) for complete setup guide**

### Option 2: Use Manual API

```tsx
import { fetchUserTracks, UpoloadTrack } from '@melodiy/api';

const tracks = await fetchUserTracks();
```

## 📦 What's Included

### Generated API (via Orval)

- ✅ **Fully typed** TypeScript interfaces from OpenAPI spec
- ✅ **React Query hooks** for all endpoints
- ✅ **Automatic caching** and refetching
- ✅ **Request cancellation** built-in
- ✅ **Type-safe** parameters and responses

Location: `src/generated/`

### Manual API

- ✅ Custom axios instance with auth interceptors
- ✅ Token refresh handling
- ✅ Legacy API functions

Location: `src/lib/`

## 🔧 Setup

### Initialize Axios

```tsx
import { initialiseAxios } from '@melodiy/api';

initialiseAxios('http://localhost:5000', accessToken);
```

### Generate Types from API

```bash
# Make sure backend is running first
pnpm generate
```

## 📚 Documentation

- **[ORVAL_SETUP.md](./ORVAL_SETUP.md)** - Complete Orval setup and configuration
- **[EXAMPLES.md](./EXAMPLES.md)** - Real-world usage examples

## 🏗️ Package Structure

```
@melodiy/api/
├── src/
│   ├── generated/          # Auto-generated (don't edit!)
│   │   ├── models/         # TypeScript types
│   │   ├── endpoints/      # React Query hooks
│   │   └── index.ts
│   ├── lib/                # Manual API functions
│   │   ├── auth.ts
│   │   ├── track.ts
│   │   ├── playlist.ts
│   │   └── ...
│   ├── axios.ts            # Axios instance with auth
│   └── index.ts            # Main exports
├── orval.config.ts         # Orval configuration
└── swagger.json            # OpenAPI spec (optional)
```

## 🔐 Authentication

The axios instance (`AXIOS`) automatically:
- Adds JWT token to all requests
- Refreshes expired tokens
- Handles 401 errors

```typescript
import { setAccessToken, resetAccessToken } from '@melodiy/api';

// Set token after login
setAccessToken('your-jwt-token');

// Clear token on logout
resetAccessToken();
```

## 📋 Available Scripts

```bash
# Generate API client from OpenAPI spec
pnpm generate

# Watch mode - auto-regenerate on API changes
pnpm generate:watch
```

## 🎯 Migration Guide

### Migrating from Manual to Generated

**Before:**
```tsx
import { fetchUserTracks } from '@melodiy/api';
import { useState, useEffect } from 'react';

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
}
```

**After:**
```tsx
import { useGetUserTracks } from '@melodiy/api/generated';

function Tracks() {
  const { data: tracks, isLoading } = useGetUserTracks();
}
```

## 🆚 When to Use What

### Use Generated API When:
- ✅ Building new features
- ✅ You want automatic types
- ✅ You need caching/refetching
- ✅ You want React Query benefits

### Use Manual API When:
- ✅ Working with legacy code
- ✅ Need special axios configuration
- ✅ Endpoint not in OpenAPI spec yet
- ✅ Complex file uploads/downloads

## 🔗 Related

- **[@melodiy/types](../types)** - Shared TypeScript types
- **[@melodiy/ui](../ui)** - UI components with hooks
- **[TanStack Query](https://tanstack.com/query)** - React Query docs

## 💡 Tips

1. **Regenerate after API changes**: Run `pnpm generate` when backend updates
2. **Use TypeScript**: Leverage autocomplete and type checking
3. **Check generated code**: Review `src/generated/` to understand what's available
4. **Both APIs work together**: Mix and match as needed

## 🐛 Troubleshooting

**"Cannot find module '@melodiy/api/generated'"**
→ Run `pnpm generate` first

**"ECONNREFUSED"**
→ Make sure backend API is running

**Types don't match API**
→ Regenerate: `rm -rf src/generated && pnpm generate`

See [ORVAL_SETUP.md](./ORVAL_SETUP.md#-troubleshooting) for more help.

---

**Ready to get started?** Check out [ORVAL_SETUP.md](./ORVAL_SETUP.md) for the complete guide!

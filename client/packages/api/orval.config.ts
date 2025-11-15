import { defineConfig } from 'orval';

export default defineConfig({
  melodiy: {
    input: {
      // Point to your .NET API's Swagger endpoint
      // When running locally: http://localhost:5000/swagger/v1/swagger.json
      // For now, we'll use a placeholder - update this to your actual API URL
      target: './swagger.json',
      // Alternative: Use the live API endpoint (uncomment when backend is running)
      // target: 'http://localhost:5000/swagger/v1/swagger.json',
    },
    output: {
      // Output configuration
      mode: 'tags-split', // Split by API tags for better organization
      target: './src/generated/endpoints',
      schemas: './src/generated/models',
      client: 'react-query', // Generate TanStack Query hooks
      mock: false, // Set to true if you want mock data
      clean: true, // Clean the output directory before generating
      prettier: true, // Format generated code with prettier

      override: {
        mutator: {
          // Use your custom axios instance with auth interceptors
          path: './src/axios.ts',
          name: 'AXIOS',
        },
        query: {
          // TanStack Query options
          useQuery: true,
          useMutation: true,
          signal: true, // Enable request cancellation
        },
      },
    },
    hooks: {
      // Lifecycle hooks for customization
      afterAllFilesWrite: 'prettier --write',
    },
  },
});

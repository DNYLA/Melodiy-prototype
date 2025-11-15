using Melodiy.Integrations.Local;

namespace Melodiy.Integrations;

using Melodiy.Integrations.Common.File;
using Melodiy.Integrations.Common.Search;
using Melodiy.Integrations.Common.Stream;
using Melodiy.Integrations.Minio;
using Melodiy.Integrations.Spotify;
using Melodiy.Integrations.Supabasee;
using Melodiy.Integrations.Youtube;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

public static class DependencyInjection
{
    public static IServiceCollection RegisterFileRepository(this IServiceCollection services, ConfigurationManager configuration)
    {
        // Storage Priority:
        // 1. Supabase (cloud storage) - if configured
        // 2. MinIO (local S3-compatible storage) - DEFAULT
        //    a. Aspire-managed (auto-detected via connection string)
        //    b. Manually configured (via appsettings.json)

        // Check for Supabase configuration (cloud storage option)
        if (configuration.GetSection(SupabaseSettings.SectionName).GetChildren().Any())
        {
            return services.AddSupabaseFileRepository(configuration);
        }

        // Check if MinIO is available via Aspire service discovery (connection string injected automatically)
        var aspireMinioConnection = configuration.GetConnectionString("minio");
        if (!string.IsNullOrWhiteSpace(aspireMinioConnection))
        {
            return services.AddMinioFileRepositoryFromAspire(aspireMinioConnection);
        }

        // Check for manual MinIO configuration in appsettings.json
        if (configuration.GetSection(MinioSettings.SectionName).GetChildren().Any())
        {
            return services.AddMinioFileRepository(configuration);
        }

        // Default to MinIO with default settings (localhost:9000)
        // MinIO is the local storage solution - no legacy filesystem fallback
        return services.AddDefaultMinioFileProvider();
    }

    public static IServiceCollection RegisterSearchProvider(this IServiceCollection services, ConfigurationManager configuration)
    {
        if (configuration.GetSection(SpotifySettings.SectionName).GetChildren().Any())
        {
            return services.AddSpotifyProvider(configuration);
        }

        return services.AddDefaultSearchProvider();
    }

    public static IServiceCollection RegisterStreamProvider(this IServiceCollection services, ConfigurationManager configuration)
    {
        //TODO: Add configs/settings to get preferred stream provider;
        return services.AddScoped<IStreamProvider, YoutubeStreamProvider>();
    }

    public static void InitialiseFileRepository(this WebApplication app)
    {
        using var serviceScope = app.Services.CreateScope();
        var storageProvider = serviceScope.ServiceProvider.GetRequiredService<IFileRepository>();
        storageProvider.Initialise();
    }

    private static IServiceCollection AddSupabaseFileRepository(
        this IServiceCollection services,
        ConfigurationManager configuration)
    {
        var supabaseSettings = new SupabaseSettings();
        configuration.Bind(SupabaseSettings.SectionName, supabaseSettings);
        Supabase.SupabaseOptions options = new()
        {
            AutoRefreshToken = true,
            AutoConnectRealtime = true,
        };

        services.AddSingleton(Options.Create(supabaseSettings));
        services.AddSingleton(
            provider => new Supabase.Client(supabaseSettings.Url, supabaseSettings.ServiceRole, options));
        services.AddScoped<IFileRepository, SupabaseFileRepository>();

        return services;
    }

    private static IServiceCollection AddSpotifyProvider(this IServiceCollection services, ConfigurationManager configuration)
    {
        var spotifySettings = new SpotifySettings();
        configuration.Bind(SpotifySettings.SectionName, spotifySettings);

        if (string.IsNullOrWhiteSpace(spotifySettings.ClientSecret) ||
            string.IsNullOrWhiteSpace(spotifySettings.ClientId))
        {
            services.AddDefaultSearchProvider();
            return services;
        }

        services.AddSingleton(Options.Create(spotifySettings));
        services.AddScoped<ISearchProvider, SpotifySearchProvider>();

        return services;
    }

    private static IServiceCollection AddDefaultSearchProvider(this IServiceCollection services)
    {
        services.AddScoped<ISearchProvider, EmptySearchProvider>();
        return services;
    }

    private static IServiceCollection AddDefaultMinioFileProvider(this IServiceCollection services)
    {
        // Default MinIO settings for local development
        var defaultSettings = new MinioSettings
        {
            Endpoint = "localhost:9000",
            AccessKey = "melodiy",
            SecretKey = "melodiy123",
            UseSSL = false,
            PublicEndpoint = "http://localhost:9000"
        };

        services.AddSingleton(Options.Create(defaultSettings));

        services.AddMinio(configureClient => configureClient
            .WithEndpoint(defaultSettings.Endpoint)
            .WithCredentials(defaultSettings.AccessKey, defaultSettings.SecretKey)
            .WithSSL(defaultSettings.UseSSL)
            .Build());

        services.AddScoped<IFileRepository, MinioFileRepository>();

        services.AddHealthChecks()
            .AddCheck<MinioHealthCheck>("minio", tags: new[] { "ready", "storage" });

        return services;
    }


}
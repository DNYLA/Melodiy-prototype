namespace Melodiy.Integrations.Minio;

using Melodiy.Integrations.Common.File;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Minio;

public static class MinioExtensions
{
    /// <summary>
    /// Adds MinIO file repository with .NET Aspire support
    /// </summary>
    public static IServiceCollection AddMinioFileRepository(
        this IServiceCollection services,
        ConfigurationManager configuration)
    {
        var minioSettings = new MinioSettings();
        configuration.Bind(MinioSettings.SectionName, minioSettings);

        // Register settings
        services.AddSingleton(Options.Create(minioSettings));

        // Register MinIO client
        services.AddMinio(configureClient => configureClient
            .WithEndpoint(minioSettings.Endpoint)
            .WithCredentials(minioSettings.AccessKey, minioSettings.SecretKey)
            .WithSSL(minioSettings.UseSSL)
            .Build());

        // Register file repository
        services.AddScoped<IFileRepository, MinioFileRepository>();

        // Add health check for MinIO
        services.AddHealthChecks()
            .AddCheck<MinioHealthCheck>("minio", tags: new[] { "ready", "storage" });

        return services;
    }

    /// <summary>
    /// Adds MinIO file repository with connection string from Aspire service discovery
    /// Connection string format: scheme://endpoint or just endpoint:port
    /// </summary>
    public static IServiceCollection AddMinioFileRepositoryFromAspire(
        this IServiceCollection services,
        string connectionString)
    {
        // Parse Aspire-provided connection string
        // Aspire typically provides: "minio:9000" or "localhost:9000" for MinIO endpoint
        var endpoint = connectionString
            .Replace("http://", "")
            .Replace("https://", "")
            .Replace("minio://", "");

        // Create MinIO settings from Aspire connection
        // Aspire AppHost sets these credentials in the container
        var settings = new MinioSettings
        {
            Endpoint = endpoint,
            AccessKey = "melodiy",      // Matches AppHost configuration
            SecretKey = "melodiy123",   // Matches AppHost configuration
            UseSSL = false,             // Internal Aspire communication uses HTTP
            PublicEndpoint = $"http://{endpoint}" // Internal endpoint
        };

        services.AddSingleton(Options.Create(settings));

        // Register MinIO client with parsed settings
        services.AddMinio(configureClient => configureClient
            .WithEndpoint(settings.Endpoint)
            .WithCredentials(settings.AccessKey, settings.SecretKey)
            .WithSSL(settings.UseSSL)
            .Build());

        // Register file repository
        services.AddScoped<IFileRepository, MinioFileRepository>();

        // Add health check for MinIO
        services.AddHealthChecks()
            .AddCheck<MinioHealthCheck>("minio", tags: new[] { "ready", "storage" });

        return services;
    }
}

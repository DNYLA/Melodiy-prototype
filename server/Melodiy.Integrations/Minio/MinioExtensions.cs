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
    /// Adds MinIO file repository with connection string from Aspire
    /// </summary>
    public static IServiceCollection AddMinioFileRepositoryFromAspire(
        this IServiceCollection services,
        string connectionName = "minio")
    {
        // Aspire will inject the connection string via environment variables
        // Format: minio://accesskey:secretkey@host:port

        services.AddMinio(connectionName);
        services.AddScoped<IFileRepository, MinioFileRepository>();

        services.AddHealthChecks()
            .AddCheck<MinioHealthCheck>("minio", tags: new[] { "ready", "storage" });

        return services;
    }
}

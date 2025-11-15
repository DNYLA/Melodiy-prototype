namespace Melodiy.Features.Common.Extensions;

using Melodiy.Features.Common.Services;

using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Dependency injection extensions for HashId service
/// </summary>
public static class HashIdServiceExtensions
{
    /// <summary>
    /// Registers HashId services with the DI container
    /// </summary>
    public static IServiceCollection AddHashIdService(this IServiceCollection services)
    {
        services.AddSingleton<IHashIdService, HashIdService>();

        // Set up the static service for extension methods
        var serviceProvider = services.BuildServiceProvider();
        var hashIdService = serviceProvider.GetRequiredService<IHashIdService>();
        HashIdExtensions.SetHashIdService(hashIdService);

        return services;
    }
}

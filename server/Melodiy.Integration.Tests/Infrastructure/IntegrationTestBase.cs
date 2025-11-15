namespace Melodiy.Integration.Tests.Infrastructure;

using Melodiy.Features.Common.Context;

using System.Net.Http.Headers;

using Xunit;

/// <summary>
/// Base class for integration tests
/// Provides common setup and helper methods
/// </summary>
public abstract class IntegrationTestBase : IClassFixture<IntegrationTestWebAppFactory>
{
    protected readonly IntegrationTestWebAppFactory Factory;
    protected readonly HttpClient Client;

    protected IntegrationTestBase(IntegrationTestWebAppFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
    }

    /// <summary>
    /// Helper method to execute database operations
    /// </summary>
    protected async Task ExecuteDbAsync(Func<MelodiyDbContext, Task> action)
    {
        await Factory.ExecuteDbContextAsync(action);
    }

    /// <summary>
    /// Helper method to execute database queries
    /// </summary>
    protected async Task<T> ExecuteDbAsync<T>(Func<MelodiyDbContext, Task<T>> func)
    {
        return await Factory.ExecuteDbContextAsync(func);
    }

    /// <summary>
    /// Helper method to add authentication header to HTTP client
    /// </summary>
    protected void SetAuthorizationHeader(string token)
    {
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    /// <summary>
    /// Helper method to clear authentication header
    /// </summary>
    protected void ClearAuthorizationHeader()
    {
        Client.DefaultRequestHeaders.Authorization = null;
    }
}

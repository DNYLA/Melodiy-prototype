namespace Melodiy.Integration.Tests.Infrastructure;

using Melodiy.Features.Common.Context;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Testcontainers.PostgreSql;

using Xunit;

/// <summary>
/// Custom WebApplicationFactory that uses TestContainers for PostgreSQL
/// This provides a real database for integration testing
/// </summary>
public class IntegrationTestWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _dbContainer;

    public IntegrationTestWebAppFactory()
    {
        // Create a PostgreSQL container for testing
        _dbContainer = new PostgreSqlBuilder()
            .WithImage("postgres:16-alpine")
            .WithDatabase("melodiy_test")
            .WithUsername("test")
            .WithPassword("test")
            .WithCleanUp(true)
            .Build();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remove the existing DbContext configuration
            services.RemoveAll<DbContextOptions<MelodiyDbContext>>();
            services.RemoveAll<MelodiyDbContext>();

            // Add DbContext with TestContainers connection string
            services.AddDbContext<MelodiyDbContext>(options =>
            {
                options.UseNpgsql(_dbContainer.GetConnectionString());
            });

            // Build the service provider
            var serviceProvider = services.BuildServiceProvider();

            // Create the database and run migrations
            using var scope = serviceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<MelodiyDbContext>();
            db.Database.Migrate();
        });
    }

    public async Task InitializeAsync()
    {
        // Start the PostgreSQL container
        await _dbContainer.StartAsync();
    }

    public new async Task DisposeAsync()
    {
        // Stop and cleanup the PostgreSQL container
        await _dbContainer.StopAsync();
        await _dbContainer.DisposeAsync();
    }

    /// <summary>
    /// Helper method to execute actions within a scoped database context
    /// </summary>
    public async Task ExecuteDbContextAsync(Func<MelodiyDbContext, Task> action)
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<MelodiyDbContext>();
        await action(dbContext);
    }

    /// <summary>
    /// Helper method to execute functions within a scoped database context
    /// </summary>
    public async Task<T> ExecuteDbContextAsync<T>(Func<MelodiyDbContext, Task<T>> action)
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<MelodiyDbContext>();
        return await action(dbContext);
    }
}

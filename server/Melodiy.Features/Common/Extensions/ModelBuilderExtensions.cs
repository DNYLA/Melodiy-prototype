namespace Melodiy.Features.Common.Extensions;

using Melodiy.Features.Common.Context.Entities;
using Melodiy.Features.Common.ValueGenerators;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

/// <summary>
/// Extension methods for ModelBuilder configuration
/// </summary>
public static class ModelBuilderExtensions
{
    /// <summary>
    /// Configures all entities inheriting from BaseEntity to use random ID generation
    /// </summary>
    /// <param name="modelBuilder">The ModelBuilder instance</param>
    /// <param name="useCollisionRetry">If true, uses collision detection (slower but safer). Default: false</param>
    public static ModelBuilder UseRandomIds(this ModelBuilder modelBuilder, bool useCollisionRetry = false)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            // Only apply to entities inheriting from BaseEntity
            if (typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
            {
                ConfigureRandomId(modelBuilder, entityType, useCollisionRetry);
            }
        }

        return modelBuilder;
    }

    /// <summary>
    /// Configures random ID generation for specific entity types
    /// </summary>
    public static ModelBuilder UseRandomIdsFor<TEntity>(this ModelBuilder modelBuilder, bool useCollisionRetry = false)
        where TEntity : BaseEntity
    {
        var entityType = modelBuilder.Model.FindEntityType(typeof(TEntity));
        if (entityType != null)
        {
            ConfigureRandomId(modelBuilder, entityType, useCollisionRetry);
        }

        return modelBuilder;
    }

    private static void ConfigureRandomId(ModelBuilder modelBuilder, IMutableEntityType entityType, bool useCollisionRetry)
    {
        var idProperty = entityType.FindProperty(nameof(BaseEntity.Id));

        if (idProperty == null)
            return;

        // Remove auto-increment behavior
        idProperty.ValueGenerated = Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.OnAdd;

        // Set custom value generator
        if (useCollisionRetry)
        {
            idProperty.SetValueGeneratorFactory((property, entity) =>
                new CollisionRetryValueGenerator());
        }
        else
        {
            idProperty.SetValueGeneratorFactory((property, entity) =>
                new SecureRandomIdValueGenerator());
        }
    }

    /// <summary>
    /// Configures specific ID range for random generation
    /// </summary>
    public static ModelBuilder UseRandomIds(
        this ModelBuilder modelBuilder,
        int minValue,
        int maxValue,
        bool useCollisionRetry = false)
    {
        // TODO: Create configurable value generator if needed
        // For now, modify the value generator classes directly
        return modelBuilder.UseRandomIds(useCollisionRetry);
    }
}

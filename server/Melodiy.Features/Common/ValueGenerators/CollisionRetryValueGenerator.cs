namespace Melodiy.Features.Common.ValueGenerators;

using System.Security.Cryptography;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.ValueGeneration;

/// <summary>
/// Generates random IDs with automatic retry on collision
/// Prevents duplicate key violations
/// </summary>
public class CollisionRetryValueGenerator : ValueGenerator<int>
{
    private const int MinValue = 100_000;
    private const int MaxValue = 99_999_999;
    private const int MaxRetries = 10;

    public override bool GeneratesTemporaryValues => false;

    public override int Next(EntityEntry entry)
    {
        var context = entry.Context as DbContext;
        var entityType = entry.Metadata.ClrType;

        for (int attempt = 0; attempt < MaxRetries; attempt++)
        {
            var range = MaxValue - MinValue + 1;
            var candidateId = MinValue + RandomNumberGenerator.GetInt32(range);

            // Check if ID already exists
            var exists = context?.Find(entityType, candidateId) != null;

            if (!exists)
                return candidateId;
        }

        // Fallback: If all retries fail, throw
        throw new InvalidOperationException(
            $"Failed to generate unique ID after {MaxRetries} attempts. " +
            "Consider increasing the ID range or using a different generation strategy.");
    }
}

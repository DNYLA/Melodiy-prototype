namespace Melodiy.Features.Common.ValueGenerators;

using System.Security.Cryptography;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.ValueGeneration;

/// <summary>
/// Generates random IDs with automatic retry on collision (like Tidal)
/// Prevents duplicate key violations
/// Range: 1000000 to 99999999 (7-8 digit IDs)
/// </summary>
public class CollisionRetryValueGenerator : ValueGenerator<int>
{
    private const int MinValue = 1_000_000;      // 7 digits minimum
    private const int MaxValue = 99_999_999;     // 8 digits maximum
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

namespace Melodiy.Features.Common.ValueGenerators;

using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.ValueGeneration;

/// <summary>
/// Generates random 6-8 digit integer IDs for entities
/// Range: 100000 to 99999999
/// </summary>
public class RandomIdValueGenerator : ValueGenerator<int>
{
    private static readonly Random _random = new();
    private static readonly object _lock = new();

    // Generate IDs between 1,000,000 and 99,999,999 (7-8 digits, like Tidal)
    private const int MinValue = 1_000_000;      // 7 digits minimum
    private const int MaxValue = 99_999_999;     // 8 digits maximum

    public override bool GeneratesTemporaryValues => false;

    public override int Next(EntityEntry entry)
    {
        lock (_lock)
        {
            return _random.Next(MinValue, MaxValue + 1);
        }
    }
}

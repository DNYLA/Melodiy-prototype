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

    // Generate IDs between 100,000 and 99,999,999 (6-8 digits)
    private const int MinValue = 100_000;
    private const int MaxValue = 99_999_999;

    public override bool GeneratesTemporaryValues => false;

    public override int Next(EntityEntry entry)
    {
        lock (_lock)
        {
            return _random.Next(MinValue, MaxValue + 1);
        }
    }
}

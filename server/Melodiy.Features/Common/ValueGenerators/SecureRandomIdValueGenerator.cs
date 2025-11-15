namespace Melodiy.Features.Common.ValueGenerators;

using System.Security.Cryptography;

using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.ValueGeneration;

/// <summary>
/// Generates cryptographically secure random 7-8 digit integer IDs (like Tidal)
/// More secure than Random but slightly slower
/// Range: 1000000 to 99999999
/// </summary>
public class SecureRandomIdValueGenerator : ValueGenerator<int>
{
    private const int MinValue = 1_000_000;      // 7 digits minimum
    private const int MaxValue = 99_999_999;     // 8 digits maximum

    public override bool GeneratesTemporaryValues => false;

    public override int Next(EntityEntry entry)
    {
        var range = MaxValue - MinValue + 1;
        return MinValue + RandomNumberGenerator.GetInt32(range);
    }
}

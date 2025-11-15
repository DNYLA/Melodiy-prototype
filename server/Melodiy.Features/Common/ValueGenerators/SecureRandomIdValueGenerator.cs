namespace Melodiy.Features.Common.ValueGenerators;

using System.Security.Cryptography;

using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.ValueGeneration;

/// <summary>
/// Generates cryptographically secure random 6-8 digit integer IDs
/// More secure than Random but slightly slower
/// Range: 100000 to 99999999
/// </summary>
public class SecureRandomIdValueGenerator : ValueGenerator<int>
{
    private const int MinValue = 100_000;
    private const int MaxValue = 99_999_999;

    public override bool GeneratesTemporaryValues => false;

    public override int Next(EntityEntry entry)
    {
        var range = MaxValue - MinValue + 1;
        return MinValue + RandomNumberGenerator.GetInt32(range);
    }
}

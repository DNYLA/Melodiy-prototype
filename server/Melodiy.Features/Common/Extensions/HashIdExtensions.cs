namespace Melodiy.Features.Common.Extensions;

using Melodiy.Features.Common.Context.Entities;
using Melodiy.Features.Common.Services;

/// <summary>
/// Extension methods for encoding entity IDs as HashIds
/// </summary>
public static class HashIdExtensions
{
    private static IHashIdService? _hashIdService;

    /// <summary>
    /// Sets the HashId service instance (called during DI setup)
    /// </summary>
    internal static void SetHashIdService(IHashIdService hashIdService)
    {
        _hashIdService = hashIdService;
    }

    /// <summary>
    /// Gets the HashId representation of an entity's ID
    /// </summary>
    public static string GetHashId(this BaseEntity entity)
    {
        if (_hashIdService == null)
            throw new InvalidOperationException("HashIdService not initialized. Ensure services are registered.");

        return _hashIdService.Encode(entity.Id);
    }

    /// <summary>
    /// Encodes an integer ID to a HashId string
    /// </summary>
    public static string ToHashId(this int id, IHashIdService hashIdService)
    {
        return hashIdService.Encode(id);
    }

    /// <summary>
    /// Encodes an integer ID to a HashId string using the global service
    /// </summary>
    public static string ToHashId(this int id)
    {
        if (_hashIdService == null)
            throw new InvalidOperationException("HashIdService not initialized. Ensure services are registered.");

        return _hashIdService.Encode(id);
    }

    /// <summary>
    /// Decodes a HashId string to an integer ID
    /// </summary>
    public static int? FromHashId(this string hashId, IHashIdService hashIdService)
    {
        return hashIdService.Decode(hashId);
    }
}

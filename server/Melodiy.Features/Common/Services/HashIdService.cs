namespace Melodiy.Features.Common.Services;

using HashidsNet;

using Microsoft.Extensions.Configuration;

/// <summary>
/// Implementation of HashId encoding/decoding using Hashids.net
/// </summary>
public sealed class HashIdService : IHashIdService
{
    private readonly Hashids _hashids;

    public HashIdService(IConfiguration configuration)
    {
        // Read salt from configuration, fallback to a default (should be in appsettings.json)
        var salt = configuration["HashIds:Salt"] ?? "melodiy-default-salt-change-in-production";
        var minLength = configuration.GetValue<int>("HashIds:MinLength", 8);
        var alphabet = configuration["HashIds:Alphabet"] ?? "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ1234567890";

        _hashids = new Hashids(salt, minLength, alphabet);
    }

    public string Encode(int id)
    {
        return _hashids.Encode(id);
    }

    public string Encode(params int[] ids)
    {
        return _hashids.Encode(ids);
    }

    public int? Decode(string hash)
    {
        if (string.IsNullOrWhiteSpace(hash))
            return null;

        var decoded = _hashids.Decode(hash);
        return decoded.Length > 0 ? decoded[0] : null;
    }

    public int[] DecodeMultiple(string hash)
    {
        if (string.IsNullOrWhiteSpace(hash))
            return Array.Empty<int>();

        return _hashids.Decode(hash);
    }

    public bool TryDecode(string hash, out int id)
    {
        id = 0;

        if (string.IsNullOrWhiteSpace(hash))
            return false;

        var decoded = _hashids.Decode(hash);

        if (decoded.Length == 0)
            return false;

        id = decoded[0];
        return true;
    }
}

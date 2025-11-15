namespace Melodiy.Features.Common.Services;

/// <summary>
/// Service for encoding/decoding integer IDs to/from short alphanumeric strings
/// </summary>
public interface IHashIdService
{
    /// <summary>
    /// Encodes an integer ID to a HashId string
    /// </summary>
    /// <param name="id">The integer ID to encode</param>
    /// <returns>Encoded HashId string (e.g., "aB3xK9qL")</returns>
    string Encode(int id);

    /// <summary>
    /// Encodes multiple integer IDs to a single HashId string
    /// </summary>
    string Encode(params int[] ids);

    /// <summary>
    /// Decodes a HashId string back to an integer ID
    /// </summary>
    /// <param name="hash">The HashId string to decode</param>
    /// <returns>The original integer ID, or null if invalid</returns>
    int? Decode(string hash);

    /// <summary>
    /// Decodes a HashId string back to multiple integer IDs
    /// </summary>
    int[] DecodeMultiple(string hash);

    /// <summary>
    /// Tries to decode a HashId string
    /// </summary>
    bool TryDecode(string hash, out int id);
}

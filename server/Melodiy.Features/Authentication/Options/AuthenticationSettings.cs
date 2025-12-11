namespace Melodiy.Features.Authentication.Options;

public sealed class AuthenticationSettings
{
    public const string SectionName = "Authentication";

    public const string Issuer = "Melodiy";

    public const string Audience = "Melodiy";

    public const int ExpiryMinutesJwt = 10;

    public const int ExpiryDaysRefresh = 7;

    public required string Secret { get; init; }
}

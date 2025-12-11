namespace Melodiy.Features.Authentication.Contracts.Models;

public sealed class RefreshTokenModel
{
    public required string Token { get; set; }

    public DateTime Expires { get; set; }
}

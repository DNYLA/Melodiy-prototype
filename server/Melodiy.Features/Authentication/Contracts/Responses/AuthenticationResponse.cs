namespace Melodiy.Features.Authentication.Contracts.Responses;

public sealed class AuthenticationResponse
{
    public required UserViewModel User { get; set; }

    public required string AccessToken { get; set; }
}

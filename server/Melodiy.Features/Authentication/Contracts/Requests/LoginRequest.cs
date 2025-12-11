namespace Melodiy.Features.Authentication.Contracts.Requests;

public sealed class LoginRequest
{
    public string? Username { get; set; }

    public string? Password { get; set; }

    public string? UserAgent { get; set; }
}

namespace Melodiy.Features.Authentication;

using System.Net;

using Melodiy.Features.Authentication.Models;
using Melodiy.Features.Common.Exceptions;
using Melodiy.Features.User;
using Melodiy.Features.User.Entities;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/auth")]
public sealed class AuthenticationController(IAuthenticationService authenticationService, IUserService userService)
    : ControllerBase
{
    [HttpPost("info")]
    public async Task<ActionResult<AuthenticationInfoResponse>> GetLoginInfo(AuthenticationInfoRequest authInfoRequest)
    {
        var response = await authenticationService.CreateSrpSession(authInfoRequest.Username);

        return response;
    }

    [HttpPost]
    public async Task<ActionResult<AuthenticationResultViewModel>> ValidateAuth(
        AuthenticationRequestModel authRequestModel)
    {
        var response = await authenticationService.ValidateAuth(authRequestModel);
        SetRefreshToken(response.RefreshToken);

        return new AuthenticationResultViewModel
        {
            User = response.User,
            ServerProof = response.ServerProof,
            AccessToken = response.AccessToken
        };
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthenticationResultViewModel>> Register(RegisterRequestModel registerRequestModel)
    {
        var response = await authenticationService.Register(registerRequestModel, Role.User);
        SetRefreshToken(response.RefreshToken);

        return Ok(new AuthenticationResultViewModel
        {
            User = response.User,
            AccessToken = response.AccessToken
        });
    }

    [Authorize]
    [HttpPost("key")]
    public async Task<ActionResult> CreateKey(CreateKeyRequestModel createKeyRequestModel)
    {

        var user = await userService.GetUserDetails();

        if (user == null)
        {
            return Ok(); //Bad JWT Token? don't want the potential hacker to know it wasn't created?
        }

        await authenticationService.CreateKey(createKeyRequestModel, user);
        return Ok();

    }

    [Authorize]
    [HttpGet("keys")]
    public async Task<ActionResult<List<UserKeyModel>>> GetKeys()
    {
        var user = await userService.GetUserDetails();
        if (user == null)
        {
            return Unauthorized();
        }

        return await authenticationService.GetKeys(user.Id);
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task Logout()
    {
        var user = await userService.GetUserDetails();
        var refreshToken = Request.Cookies["refreshToken"];

        if (user == null)
        {
            throw new ApiException(HttpStatusCode.Unauthorized);
        }

        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            // Still expire cookie even if token is missing
            ExpireCookie();
        }
        else
        {
            // Remove refresh token from database
            await authenticationService.RemoveRefreshToken(refreshToken, user.Id);
            // Expire the cookie
            ExpireCookie();
        }
    }

    [HttpGet("refresh_token")]
    public async Task<ActionResult<AuthenticationResultViewModel>> RefreshToken()
    {
        var refreshToken = Request.Cookies["refreshToken"];
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            ExpireCookie();
            throw new ApiException(HttpStatusCode.Unauthorized);
        }

        try
        {
            var response = await authenticationService.RefreshToken(refreshToken);
            SetRefreshToken(response.RefreshToken);

            return new AuthenticationResultViewModel
            {
                User = response.User,
                AccessToken = response.AccessToken
            };
        }
        catch (Exception ex)
        {
            //TODO: Log
            ExpireCookie();
            throw new ApiException(HttpStatusCode.Unauthorized);
        }
    }

    private void SetRefreshToken(RefreshTokenModel token)
    {
        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,          // Prevents JavaScript access (XSS protection)
            Secure = true,            // Only send over HTTPS
            SameSite = SameSiteMode.Strict,  // CSRF protection
            Expires = token.Expires
        };

        Response.Cookies.Append("refreshToken", token.Token, cookieOptions);
    }

    private void ExpireCookie()
    {
        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = DateTime.UtcNow.AddDays(-1)
        };

        Response.Cookies.Append("refreshToken", string.Empty, cookieOptions);
    }
}
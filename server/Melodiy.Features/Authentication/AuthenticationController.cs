namespace Melodiy.Features.Authentication;

using Melodiy.Features.Authentication.Contracts.Models;
using Melodiy.Features.Authentication.Contracts.Requests;
using Melodiy.Features.Authentication.Contracts.Responses;
using Melodiy.Features.Common;
using Melodiy.Features.Common.Exceptions;
using Melodiy.Features.User.Enums;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using System.Net;

[ApiController]
[Route("api/auth")]
public class AuthenticationController : BaseController
{
    [HttpPost("login")]
    public async Task<ActionResult<AuthenticationResponse>> Login(LoginRequest loginRequestModel)
    {
        var response = await authenticationService.ValidateLogin(loginRequestModel);
        SetRefreshToken(response.RefreshToken);

        return new AuthenticationResponse
        {
            User = response.User,
            AccessToken = response.AccessToken
        };
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthenticationResponse>> Register(RegisterRequest registerRequestModel)
    {
        var response = await authenticationService.Register(registerRequestModel, UserRole.Default);
        SetRefreshToken(response.RefreshToken);

        return Ok(new AuthenticationResponse
        {
            User = response.User,
            AccessToken = response.AccessToken
        });
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task Logout()
    {
        var userId = GetCurrentUserId()!;
        var refreshToken = Request.Cookies["refreshToken"];

        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            ExpireCookie();
        }
        else
        {
            await authenticationService.RemoveRefreshToken(refreshToken, userId);
        }
    }

    [HttpGet("refresh_token")]
    public async Task<ActionResult<AuthenticationResponse>> RefreshToken()
    {
        //TODO: This is copied from the V2 code just realised no real validation is being done for the refreshToken so anyone can send in refreshToken and get back a valid accessToken :O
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
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
            Expires = token.Expires
        };

        Response.Cookies.Append("refreshToken", token.Token, cookieOptions);
    }
}

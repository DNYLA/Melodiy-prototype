namespace Melodiy.Features.Common;

using System.Net;
using System.Security.Claims;

using Melodiy.Features.Common.Exceptions;
using Melodiy.Features.User;
using Melodiy.Features.User.Entities;

using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Base controller providing common functionality for all API controllers.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public abstract class BaseController : ControllerBase
{
    /// <summary>
    /// Gets the current authenticated user's ID from the JWT token claims.
    /// </summary>
    /// <returns>User ID if authenticated, null otherwise.</returns>
    protected int? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userIdClaim))
        {
            return null;
        }

        return int.TryParse(userIdClaim, out var userId) ? userId : null;
    }

    /// <summary>
    /// Gets the current authenticated user's details.
    /// Throws Unauthorized exception if user is not authenticated.
    /// </summary>
    /// <param name="userService">The user service to retrieve user details.</param>
    /// <returns>The authenticated user's details.</returns>
    /// <exception cref="ApiException">Thrown when user is not authenticated.</exception>
    protected async Task<UserDetails> GetCurrentUserAsync(IUserService userService)
    {
        var user = await userService.GetUserDetails();

        if (user == null)
        {
            throw new ApiException(HttpStatusCode.Unauthorized, "User is not authenticated");
        }

        return user;
    }

    /// <summary>
    /// Gets the current authenticated user's details, or null if not authenticated.
    /// Use this for optional authentication scenarios.
    /// </summary>
    /// <param name="userService">The user service to retrieve user details.</param>
    /// <returns>The authenticated user's details, or null.</returns>
    protected async Task<UserDetails?> GetCurrentUserOrDefaultAsync(IUserService userService)
    {
        return await userService.GetUserDetails();
    }

    /// <summary>
    /// Creates a standardized NotFound response.
    /// </summary>
    /// <param name="message">The error message.</param>
    protected ActionResult NotFoundWithMessage(string message)
    {
        throw new ApiException(HttpStatusCode.NotFound, message);
    }

    /// <summary>
    /// Creates a standardized BadRequest response.
    /// </summary>
    /// <param name="message">The error message.</param>
    protected ActionResult BadRequestWithMessage(string message)
    {
        throw new ApiException(HttpStatusCode.BadRequest, message);
    }
}

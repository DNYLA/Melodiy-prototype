namespace Melodiy.Features.Common;

using Melodiy.Features.Common.Exceptions;

using Microsoft.AspNetCore.Mvc;

using System.Net;
using System.Security.Claims;

/// <summary>
/// Base controller providing common functionality for all API controllers.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public abstract class BaseController : ControllerBase
{
    private const string DefaultNotFoundMessage = "The requested resource was not found.";
    private const string DefaultBadRequestMessage = "The request was invalid.";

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
    /// Creates a standardized NotFound response.
    /// </summary>
    /// <param name="message">The error message.</param>
    protected ActionResult NotFound(string? message = null)
    {
        throw new ApiException(HttpStatusCode.NotFound, message ?? DefaultNotFoundMessage);
    }

    /// <summary>
    /// Creates a standardized BadRequest response.
    /// </summary>
    /// <param name="message">The error message.</param>
    protected ActionResult BadRequest(string? message = null)
    {
        throw new ApiException(HttpStatusCode.BadRequest, message ?? DefaultBadRequestMessage);
    }
}

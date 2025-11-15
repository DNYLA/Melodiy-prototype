namespace Melodiy.Features.Common.Extensions;

using Melodiy.Features.User.Entities;

using Microsoft.AspNetCore.Http;

/// <summary>
/// Extension methods for HttpContext to simplify access to common data.
/// </summary>
public static class HttpContextExtensions
{
    /// <summary>
    /// Gets the current authenticated user from HttpContext.
    /// This user was injected by the RequireUserAttribute filter.
    /// </summary>
    /// <param name="context">The HttpContext.</param>
    /// <returns>The current authenticated user.</returns>
    /// <exception cref="InvalidOperationException">Thrown if the user is not found in HttpContext.</exception>
    public static UserDetails GetCurrentUser(this HttpContext context)
    {
        if (context.Items.TryGetValue("CurrentUser", out var user) && user is UserDetails userDetails)
        {
            return userDetails;
        }

        throw new InvalidOperationException(
            "Current user not found in HttpContext. Ensure the action is decorated with [RequireUser] attribute.");
    }

    /// <summary>
    /// Tries to get the current authenticated user from HttpContext.
    /// Returns null if user is not found.
    /// </summary>
    /// <param name="context">The HttpContext.</param>
    /// <returns>The current authenticated user, or null if not found.</returns>
    public static UserDetails? TryGetCurrentUser(this HttpContext context)
    {
        if (context.Items.TryGetValue("CurrentUser", out var user) && user is UserDetails userDetails)
        {
            return userDetails;
        }

        return null;
    }
}

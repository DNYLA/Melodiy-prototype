namespace Melodiy.Features.Common.Filters;

using System.Net;

using Melodiy.Features.Common.Exceptions;
using Melodiy.Features.User;
using Melodiy.Features.User.Entities;

using Microsoft.AspNetCore.Mvc.Filters;

/// <summary>
/// Action filter that ensures a user is authenticated and injects UserDetails into HttpContext.
/// Use this attribute on controller actions that require an authenticated user.
/// Access the user via HttpContext.Items["CurrentUser"] or use the extension method GetCurrentUser().
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false)]
public sealed class RequireUserAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var userService = context.HttpContext.RequestServices.GetService<IUserService>();

        if (userService == null)
        {
            throw new InvalidOperationException("IUserService is not registered in DI container");
        }

        var user = await userService.GetUserDetails();

        if (user == null)
        {
            throw new ApiException(HttpStatusCode.Unauthorized, "User is not authenticated");
        }

        // Store user in HttpContext for easy access in controller actions
        context.HttpContext.Items["CurrentUser"] = user;

        await next();
    }
}

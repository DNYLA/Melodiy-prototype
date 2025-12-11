using System.Net;

namespace Melodiy.Features.Common.Exceptions;

public sealed class ApiException : Exception
{
    public int StatusCode { get; set; }

    public ApiException(int statusCode, string? message = null) : base(message)
    {
        StatusCode = statusCode;
    }

    public ApiException(HttpStatusCode statusCode, string? message = null) : base(message)
    {
        StatusCode = (int)statusCode;
    }
}
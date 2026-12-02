using BarberShop.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace BarberShop.Handlers
{
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;
        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
        {
            _logger = logger;
        }
        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            var (statusCode, title, isExpected) = MapException(exception);

            if (isExpected)
            {
                _logger.LogWarning(exception, "{ExceptionType} at {Method} {Endpoint} by {User} {TraceId}",
                    exception.GetType().Name,
                    httpContext.Request.Method,
                    httpContext.Request.Path,
                    httpContext.User.Identity?.Name ?? "Anonymous",
                    httpContext.TraceIdentifier);
            }
            else
            {
                _logger.LogError(exception, "Unhandled exception at {Method} {Endpoint} by {User} {TraceId}",
                    httpContext.Request.Method,
                    httpContext.Request.Path,
                    httpContext.User.Identity?.Name ?? "Anonymous",
                    httpContext.TraceIdentifier);
            }

            // RFC 7807 (Problem Details) 
            var problemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = isExpected
                    ? exception.Message
                    : "An unexpected error occurred.",
                Instance = httpContext.Request.Path,
                Type = $"https://httpstatuses.io/{statusCode}"
            };

            problemDetails.Extensions["TraceId"] = httpContext.TraceIdentifier;

            if (exception is AppException appException)
                problemDetails.Extensions["Code"] = appException.Code;

            httpContext.Response.StatusCode = statusCode;

            await httpContext.Response.WriteAsJsonAsync(
                problemDetails,
                options: null,
                contentType: "application/problem+json",
                cancellationToken: cancellationToken
                );

            return true;
        }

        private static (int StatusCode, string Title, bool IsExpected) MapException(Exception ex) => ex switch
        {
            EntityAlreadyExistsException => (StatusCodes.Status409Conflict, "Resource already exists", true),
            ConflictException => (StatusCodes.Status409Conflict, "Conflict", true),
            EntityNotFoundException => (StatusCodes.Status404NotFound, "Resource not found", true),
            InvalidArgumentException => (StatusCodes.Status400BadRequest, "Invalid argument", true),
            _ => (StatusCodes.Status500InternalServerError, "Internal Server Error", false)
        };
    }
}
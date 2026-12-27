using System.Net;
using System.Text.Json;
using SmartService.Application.Auth.Exceptions;
using SmartService.Application.Common.Exceptions;

namespace SmartService.API.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception exception)
        {
            await WriteErrorResponseAsync(context, exception);
        }
    }

    private async Task WriteErrorResponseAsync(HttpContext context, Exception exception)
    {
        var (statusCode, message, errors) = exception switch
        {
            RequestValidationException validationException =>
                (HttpStatusCode.BadRequest, validationException.Message, Array.Empty<string>()),
            AuthenticationFailedException authenticationException =>
                (HttpStatusCode.Unauthorized, authenticationException.Message, Array.Empty<string>()),
            ForbiddenAccessException forbiddenException =>
                (HttpStatusCode.Forbidden, forbiddenException.Message, Array.Empty<string>()),
            ResourceNotFoundException notFoundException =>
                (HttpStatusCode.NotFound, notFoundException.Message, Array.Empty<string>()),
            ConcurrencyConflictException conflictException =>
                (HttpStatusCode.Conflict, conflictException.Message, Array.Empty<string>()),
            RegistrationFailedException registrationException =>
                (HttpStatusCode.BadRequest, registrationException.Message, registrationException.Errors),
            _ => (HttpStatusCode.InternalServerError, "An unexpected error occurred.", Array.Empty<string>())
        };

        if (statusCode == HttpStatusCode.InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception while processing {Path}", context.Request.Path);
        }

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var payload = new
        {
            message,
            errors
        };

        var serializerOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, serializerOptions));
    }
}

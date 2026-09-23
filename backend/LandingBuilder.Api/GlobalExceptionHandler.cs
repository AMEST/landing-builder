using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using LandingBuilder.Core.Services;
using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is DomainValidationException dve)
        {
            httpContext.Response.StatusCode = dve.StatusCode;
            await httpContext.Response.WriteAsJsonAsync(
                new ApiErrorDto(dve.Code, dve.Message, dve.StatusCode, null),
                cancellationToken: cancellationToken);
            return true;
        }

        _logger.LogError(exception, "Unhandled exception on {Path}", httpContext.Request.Path);

        httpContext.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
        httpContext.Response.ContentType = "application/problem+json";

        var problem = new ApiErrorDto(
            "internal_error",
            "Внутренняя ошибка сервера",
            httpContext.Response.StatusCode,
            exception.Message);

        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}
using Microsoft.AspNetCore.Diagnostics;
using System.Text.Json;
using LandingBuilder.Api.Mcp;
using LandingBuilder.Api.Services;
using LandingBuilder.Core.Services;

namespace LandingBuilder.Api;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) =>
        _logger = logger;

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // Ответ уже ушёл — перезаписать тело нельзя, пусть исключение пробрасывается дальше.
        if (httpContext.Response.HasStarted)
        {
            _logger.LogWarning("Response already started, exception on {Path} was not handled", httpContext.Request.Path);
            return false;
        }

        if (exception is DomainValidationException dve)
        {
            await ApiErrorResponses.WriteAsync(
                httpContext, new ApiErrorDto(dve.Code, dve.Message, dve.StatusCode,
                    dve.Details is null ? null : JsonSerializer.Serialize(dve.Details, JsonSerializerOptions.Web)), cancellationToken);
            return true;
        }

        if (httpContext.IsMcpRequest() || httpContext.Request.Path.StartsWithSegments("/api/settings/mcp", StringComparison.OrdinalIgnoreCase))
            _logger.LogError("Unhandled MCP exception of type {ExceptionType}", exception.GetType().Name);
        else
            _logger.LogError(exception, "Unhandled exception on {Path}", httpContext.Request.Path);

        // Текст исключения клиенту не отдаём: в нём могут быть детали инфраструктуры
        // (строка подключения Mongo и т.п.). Всё есть в логах по correlation-событию.
        await ApiErrorResponses.WriteAsync(
            httpContext,
            ApiErrorResponses.Create(httpContext, "internal_error",
                "Внутренняя ошибка сервера", "Internal server error",
                StatusCodes.Status500InternalServerError),
            cancellationToken);

        return true;
    }
}

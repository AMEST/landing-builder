using System.Text.Json;

namespace LandingBuilder.Api.Services;

/// <summary>
/// Единая точка сборки тела ошибки API: одинаковый content-type и форма для ошибок домена,
/// необработанных исключений и ошибок валидации модели, которые MVC возвращает мимо
/// контроллеров. Локализация берётся из контейнера запроса, поэтому работает и там,
/// где внедрять зависимость некуда (exception handler, InvalidModelStateResponseFactory).
/// </summary>
public static class ApiErrorResponses
{
    public const string ContentType = "application/problem+json";

    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Локализует текст, но никогда не бросает: локализация не должна ронять формирование
    /// ответа (в том числе внутри GlobalExceptionHandler, где исключение замаскировало бы
    /// исходную ошибку). При любой нештатной ситуации отдаём английский вариант.
    /// </summary>
    public static string Localize(HttpContext context, string russian, string english)
    {
        try
        {
            return context.RequestServices.GetRequiredService<IPreferredLanguageService>().Text(russian, english);
        }
        catch
        {
            return english;
        }
    }

    public static ApiErrorDto Create(HttpContext context, string code, string russian, string english, int statusCode, string? detail = null) =>
        new(code, Localize(context, russian, english), statusCode, detail);

    public static async Task WriteAsync(HttpContext context, ApiErrorDto error, CancellationToken cancellationToken = default)
    {
        context.Response.StatusCode = error.Status;
        context.Response.ContentType = ContentType;

        // Пишем в Body вручную: WriteAsJsonAsync перетирает ContentType на application/json.
        await JsonSerializer.SerializeAsync(context.Response.Body, error, WebJson, cancellationToken);
    }

    /// <summary>Замена дефолтного English-ответа MVC на ошибках биндинга/валидации модели.</summary>
    public static IActionResult InvalidModelState(ActionContext context)
    {
        var detail = JsonSerializer.Serialize(
            context.ModelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .ToDictionary(
                    entry => entry.Key,
                    entry => entry.Value!.Errors.Select(error => error.ErrorMessage).ToArray()));

        return new ObjectResult(
            Create(context.HttpContext, "validation_error",
                "Некорректные данные запроса", "The request data is invalid",
                StatusCodes.Status400BadRequest, detail))
        {
            StatusCode = StatusCodes.Status400BadRequest,
            ContentTypes = { ContentType }
        };
    }
}
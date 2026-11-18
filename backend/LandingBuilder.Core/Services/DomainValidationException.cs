namespace LandingBuilder.Core.Services;

/// Предсказуемая ошибка бизнес-логики из AppService (валидация, конфликт, rate-limit).
/// Обрабатывается GlobalExceptionHandler'ом в Api — контроллеры коды не знают.
public class DomainValidationException : Exception
{
    public string Code { get; }
    public int StatusCode { get; }
    public object? Details { get; }

    public DomainValidationException(string code, string message, int statusCode = 400, object? details = null)
        : base(message)
    {
        Code = code;
        StatusCode = statusCode;
        Details = details;
    }
}
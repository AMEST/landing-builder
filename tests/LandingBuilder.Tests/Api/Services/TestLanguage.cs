using LandingBuilder.Api.Services;
using Microsoft.AspNetCore.Http;

namespace LandingBuilder.Tests.Api.Services;

/// <summary>
/// Локализация для AppService в юнит-тестах: настоящий PreferredLanguageService
/// с заголовком Accept-Language, а не заглушка — так тесты проверяют реальный код выбора языка.
/// </summary>
public static class TestLanguage
{
    public const string Russian = "ru-RU";
    public const string English = "en-US";

    public static IPreferredLanguageService For(string acceptLanguage)
    {
        var context = new DefaultHttpContext();
        context.Request.Headers.AcceptLanguage = acceptLanguage;
        return new PreferredLanguageService(new HttpContextAccessor { HttpContext = context });
    }

    /// <summary>Английский вариант по умолчанию — так пишут большинство существующих тестов.</summary>
    public static IPreferredLanguageService EnglishPreferred() => For(English);

    public static IHttpContextAccessor Accessor(string acceptLanguage)
    {
        var context = new DefaultHttpContext();
        context.Request.Headers.AcceptLanguage = acceptLanguage;
        return new HttpContextAccessor { HttpContext = context };
    }
}
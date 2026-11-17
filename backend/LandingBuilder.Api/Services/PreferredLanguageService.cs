using System.Globalization;
using Microsoft.Extensions.Primitives;

namespace LandingBuilder.Api.Services;

/// <summary>
/// Выбирает язык текстов ошибок API по заголовку Accept-Language.
/// Зарегистрирован синглтоном: HttpContext берётся из IHttpContextAccessor на каждый вызов,
/// состояние сервиса не мутируется — потокобезопасно.
/// Парсер максимально устойчив: любой некорректный заголовок (null, пустые сегменты,
/// мусорные параметры q) трактуется как «английский», но никогда не бросает исключение —
/// сервис зовётся в том числе из GlobalExceptionHandler, где исключение замаскировало бы
/// исходную ошибку.
/// </summary>
public sealed class PreferredLanguageService : IPreferredLanguageService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public PreferredLanguageService(IHttpContextAccessor httpContextAccessor) =>
        _httpContextAccessor = httpContextAccessor;

    public PreferredLanguage Language =>
        PrefersRussian(_httpContextAccessor.HttpContext?.Request.Headers.AcceptLanguage ?? StringValues.Empty)
            ? PreferredLanguage.Russian
            : PreferredLanguage.English;

    public string Text(string russian, string english) =>
        Language == PreferredLanguage.Russian ? russian : english;

    private static bool PrefersRussian(StringValues acceptLanguage)
    {
        var russianQuality = 0d;
        var otherQuality = 0d;

        foreach (var header in acceptLanguage)
        {
            if (string.IsNullOrWhiteSpace(header)) continue;

            foreach (var item in header.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                // RemoveEmptyEntries здесь нельзя: сегмент вида ";" дал бы пустой массив.
                var parts = item.Split(';', StringSplitOptions.TrimEntries);
                var tag = parts[0];
                if (tag.Length == 0) continue;

                var quality = Quality(parts);

                if (IsRussian(tag)) russianQuality = Math.Max(russianQuality, quality);
                else if (!tag.Equals("*", StringComparison.Ordinal)) otherQuality = Math.Max(otherQuality, quality);
            }
        }

        return russianQuality > 0 && russianQuality > otherQuality;
    }

    /// <summary>ru, ru-RU, ru-BY... — регион не важен, язык определяется первым сегментом.</summary>
    private static bool IsRussian(string tag) =>
        tag.Equals("ru", StringComparison.OrdinalIgnoreCase)
        || (tag.Length > 2 && tag.StartsWith("ru-", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// q=0..1 (RFC 9110): q=0 означает «язык неприемлем», поэтому отбрасывается.
    /// Нечитаемое или выходящее за диапазон значение трактуется как отсутствующее, то есть 1.
    /// </summary>
    private static double Quality(string[] parts)
    {
        for (var i = 1; i < parts.Length; i++)
        {
            if (!parts[i].StartsWith("q=", StringComparison.OrdinalIgnoreCase)) continue;
            if (double.TryParse(parts[i][2..], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var parsed)
                && parsed is >= 0 and <= 1)
                return parsed;
            return 1;
        }

        return 1;
    }
}
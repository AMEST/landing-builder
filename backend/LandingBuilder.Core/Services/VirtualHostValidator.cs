using System.Net;
using System.Text.RegularExpressions;

namespace LandingBuilder.Core.Services;

/// Валидация и нормализация доменов для virtual hosts.
/// Нормализация: lowercase, срез порта, конечных точек и scheme/path.
/// IP-адреса не являются валидными virtual hosts — они обслуживаются default-зоной.
public static partial class VirtualHostValidator
{
    [GeneratedRegex("^[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?(\\.[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?)*$")]
    private static partial Regex HostRegex();

    public static bool IsValid(string? domain)
    {
        if (string.IsNullOrWhiteSpace(domain))
            return false;

        var normalized = Normalize(domain);
        if (normalized is null || normalized.Length == 0 || normalized.Length > 253)
            return false;

        // Требуем каноническое представление: без scheme://, пути и порта,
        // допустима только регистронезависимость и конечная точка.
        if (domain.Trim().ToLowerInvariant().TrimEnd('.') != normalized)
            return false;

        // IPv6-литералы и IP-адреса не считаем хостами — они живут в default-зоне.
        if (normalized.StartsWith("[", StringComparison.Ordinal) || IPAddress.TryParse(normalized, out _))
            return false;

        return HostRegex().IsMatch(normalized);
    }

    /// Приводит Host-заголовок/домен к каноническому виду:
    /// lowercase, без порта, без scheme/path, без конечной точки.
    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var host = value.Trim().ToLowerInvariant();

        var schemeIndex = host.IndexOf("://", StringComparison.Ordinal);
        if (schemeIndex >= 0)
            host = host[(schemeIndex + 3)..];

        var slashIndex = host.IndexOf('/');
        if (slashIndex >= 0)
            host = host[..slashIndex];

        if (host.StartsWith("[", StringComparison.Ordinal))
        {
            // IPv6-литерал `[::1]:8080` — оставляем как есть, IsValid его отвергнет.
            var bracketEnd = host.IndexOf(']');
            if (bracketEnd > 0)
                host = host[..(bracketEnd + 1)];
        }
        else if (host.Contains(':', StringComparison.Ordinal))
        {
            var portIndex = host.LastIndexOf(':');
            if (portIndex > 0)
                host = host[..portIndex];
        }

        host = host.TrimEnd('.');

        return host.Length == 0 ? null : host;
    }
}
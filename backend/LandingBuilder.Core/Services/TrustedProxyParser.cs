using System.Net;

namespace LandingBuilder.Core.Services;

/// <summary>
/// Разбирает список доверенных прокси и подсетей (IP или CIDR через запятую)
/// для ForwardedHeadersOptions. Пустое значение даёт пустые списки — доверие всем.
/// </summary>
public static class TrustedProxyParser
{
    public static (IReadOnlyList<IPAddress> Proxies, IReadOnlyList<IPNetwork> Networks) Parse(string? value)
    {
        var proxies = new List<IPAddress>();
        var networks = new List<IPNetwork>();
        if (string.IsNullOrWhiteSpace(value))
            return (proxies, networks);

        foreach (var entry in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (entry.Contains('/'))
            {
                if (!IPNetwork.TryParse(entry, out var network))
                    throw new FormatException($"Некорректная подсеть в Security:TrustedProxies: '{entry}'");
                networks.Add(network);
            }
            else
            {
                if (!IPAddress.TryParse(entry, out var address))
                    throw new FormatException($"Некорректный IP-адрес в Security:TrustedProxies: '{entry}'");
                proxies.Add(address);
            }
        }

        return (proxies, networks);
    }
}

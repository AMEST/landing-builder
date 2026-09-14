using LandingBuilder.Core.Settings;
using Microsoft.Extensions.Options;

namespace LandingBuilder.Core.Services;

public class IframeHostValidator
{
    private readonly string[] _hosts;

    public IframeHostValidator(IOptions<SecurityOptions> options)
    {
        _hosts = options.Value.IframeAllowedHosts ?? Array.Empty<string>();
    }

    public bool Allows(string host)
    {
        if (string.IsNullOrWhiteSpace(host)) return false;
        return _hosts.Any(h => host.Equals(h, StringComparison.OrdinalIgnoreCase)
            || host.EndsWith("." + h, StringComparison.OrdinalIgnoreCase));
    }
}
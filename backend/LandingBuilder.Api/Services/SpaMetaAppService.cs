using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Shared.DTOs;
using Microsoft.Extensions.Caching.Memory;

namespace LandingBuilder.Api.Services;

public class SpaMetaAppService : ISpaMetaAppService
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);
    private const string SettingsCacheKey = "spa-meta:settings";

    private readonly IPageRepository _pages;
    private readonly IVirtualHostRepository _virtualHosts;
    private readonly ISiteSettingsRepository _settings;
    private readonly IMemoryCache _cache;
    private readonly IPreferredLanguageService _language;

    public SpaMetaAppService(
        IPageRepository pages,
        IVirtualHostRepository virtualHosts,
        ISiteSettingsRepository settings,
        IMemoryCache cache,
        IPreferredLanguageService language)
    {
        _pages = pages;
        _virtualHosts = virtualHosts;
        _settings = settings;
        _cache = cache;
        _language = language;
    }

    public async Task<SpaMetaDto> GetForPathAsync(string host, string path)
    {
        var domain = await ResolveZoneAsync(host);

        var settings = await GetSettingsCachedAsync();
        var siteTitle = Normalize(settings?.SiteTitle);
        var siteDescription = Normalize(settings?.MetaDescription);
        var siteOgImage = Normalize(settings?.OgImage);

        var page = await FindPageCachedAsync(domain, path);

        var pageTitle = Normalize(page?.SeoTitle) ?? Normalize(page?.PageTitle);
        var title = ComposeTitle(pageTitle, siteTitle);

        var description = Normalize(page?.SeoDescription) ?? siteDescription;
        var ogImage = Normalize(page?.SeoOgImage) ?? siteOgImage;

        return new SpaMetaDto(title, string.IsNullOrEmpty(description) ? null : description, string.IsNullOrEmpty(ogImage) ? null : ogImage);
    }

    private Task<SiteSettings?> GetSettingsCachedAsync()
        => _cache.GetOrCreateAsync(SettingsCacheKey, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheTtl;
            return _settings.GetAsync();
        });

    private async Task<PageMeta?> FindPageCachedAsync(string? domain, string path)
    {
        var normalized = (path ?? "/").TrimEnd('/');
        if (normalized.Length == 0) normalized = "/";

        var zone = domain ?? "default";

        string cacheKey;
        Func<Task<Page?>> loader;

        if (normalized == "/")
        {
            cacheKey = $"spa-meta:page:{zone}:home";
            loader = () => _pages.GetHomeAsync(domain);
        }
        else
        {
            var slug = normalized.TrimStart('/');
            if (slug.Length == 0 || slug.Contains('/')) return null;

            cacheKey = $"spa-meta:page:{zone}:{slug}";
            loader = () => _pages.GetBySlugAsync(slug, domain);
        }

        var entry = await _cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheTtl;
            var page = await loader();
            return page is { Status: "published" }
                ? PageMeta.From(page)
                : PageMeta.None;
        });

        return entry?.Exists == true ? entry : null;
    }

    /// Определяет зону по Host-заголовку (см. PublicPagesAppService.ResolveZoneAsync).
    private async Task<string?> ResolveZoneAsync(string? host)
    {
        var normalized = VirtualHostValidator.Normalize(host);
        if (normalized is null)
            return null;

        var known = await _virtualHosts.GetByDomainAsync(normalized);
        return known is null ? null : known.Domain;
    }

    private string ComposeTitle(string? pageTitle, string? siteTitle)
    {
        pageTitle = Normalize(pageTitle);
        siteTitle = Normalize(siteTitle);

        if (!string.IsNullOrEmpty(pageTitle) && !string.IsNullOrEmpty(siteTitle)
            && !string.Equals(pageTitle, siteTitle, StringComparison.OrdinalIgnoreCase))
            return $"{pageTitle} - {siteTitle}";

        return pageTitle ?? siteTitle ?? _language.Text("Лендинг", "Landing");
    }

    private static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        return trimmed.Length == 0 ? null : trimmed;
    }

    private sealed record PageMeta(bool Exists, string? PageTitle, string? SeoTitle, string? SeoDescription, string? SeoOgImage)
    {
        public static readonly PageMeta None = new(false, null, null, null, null);

        public static PageMeta From(Page page) =>
            new(true, page.Title, page.Seo?.Title, page.Seo?.Description, page.Seo?.OgImage);
    }
}
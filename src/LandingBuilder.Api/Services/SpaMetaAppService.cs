using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Shared.DTOs;
using Microsoft.Extensions.Caching.Memory;

namespace LandingBuilder.Api.Services;

public class SpaMetaAppService : ISpaMetaAppService
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);
    private const string SettingsCacheKey = "spa-meta:settings";

    private readonly IPageRepository _pages;
    private readonly ISiteSettingsRepository _settings;
    private readonly IMemoryCache _cache;

    public SpaMetaAppService(IPageRepository pages, ISiteSettingsRepository settings, IMemoryCache cache)
    {
        _pages = pages;
        _settings = settings;
        _cache = cache;
    }

    public async Task<SpaMetaDto> GetForPathAsync(string path)
    {
        var settings = await GetSettingsCachedAsync();
        var siteTitle = Normalize(settings?.SiteTitle);
        var siteDescription = Normalize(settings?.MetaDescription);
        var siteOgImage = Normalize(settings?.OgImage);

        var page = await FindPageCachedAsync(path);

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

    private async Task<PageMeta?> FindPageCachedAsync(string path)
    {
        var normalized = (path ?? "/").TrimEnd('/');
        if (normalized.Length == 0) normalized = "/";

        string cacheKey;
        Func<Task<Page?>> loader;

        if (normalized == "/")
        {
            cacheKey = "spa-meta:page:home";
            loader = () => _pages.GetHomeAsync();
        }
        else
        {
            var slug = normalized.TrimStart('/');
            if (slug.Length == 0 || slug.Contains('/')) return null;

            cacheKey = $"spa-meta:page:{slug}";
            loader = () => _pages.GetBySlugAsync(slug);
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

    private static string ComposeTitle(string? pageTitle, string? siteTitle)
    {
        pageTitle = Normalize(pageTitle);
        siteTitle = Normalize(siteTitle);

        if (!string.IsNullOrEmpty(pageTitle) && !string.IsNullOrEmpty(siteTitle)
            && !string.Equals(pageTitle, siteTitle, StringComparison.OrdinalIgnoreCase))
            return $"{pageTitle} - {siteTitle}";

        return pageTitle ?? siteTitle ?? "Лендинг";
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
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Api.Mappers;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api.Services;

public class PagesAppService : IPagesAppService
{
    private readonly IPageRepository _pages;
    private readonly IVirtualHostRepository _virtualHosts;

    public PagesAppService(IPageRepository pages, IVirtualHostRepository virtualHosts)
    {
        _pages = pages;
        _virtualHosts = virtualHosts;
    }

    public async Task<List<PageSummaryDto>> ListAsync(string userId)
    {
        var pages = await _pages.GetAllAsync();
        return pages.Select(p => p.ToSummary()).ToList();
    }

    public async Task<PageDto?> GetAsync(string userId, string id)
    {
        var page = await _pages.GetByIdAsync(id);
        return page?.ToDto();
    }

    public async Task<PageSummaryDto> CreateAsync(string userId, CreatePageRequest request)
    {
        if (!SlugValidator.IsValid(request.Slug))
            throw new DomainValidationException("invalid_slug", "Slug должен быть ^[a-z0-9-]{3,64}$");
        if (string.IsNullOrWhiteSpace(request.Title))
            throw new DomainValidationException("invalid_title", "Title обязателен");

        var domain = await ResolveDomainAsync(request.Domain);
        if (await _pages.SlugExistsAsync(request.Slug, domain))
            throw new DomainValidationException("slug_exists", "Такой slug уже занят в этой зоне", 409);

        var page = new Page
        {
            Slug = request.Slug,
            Title = request.Title,
            Domain = domain,
            Status = "draft",
            Root = new BlockNode
            {
                Id = "blk_root",
                Type = "section",
                Props = new Dictionary<string, object> { ["padding"] = "md", ["background"] = "#ffffff" },
                Children = new List<BlockNode>()
            }
        };
        await _pages.CreateAsync(page);
        return page.ToSummary();
    }

    public async Task<PageSummaryDto?> UpdateAsync(string userId, string id, UpdatePageRequest request)
    {
        var page = await _pages.GetByIdAsync(id);
        if (page is null) return null;

        if (!SlugValidator.IsValid(request.Slug))
            throw new DomainValidationException("invalid_slug", "Slug должен быть ^[a-z0-9-]{3,64}$");

        var domain = await ResolveDomainAsync(request.Domain);
        if ((request.Slug != page.Slug || domain != page.Domain)
            && await _pages.SlugExistsAsync(request.Slug, domain))
            throw new DomainValidationException("slug_exists", "Такой slug уже занят в этой зоне", 409);

        // Перенос главной страницы в домен, у которого уже есть своя главная — конфликт
        // (уникальный partial-индекс { domain, isHome }). Исходная зона остаётся без главной.
        if (page.IsHome && page.Domain != domain)
        {
            var targetHome = await _pages.GetHomeAsync(domain);
            if (targetHome is not null && targetHome.Id != page.Id)
                throw new DomainValidationException("domain_has_home",
                    $"У домена '{domain ?? "default"}' уже есть главная страница", 409);
        }

        var (valid, error) = BlockTreeValidator.Validate(request.Root.ToBlockNode());
        if (!valid)
            throw new DomainValidationException("invalid_tree", error);

        page.Title = request.Title;
        page.Slug = request.Slug;
        page.Domain = domain;
        page.Root = request.Root.ToBlockNode();
        page.Seo = request.Seo is null ? null : new SeoData
        {
            Title = request.Seo.Title ?? string.Empty,
            Description = request.Seo.Description ?? string.Empty,
            OgImage = request.Seo.OgImage ?? string.Empty
        };

        await _pages.UpdateAsync(page);
        return page.ToSummary();
    }

    public async Task<PageSummaryDto?> PublishAsync(string userId, string id)
    {
        var page = await _pages.GetByIdAsync(id);
        if (page is null) return null;

        page.Status = "published";
        page.PublishedAt = DateTime.UtcNow;
        await _pages.UpdateAsync(page);
        return page.ToSummary();
    }

    public async Task<PageSummaryDto?> UnpublishAsync(string userId, string id)
    {
        var page = await _pages.GetByIdAsync(id);
        if (page is null) return null;

        page.Status = "draft";
        page.PublishedAt = null;
        await _pages.UpdateAsync(page);
        return page.ToSummary();
    }

    public async Task<PageSummaryDto?> SetHomeAsync(string userId, string id)
    {
        var page = await _pages.GetByIdAsync(id);
        if (page is null) return null;

        return (await _pages.SetHomeAsync(id, page.Domain)).ToSummary();
    }

    public async Task<PageSummaryDto?> DuplicateAsync(string userId, string id)
    {
        var page = await _pages.GetByIdAsync(id);
        if (page is null) return null;

        var copy = new Page
        {
            Slug = await NextAvailableSlugAsync(page.Slug, page.Domain),
            Title = $"{page.Title} (копия)",
            Domain = page.Domain,
            Status = "draft",
            Root = DeepCopy(page.Root),
            Seo = page.Seo
        };
        await _pages.CreateAsync(copy);
        return copy.ToSummary();
    }

    public async Task<PageSummaryDto?> ReplaceAsync(string userId, string id, ReplacePageRequest request)
    {
        var source = await _pages.GetByIdAsync(id);
        if (source is null) return null;
        if (string.IsNullOrWhiteSpace(request.TargetId) || request.TargetId == id)
            throw new DomainValidationException("invalid_target", "Выберите другую страницу для замены");

        var target = await _pages.GetByIdAsync(request.TargetId);
        if (target is null) return null;

        var oldSlug = target.Slug;
        var oldTitle = target.Title;
        var oldStatus = target.Status;
        var oldIsHome = target.IsHome;
        var oldDomain = target.Domain;
        var oldSeo = target.Seo;

        target.Slug = await NextAvailableSlugAsync($"{oldSlug}-old", target.Domain);
        target.Title = $"{oldTitle} (архив)";
        target.Status = "draft";
        target.IsHome = false;
        target.PublishedAt = null;
        await _pages.UpdateAsync(target);

        source.Slug = oldSlug;
        source.Title = oldTitle;
        source.Domain = oldDomain;
        source.Seo = oldSeo;
        source.Status = oldStatus;
        source.PublishedAt = oldStatus == "published" ? DateTime.UtcNow : source.PublishedAt;
        source.IsHome = oldIsHome;
        await _pages.UpdateAsync(source);
        return source.ToSummary();
    }

    public async Task<bool> DeleteAsync(string userId, string id)
    {
        var page = await _pages.GetByIdAsync(id);
        if (page is null) return false;
        if (page.Status == "published")
            throw new DomainValidationException("page_published", "Сначала снимите страницу с публикации", 409);

        return await _pages.DeleteAsync(id);
    }

    /// Приводит домен из запроса к каноническому виду и проверяет, что он зарегистрирован.
    /// null/пусто = default-зона.
    private async Task<string?> ResolveDomainAsync(string? domain)
    {
        if (string.IsNullOrWhiteSpace(domain))
            return null;

        var normalized = VirtualHostValidator.Normalize(domain);
        if (normalized is null || !VirtualHostValidator.IsValid(domain))
            throw new DomainValidationException("invalid_domain",
                "Домен должен быть валидным hostname (без scheme, порта, пути и IP-адресов)");

        if (!await _virtualHosts.DomainExistsAsync(normalized))
            throw new DomainValidationException("unknown_domain",
                $"Домен '{normalized}' не зарегистрирован", 409);

        return normalized;
    }

    private async Task<string> NextAvailableSlugAsync(string baseSlug, string? domain)
    {
        for (var i = 2; i < 1000; i++)
        {
            var candidate = $"{baseSlug}-{i}";
            if (!await _pages.SlugExistsAsync(candidate, domain))
                return candidate;
        }
        throw new InvalidOperationException("Не удалось сгенерировать уникальный slug");
    }

    private static BlockNode DeepCopy(BlockNode source) => new()
    {
        Id = source.Id,
        Type = source.Type,
        Props = new Dictionary<string, object>(source.Props),
        Children = source.Children?.Select(DeepCopy).ToList()
    };
}
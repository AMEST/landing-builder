using LandingBuilder.Api.Authorization;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Api.Mappers;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api.Services;

public class PagesAppService : IPagesAppService
{
    private readonly IUserAccessAppService _access;
    private readonly IPageRepository _pages;
    private readonly IVirtualHostRepository _virtualHosts;
    private readonly IPreferredLanguageService _language;

    public PagesAppService(IPageRepository pages, IVirtualHostRepository virtualHosts, IPreferredLanguageService language, IUserAccessAppService access)
    {
        _access = access;
        _pages = pages;
        _virtualHosts = virtualHosts;
        _language = language;
    }

    public async Task<List<PageDomainOptionDto>> DomainOptionsAsync(string userId)
    {
        await _access.EnsureAsync(userId, UserPermissions.DomainOptions);
        var hosts = await _virtualHosts.GetAllAsync();
        return new[] { new PageDomainOptionDto(null) }
            .Concat(hosts.Select(h => new PageDomainOptionDto(h.Domain))).ToList();
    }

    public async Task<List<PageSummaryDto>> ListAsync(string userId)
    {
        await _access.EnsureAsync(userId, UserPermissions.Pages);
        var pages = await _pages.GetAllAsync();
        return pages.Select(p => p.ToSummary()).ToList();
    }

    public async Task<PageDto?> GetAsync(string userId, string id)
    {
        await _access.EnsureAsync(userId, UserPermissions.Pages);
        var page = await _pages.GetByIdAsync(id);
        return page?.ToDto();
    }

    public async Task<PageSummaryDto> CreateAsync(string userId, CreatePageRequest request)
    {
        await _access.EnsureAsync(userId, UserPermissions.Pages);
        if (!SlugValidator.IsValid(request.Slug))
            throw new DomainValidationException("invalid_slug", _language.Text("Slug должен быть ^[a-z0-9-]{3,64}$", "Slug must match ^[a-z0-9-]{3,64}$"));
        if (string.IsNullOrWhiteSpace(request.Title))
            throw new DomainValidationException("invalid_title", _language.Text("Название обязательно", "Title is required"));

        var domain = await ResolveDomainAsync(request.Domain);
        if (await _pages.SlugExistsAsync(request.Slug, domain))
            throw new DomainValidationException("slug_exists", _language.Text("Такой slug уже занят в этой зоне", "This slug is already in use in this zone"), 409);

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
        await _access.EnsureAsync(userId, UserPermissions.Pages);
        var page = await _pages.GetByIdAsync(id);
        if (page is null) return null;

        if (!SlugValidator.IsValid(request.Slug))
            throw new DomainValidationException("invalid_slug", _language.Text("Slug должен быть ^[a-z0-9-]{3,64}$", "Slug must match ^[a-z0-9-]{3,64}$"));

        var domain = await ResolveDomainAsync(request.Domain);
        if ((request.Slug != page.Slug || domain != page.Domain)
            && await _pages.SlugExistsAsync(request.Slug, domain))
            throw new DomainValidationException("slug_exists", _language.Text("Такой slug уже занят в этой зоне", "This slug is already in use in this zone"), 409);

        // Перенос главной страницы в домен, у которого уже есть своя главная — конфликт
        // (уникальный partial-индекс { domain, isHome }). Исходная зона остаётся без главной.
        if (page.IsHome && page.Domain != domain)
        {
            var targetHome = await _pages.GetHomeAsync(domain);
            if (targetHome is not null && targetHome.Id != page.Id)
                throw new DomainValidationException("domain_has_home",
                    _language.Text($"У домена '{domain ?? "default"}' уже есть главная страница", $"Domain '{domain ?? "default"}' already has a home page"), 409);
        }

        var (valid, treeError) = BlockTreeValidator.Validate(request.Root.ToBlockNode());
        if (!valid)
            throw new DomainValidationException("invalid_tree", TreeErrorText(treeError));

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
        await _access.EnsureAsync(userId, UserPermissions.Pages);
        var page = await _pages.GetByIdAsync(id);
        if (page is null) return null;

        page.Status = "published";
        page.PublishedAt = DateTime.UtcNow;
        await _pages.UpdateAsync(page);
        return page.ToSummary();
    }

    public async Task<PageSummaryDto?> UnpublishAsync(string userId, string id)
    {
        await _access.EnsureAsync(userId, UserPermissions.Pages);
        var page = await _pages.GetByIdAsync(id);
        if (page is null) return null;

        page.Status = "draft";
        page.PublishedAt = null;
        await _pages.UpdateAsync(page);
        return page.ToSummary();
    }

    public async Task<PageSummaryDto?> SetHomeAsync(string userId, string id)
    {
        await _access.EnsureAsync(userId, UserPermissions.Pages);
        var page = await _pages.GetByIdAsync(id);
        if (page is null) return null;

        return (await _pages.SetHomeAsync(id, page.Domain)).ToSummary();
    }

    public async Task<PageSummaryDto?> DuplicateAsync(string userId, string id)
    {
        await _access.EnsureAsync(userId, UserPermissions.Pages);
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
        await _access.EnsureAsync(userId, UserPermissions.Pages);
        var source = await _pages.GetByIdAsync(id);
        if (source is null) return null;
        if (string.IsNullOrWhiteSpace(request.TargetId) || request.TargetId == id)
            throw new DomainValidationException("invalid_target", _language.Text("Выберите другую страницу для замены", "Select a different page to replace"));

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
        await _access.EnsureAsync(userId, UserPermissions.Pages);
        var page = await _pages.GetByIdAsync(id);
        if (page is null) return false;
        if (page.Status == "published")
            throw new DomainValidationException("page_published", _language.Text("Сначала снимите страницу с публикации", "Unpublish the page first"), 409);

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
                _language.Text("Домен должен быть валидным hostname без схемы, порта, пути и IP-адреса", "Domain must be a valid hostname without a scheme, port, path, or IP address"));

        if (!await _virtualHosts.DomainExistsAsync(normalized))
            throw new DomainValidationException("unknown_domain",
                _language.Text($"Домен '{normalized}' не зарегистрирован", $"Domain '{normalized}' is not registered"), 409);

        return normalized;
    }

    /// Формулировки причин, которые отдаёт BlockTreeValidator (Core о текстах не знает).
    private string TreeErrorText(string? code) => code switch
    {
        BlockTreeValidator.TooManyBlocks => _language.Text(
            $"Слишком много блоков (максимум {BlockTreeValidator.MaxBlocks})",
            $"Too many blocks (maximum {BlockTreeValidator.MaxBlocks})"),
        _ => _language.Text(
            $"Некорректная структура блоков: глубина больше {BlockTreeValidator.MaxDepth} или дубликаты Id",
            $"Invalid tree structure (depth greater than {BlockTreeValidator.MaxDepth} or duplicate IDs)")
    };

    private async Task<string> NextAvailableSlugAsync(string baseSlug, string? domain)
    {
        for (var i = 2; i < 1000; i++)
        {
            var candidate = $"{baseSlug}-{i}";
            if (!await _pages.SlugExistsAsync(candidate, domain))
                return candidate;
        }
        throw new DomainValidationException("slug_exhausted",
            _language.Text("Не удалось подобрать свободный slug — сократите название", "Could not find a free slug — please shorten the title"), 409);
    }

    private static BlockNode DeepCopy(BlockNode source) => new()
    {
        Id = source.Id,
        Type = source.Type,
        Props = new Dictionary<string, object>(source.Props),
        Children = source.Children?.Select(DeepCopy).ToList()
    };
}

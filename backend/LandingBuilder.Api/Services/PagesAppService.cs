using System.Diagnostics;
using LandingBuilder.Api.Authorization;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Api.Mappers;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Shared.DTOs;
using MongoDB.Driver;

namespace LandingBuilder.Api.Services;

public class PagesAppService : IPagesAppService
{
    private readonly IUserAccessAppService _access;
    private readonly IPageRepository _pages;
    private readonly IVirtualHostRepository _virtualHosts;
    private readonly IPreferredLanguageService _language;
    private readonly IPageValidationAppService _validation;
    private readonly ILogger<PagesAppService> _logger;

    public PagesAppService(IPageRepository pages, IVirtualHostRepository virtualHosts, IPreferredLanguageService language, IUserAccessAppService access, IPageValidationAppService validation, ILogger<PagesAppService> logger)
    {
        _access = access;
        _pages = pages;
        _virtualHosts = virtualHosts;
        _language = language;
        _validation = validation;
        _logger = logger;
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

    public async Task<PagedPagesDto> ListAsync(string userId, string? domain, string? status, string? search, int page, int pageSize)
    {
        await _access.EnsureAsync(userId, UserPermissions.Pages);
        if (status is not (null or "draft" or "published") || search?.Length > 128
            || (!string.IsNullOrWhiteSpace(domain) && !VirtualHostValidator.IsValid(domain)))
            throw new DomainValidationException("invalid_filter", "Use a valid domain and status and a search of at most 128 characters.");
        page = Math.Clamp(page, 1, 1_000_000);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var (items, total) = await _pages.ListAsync(domain is not null,
            string.IsNullOrWhiteSpace(domain) ? null : VirtualHostValidator.Normalize(domain),
            status, search, page, pageSize);
        return new PagedPagesDto(items.Select(p => p.ToSummary()).ToList(), total, page, pageSize);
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
        await CreatePageAsync(page);
        return page.ToSummary();
    }

    public async Task<PageSummaryDto?> UpdateAsync(string userId, string id, UpdatePageRequest request)
    {
        await _access.EnsureAsync(userId, UserPermissions.Pages);
        var page = await _pages.GetByIdAsync(id);
        if (page is null) return null;
        EnsureRevision(page, request.ExpectedRevision);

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

        if (string.IsNullOrWhiteSpace(request.Title))
            throw new DomainValidationException("invalid_title", _language.Text("Название обязательно", "Title is required"));
        var root = request.Root.ToBlockNode();
        var (valid, treeError) = BlockTreeValidator.Validate(root);
        if (!valid)
            throw new DomainValidationException("invalid_tree", TreeErrorText(treeError));

        page.Title = request.Title;
        page.Slug = request.Slug;
        page.Domain = domain;
        page.Root = root;
        page.Seo = request.Seo is null ? null : new SeoData
        {
            Title = request.Seo.Title ?? string.Empty,
            Description = request.Seo.Description ?? string.Empty,
            OgImage = request.Seo.OgImage ?? string.Empty
        };

        await EnsureValidAsync(userId, page);
        return (await SaveAsync(page)).ToSummary();
    }

    public async Task<PageSummaryDto?> PublishAsync(string userId, string id, long expectedRevision)
    {
        await _access.EnsureAsync(userId, UserPermissions.Pages);
        var page = await _pages.GetByIdAsync(id);
        if (page is null) return null;

        EnsureRevision(page, expectedRevision);
        await EnsureValidAsync(userId, page);
        page.Status = "published";
        page.PublishedAt = DateTime.UtcNow;
        return (await SaveAsync(page)).ToSummary();
    }

    public async Task<PageSummaryDto?> UnpublishAsync(string userId, string id, long expectedRevision)
    {
        await _access.EnsureAsync(userId, UserPermissions.Pages);
        var page = await _pages.GetByIdAsync(id);
        if (page is null) return null;

        EnsureRevision(page, expectedRevision);
        page.Status = "draft";
        page.PublishedAt = null;
        return (await SaveAsync(page)).ToSummary();
    }

    public async Task<PageSummaryDto?> SetHomeAsync(string userId, string id, long expectedRevision)
    {
        await _access.EnsureAsync(userId, UserPermissions.Pages);
        var page = await _pages.GetByIdAsync(id);
        if (page is null) return null;

        EnsureRevision(page, expectedRevision);
        var former = await _pages.GetHomeAsync(page.Domain);
        if (former is null || former.Id == page.Id)
            return (await _pages.SetHomeAsync(page, true) ?? throw Conflict()).ToSummary();

        var demoted = await _pages.SetHomeAsync(former, false) ?? throw Conflict();
        Page promoted;
        try
        {
            promoted = await _pages.SetHomeAsync(page, true) ?? throw Conflict();
        }
        catch (Exception error)
        {
            await RestoreHomeAsync(demoted, error);
            throw;
        }
        return promoted.ToSummary();
    }

    private async Task RestoreHomeAsync(Page demoted, Exception error)
    {
        Exception? restoreError = null;
        try
        {
            if (await _pages.GetHomeAsync(demoted.Domain) is not null) return;
            if (await _pages.SetHomeAsync(demoted, true) is not null) return;

            // Retry against the latest revision, preserving concurrent edits to the page.
            var current = await _pages.GetByIdAsync(demoted.Id);
            if (current is not null && current.Domain == demoted.Domain && current.CreatedAt == demoted.CreatedAt &&
                await _pages.SetHomeAsync(current, true) is not null) return;
            if (await _pages.GetHomeAsync(demoted.Domain) is not null) return;
        }
        catch (Exception failure)
        {
            restoreError = failure;
        }

        throw RecoveryFailed("page_home_incomplete", demoted.Id,
            _language.Text("Не удалось восстановить прежнюю главную страницу. Проверьте, какая страница назначена главной.",
                "The previous home page could not be restored. Check which page is assigned as home."), error, restoreError);
    }

    public async Task<PageSummaryDto?> DuplicateAsync(string userId, string id, long expectedRevision)
    {
        await _access.EnsureAsync(userId, UserPermissions.Pages);
        var page = await _pages.GetByIdAsync(id);
        if (page is null) return null;

        EnsureRevision(page, expectedRevision);
        var copy = new Page
        {
            Slug = await NextAvailableSlugAsync(page.Slug, page.Domain),
            Title = $"{page.Title} (копия)",
            Domain = page.Domain,
            Status = "draft",
            Root = DeepCopy(page.Root),
            Seo = page.Seo
        };
        await CreatePageAsync(copy);
        return copy.ToSummary();
    }

    public async Task<PageSummaryDto?> ReplaceAsync(string userId, string id, ReplacePageRequest request)
    {
        await _access.EnsureAsync(userId, UserPermissions.Pages);
        var source = await _pages.GetByIdAsync(id);
        if (source is null) return null;
        if (string.IsNullOrWhiteSpace(request.TargetId) || string.Equals(request.TargetId, source.Id, StringComparison.OrdinalIgnoreCase))
            throw new DomainValidationException("invalid_target", _language.Text("Выберите другую страницу для замены", "Select a different page to replace"));

        var target = await _pages.GetByIdAsync(request.TargetId);
        if (target is null) return null;
        EnsureRevision(source, request.ExpectedRevision);
        EnsureRevision(target, request.TargetExpectedRevision);

        var originalTarget = target.ToDto();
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
        source.Slug = oldSlug;
        source.Title = oldTitle;
        source.Domain = oldDomain;
        source.Seo = oldSeo;
        source.Status = oldStatus;
        source.PublishedAt = oldStatus == "published" ? DateTime.UtcNow : null;
        source.IsHome = oldIsHome;
        await EnsureValidAsync(userId, source);
        var archived = await SaveAsync(target);
        Page replacement;
        try
        {
            replacement = await SaveAsync(source);
        }
        catch (Exception error)
        {
            await RestoreArchivedPageAsync(archived, originalTarget, error);
            throw;
        }
        return replacement.ToSummary();
    }

    private async Task RestoreArchivedPageAsync(Page archived, PageDto original, Exception error)
    {
        Exception? restoreError = null;
        try
        {
            var restored = (original with { Revision = archived.Revision }).ToEntity();
            if (await _pages.UpdateAsync(restored) is not null) return;

            // Retry only if the fields written by archiving still match. Keep other edits.
            var current = await _pages.GetByIdAsync(archived.Id);
            if (current is not null && current.CreatedAt == archived.CreatedAt && current.Domain == archived.Domain &&
                current.Slug == archived.Slug && current.Title == archived.Title && current.Status == archived.Status &&
                current.IsHome == archived.IsHome && current.PublishedAt == archived.PublishedAt)
            {
                restored = (current.ToDto() with
                {
                    Slug = original.Slug,
                    Title = original.Title,
                    Status = original.Status,
                    IsHome = original.IsHome,
                    PublishedAt = original.PublishedAt
                }).ToEntity();
                if (await _pages.UpdateAsync(restored) is not null) return;
            }
        }
        catch (Exception failure)
        {
            restoreError = failure;
        }

        throw RecoveryFailed("page_replace_incomplete", archived.Id,
            _language.Text("Не удалось восстановить целевую страницу после сбоя замены. Проверьте её адрес и статус публикации.",
                "The target page could not be restored after the failed replacement. Check its URL and publication status."), error, restoreError);
    }

    private DomainValidationException RecoveryFailed(string code, string pageId, string message, Exception error, Exception? restoreError)
    {
        _logger.LogError("Page recovery failed with {Code} for {PageId}. Operation error {OperationErrorType} {OperationStackTrace}. Recovery error {RecoveryErrorType} {RecoveryStackTrace}",
            code, pageId, error.GetType().Name, new StackTrace(error, false).ToString(),
            restoreError?.GetType().Name, restoreError is null ? null : new StackTrace(restoreError, false).ToString());
        return new DomainValidationException(code, message, 500);
    }

    public async Task<bool> DeleteAsync(string userId, string id, long expectedRevision)
    {
        await _access.EnsureAsync(userId, UserPermissions.Pages);
        var page = await _pages.GetByIdAsync(id);
        if (page is null) return false;
        EnsureRevision(page, expectedRevision);
        if (page.Status == "published")
            throw new DomainValidationException("page_published", _language.Text("Сначала снимите страницу с публикации", "Unpublish the page first"), 409);

        return await _pages.DeleteAsync(id, expectedRevision) ? true : throw Conflict();
    }

    private async Task CreatePageAsync(Page page)
    {
        try { await _pages.CreateAsync(page); }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            throw SlugConflict();
        }
    }

    private async Task<Page> SaveAsync(Page page)
    {
        try { return await _pages.UpdateAsync(page) ?? throw Conflict(); }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            var home = page.IsHome ? await _pages.GetHomeAsync(page.Domain) : null;
            if (home is not null && home.Id != page.Id)
                throw new DomainValidationException("domain_has_home",
                    _language.Text("В этой зоне уже есть главная страница", "This zone already has a home page"), 409);
            throw SlugConflict();
        }
    }

    private DomainValidationException SlugConflict() =>
        new("slug_exists", _language.Text("Такой slug уже занят в этой зоне", "This slug is already in use in this zone"), 409);

    private async Task EnsureValidAsync(string userId, Page page)
    {
        var issues = await _validation.ValidateAsync(userId, page, requireCatalog: false);
        if (issues.Count > 0)
            throw new DomainValidationException("invalid_page", issues[0].Message, details: issues);
    }

    internal static void EnsureRevision(Page page, long expectedRevision)
    {
        if (page.Revision != expectedRevision) throw Conflict();
    }

    internal static DomainValidationException Conflict() =>
        new("version_conflict", "Page changed. Reload it and try again.", 409);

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
            var suffix = $"-{i}";
            var candidate = baseSlug[..Math.Min(baseSlug.Length, 64 - suffix.Length)] + suffix;
            if (!await _pages.SlugExistsAsync(candidate, domain))
                return candidate;
        }
        throw new DomainValidationException("slug_exhausted",
            _language.Text("Не удалось подобрать свободный slug — сократите название", "Could not find a free slug — please shorten the title"), 409);
    }

    internal static BlockNode DeepCopy(BlockNode source, bool newIds = true) => new()
    {
        Id = newIds ? $"blk_{Nanoid.Generate()}" : source.Id,
        Type = source.Type,
        Props = new Dictionary<string, object>(source.Props),
        Children = source.Children?.Select(child => DeepCopy(child, newIds)).ToList()
    };
}

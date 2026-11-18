using System.ComponentModel;
using LandingBuilder.Api.Services;
using LandingBuilder.Shared.DTOs;
using Microsoft.AspNetCore.Http.Extensions;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace LandingBuilder.Api.Mcp.Tools;

[McpServerToolType]
public sealed class PageTools(McpToolExecutor tools, IPagesAppService pages, IPageEditingAppService editing, IHttpContextAccessor http)
{
    [McpServerTool(Name = "list_pages", ReadOnly = true, OpenWorld = false)]
    [Description("List page summaries. Filter by domain, draft/published status or text in the title/slug. Use an empty domain for the default zone.")]
    public Task<CallToolResult> ListPages(string? domain = null, string? status = null, string? search = null, int page = 1, int pageSize = 20) =>
        tools.RunAsync(async user =>
        {
            var result = await pages.ListAsync(user, domain, status, search, page, pageSize);
            return new { items = result.Items.Select(item => PageResult(item)), result.Total, result.Page, result.PageSize };
        });

    [McpServerTool(Name = "get_page", ReadOnly = true, OpenWorld = false)]
    [Description("Read the whole page, including its root block tree, metadata and revision.")]
    public Task<CallToolResult> GetPage(string pageId) => tools.RunAsync(async user =>
        await pages.GetAsync(user, pageId) is { } page
            ? new { page, previewUrl = PreviewUrl(page.Id), publicUrl = PublicUrl(page.Domain, page.Slug, page.IsHome, page.Status) }
            : null, pageId);

    [McpServerTool(Name = "create_page", Destructive = false, OpenWorld = false)]
    [Description("Create a draft page with an empty section root. Use a slug of 3–64 lowercase letters, digits or hyphens.")]
    public Task<CallToolResult> CreatePage(string title, string slug, string? domain = null) =>
        tools.RunAsync(async user => PageResult(await pages.CreateAsync(user, new CreatePageRequest(slug, title, domain))));

    [McpServerTool(Name = "update_page_metadata", Destructive = true, OpenWorld = true)]
    [Description("Update supplied page metadata at expectedRevision. Use clearDomain or clearSeo to clear those values. Changes to published pages are live immediately.")]
    public Task<CallToolResult> UpdatePageMetadata(string pageId, long expectedRevision, string? title = null, string? slug = null,
        string? domain = null, bool clearDomain = false, SeoDto? seo = null, bool clearSeo = false) =>
        tools.RunAsync(async user => PageResult(await editing.UpdateMetadataAsync(user, pageId, expectedRevision,
            title, slug, domain, clearDomain, seo, clearSeo), publicEffect: true), pageId);

    [McpServerTool(Name = "duplicate_page", Destructive = false, OpenWorld = false)]
    [Description("Duplicate a page as a draft with new block IDs and shared form and media references.")]
    public Task<CallToolResult> DuplicatePage(string pageId, long expectedRevision) =>
        tools.RunAsync(async user => PageResult(await pages.DuplicateAsync(user, pageId, expectedRevision)));

    [McpServerTool(Name = "delete_page", Destructive = true, OpenWorld = true)]
    [Description("Permanently delete a draft page. A published page must be unpublished first.")]
    public Task<CallToolResult> DeletePage(string pageId, long expectedRevision) =>
        tools.RunAsync(async user => McpToolExecutor.Deleted(await pages.DeleteAsync(user, pageId, expectedRevision), pageId), pageId);

    [McpServerTool(Name = "get_page_outline", ReadOnly = true, OpenWorld = false)]
    [Description("Get just the block tree IDs, types and hierarchy for choosing blocks to edit.")]
    public Task<CallToolResult> GetPageOutline(string pageId) =>
        tools.RunAsync(user => editing.GetOutlineAsync(user, pageId), pageId);

    [McpServerTool(Name = "get_block", ReadOnly = true, OpenWorld = false)]
    [Description("Read an individual block's properties and its subtree.")]
    public Task<CallToolResult> GetBlock(string pageId, string blockId) =>
        tools.RunAsync(user => editing.GetBlockAsync(user, pageId, blockId), pageId);

    [McpServerTool(Name = "patch_page", Destructive = true, OpenWorld = true)]
    [Description("Apply a batch of insert_block, update_block_props, remove_block_props, move_block, remove_block or copy_block operations atomically. On insertion, omitted props use defaults and omitted block IDs are generated. Indices are zero-based after removal for move. Each supplied prop replaces the whole value. Null is a value. Edits to published pages are live immediately.")]
    public Task<CallToolResult> PatchPage(string pageId, long expectedRevision, List<PagePatchOperationDto> operations) =>
        tools.RunAsync(async user => await editing.PatchAsync(user, pageId, expectedRevision, operations) is { } result
            ? new { page = PageResult(result.Page, publicEffect: true), result.AffectedBlockIds } : null, pageId);

    [McpServerTool(Name = "validate_page", ReadOnly = true, OpenWorld = false)]
    [Description("Check the current page against the catalog, references, domain and tree constraints.")]
    public Task<CallToolResult> ValidatePage(string pageId) =>
        tools.RunAsync(async user => await editing.ValidateAsync(user, pageId) is { } issues
            ? new { pageId, valid = issues.Count == 0, issues } : null, pageId);

    [McpServerTool(Name = "publish_page", Destructive = false, OpenWorld = true)]
    [Description("Publish the current content to visitors on its assigned domain.")]
    public Task<CallToolResult> PublishPage(string pageId, long expectedRevision) =>
        tools.RunAsync(async user => PageResult(await pages.PublishAsync(user, pageId, expectedRevision), publicEffect: true), pageId);

    [McpServerTool(Name = "unpublish_page", Destructive = true, OpenWorld = true)]
    [Description("Remove the page from public access and return it to draft status.")]
    public Task<CallToolResult> UnpublishPage(string pageId, long expectedRevision) =>
        tools.RunAsync(async user => PageResult(await pages.UnpublishAsync(user, pageId, expectedRevision)), pageId);

    [McpServerTool(Name = "set_home_page", Destructive = true, OpenWorld = true)]
    [Description("Make this page the home page for its zone. This replaces the previous home assignment.")]
    public Task<CallToolResult> SetHomePage(string pageId, long expectedRevision) =>
        tools.RunAsync(async user => PageResult(await pages.SetHomeAsync(user, pageId, expectedRevision), publicEffect: true), pageId);

    [McpServerTool(Name = "get_page_preview", ReadOnly = true, OpenWorld = false)]
    [Description("Get a browser preview URL and page revision. The browser requires a separate signed-in session.")]
    public Task<CallToolResult> GetPagePreview(string pageId) => tools.RunAsync(async user =>
        await pages.GetAsync(user, pageId) is { } page
            ? new { pageId, page.Title, page.Status, page.Revision, previewUrl = PreviewUrl(pageId) } : null, pageId);

    private object? PageResult(PageSummaryDto? page, bool publicEffect = false) => page is null ? null : new
    {
        page.Id, page.Title, page.Slug, page.Domain, page.Status, page.IsHome, page.CreatedAt, page.UpdatedAt, page.PublishedAt, page.Revision,
        previewUrl = PreviewUrl(page.Id),
        publicUrl = PublicUrl(page.Domain, page.Slug, page.IsHome, page.Status),
        changesAreLive = publicEffect && page.Status == "published"
    };

    private string PreviewUrl(string id)
    {
        var request = http.HttpContext!.Request;
        return UriHelper.BuildAbsolute(request.Scheme, request.Host, request.PathBase, $"/preview/{id}");
    }

    private string? PublicUrl(string? domain, string slug, bool isHome, string status)
    {
        if (status != "published") return null;
        var request = http.HttpContext!.Request;
        var host = domain is null ? request.Host : new HostString(domain);
        return UriHelper.BuildAbsolute(request.Scheme, host, request.PathBase, isHome ? "/" : $"/{slug}");
    }

}

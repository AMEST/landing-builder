using LandingBuilder.Api.Mappers;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Api.Services;

public sealed class PageEditingAppService(IPagesAppService pages, IPageValidationAppService validation) : IPageEditingAppService
{
    public const int MaxOperations = 200;

    public async Task<PageOutlineDto?> GetOutlineAsync(string userId, string pageId) =>
        await pages.GetAsync(userId, pageId) is { } page ? new(pageId, page.Revision, Outline(page.Root)) : null;

    public async Task<BlockDto?> GetBlockAsync(string userId, string pageId, string blockId) =>
        await pages.GetAsync(userId, pageId) is { } page ? FindDto(page.Root, blockId) : null;

    public async Task<List<PageValidationIssueDto>?> ValidateAsync(string userId, string pageId) =>
        await pages.GetAsync(userId, pageId) is { } page ? await validation.ValidateAsync(userId, page.ToEntity()) : null;

    public async Task<PageSummaryDto?> UpdateMetadataAsync(string userId, string pageId, long expectedRevision, string? title,
        string? slug, string? domain, bool clearDomain, SeoDto? seo, bool clearSeo)
    {
        var page = await pages.GetAsync(userId, pageId);
        if (page is null) return null;
        return await pages.UpdateAsync(userId, pageId, new UpdatePageRequest(
            title ?? page.Title, slug ?? page.Slug, page.Status, clearDomain ? null : domain ?? page.Domain,
            clearSeo ? null : seo ?? page.Seo, page.Root, expectedRevision));
    }

    public async Task<PagePatchResultDto?> PatchAsync(string userId, string pageId, long expectedRevision,
        IReadOnlyList<PagePatchOperationDto> operations)
    {
        var page = await pages.GetAsync(userId, pageId);
        if (page is null) return null;
        if (page.Revision != expectedRevision) throw PagesAppService.Conflict();
        if (operations is not { Count: >= 1 and <= MaxOperations })
            throw new DomainValidationException("invalid_patch", $"Provide between 1 and {MaxOperations} operations.");

        var defaults = operations.Any(operation => operation?.Op == "insert_block")
            ? await validation.GetBlockDefaultsAsync(userId)
            : null;
        var root = PagesAppService.DeepCopy(page.Root.ToBlockNode(), newIds: false);
        var affected = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < operations.Count; index++)
        {
            try
            {
                Apply(root, operations[index], affected, defaults);
                // Check each intermediate tree to keep following operations unambiguous and bounded.
                var (valid, code) = BlockTreeValidator.Validate(root);
                if (!valid) throw new DomainValidationException(code!, "The patch violates block ID, depth or count constraints.");
            }
            catch (DomainValidationException error)
            {
                throw new DomainValidationException(error.Code, error.Message, error.StatusCode, new { operationIndex = index });
            }
        }

        var saved = await pages.UpdateAsync(userId, pageId, new UpdatePageRequest(
            page.Title, page.Slug, page.Status, page.Domain, page.Seo, root.ToBlockDto(), expectedRevision));
        return saved is null ? null : new(saved, affected.ToList());
    }

    private static void Apply(BlockNode root, PagePatchOperationDto operation,
        HashSet<string> affected, IReadOnlyDictionary<string, Dictionary<string, object>>? defaults)
    {
        if (operation is null) throw Invalid("An operation object is required.");
        switch (operation.Op)
        {
            case "insert_block":
                var (destination, _) = Find(root, operation.ParentId);
                var inserted = BuildBlock(operation.Block ?? throw Invalid("An inserted block is required."), defaults!);
                Insert(destination, operation.Index, inserted);
                affected.Add(inserted.Id);
                break;
            case "update_block_props":
                var (updated, _) = Find(root, operation.BlockId);
                var props = operation.Props ?? throw Invalid("Provide props to update.");
                foreach (var (key, value) in props) updated.Props[key] = value;
                affected.Add(updated.Id);
                break;
            case "remove_block_props":
                var (edited, _) = Find(root, operation.BlockId);
                foreach (var key in operation.Keys ?? throw Invalid("Provide property keys to remove."))
                {
                    if (string.IsNullOrEmpty(key)) throw Invalid("Property keys must be nonempty.");
                    edited.Props.Remove(key);
                }
                affected.Add(edited.Id);
                break;
            case "move_block":
                var (moved, formerParent) = Find(root, operation.BlockId);
                var (newParent, _) = Find(root, operation.ParentId);
                if (formerParent is null || Locate(moved, newParent.Id, null) is not null)
                    throw Invalid("A block cannot move into its own subtree, and the root cannot move.");
                formerParent.Children!.Remove(moved);
                Insert(newParent, operation.Index, moved);
                affected.Add(moved.Id);
                break;
            case "remove_block":
                var (removed, parent) = Find(root, operation.BlockId);
                if (parent is null) throw Invalid("The root cannot be removed.");
                parent.Children!.Remove(removed);
                affected.Add(removed.Id);
                break;
            case "copy_block":
                var (original, _) = Find(root, operation.BlockId);
                var (copyParent, _) = Find(root, operation.ParentId);
                var copy = PagesAppService.DeepCopy(original);
                Insert(copyParent, operation.Index, copy);
                affected.Add(copy.Id);
                break;
            default:
                throw Invalid("Unknown patch operation.");
        }
    }

    private static BlockNode BuildBlock(PagePatchBlockDto block,
        IReadOnlyDictionary<string, Dictionary<string, object>> defaults, int depth = 0)
    {
        if (block is null || depth > BlockTreeValidator.MaxDepth)
            throw Invalid("Invalid inserted subtree.");
        var props = block.Type is not null && defaults.TryGetValue(block.Type, out var values)
            ? new Dictionary<string, object>(values)
            : [];
        if (block.Props is not null)
            foreach (var (key, value) in block.Props) props[key] = value;
        return new BlockNode
        {
            Id = block.Id ?? $"blk_{Nanoid.Generate()}",
            Type = block.Type ?? string.Empty,
            Props = props,
            Children = block.Children?.Select(child => BuildBlock(child, defaults, depth + 1)).ToList()
        };
    }

    private static void Insert(BlockNode parent, int? index, BlockNode block)
    {
        var children = parent.Children ??= [];
        if (index is null || index.Value < 0 || index.Value > children.Count)
            throw Invalid("Use a zero-based index in the destination's current children array.");
        children.Insert(index.Value, block);
    }

    private static (BlockNode Node, BlockNode? Parent) Find(BlockNode root, string? id) =>
        Locate(root, id, null) ?? throw new DomainValidationException("not_found", "The block does not exist.", 404);

    private static (BlockNode Node, BlockNode? Parent)? Locate(BlockNode root, string? id, BlockNode? parent)
    {
        if (root.Id == id) return (root, parent);
        if (root.Children is not null)
            foreach (var child in root.Children)
                if (Locate(child, id, root) is { } found) return found;
        return null;
    }

    private static BlockDto? FindDto(BlockDto root, string id)
    {
        if (root.Id == id) return root;
        if (root.Children is not null)
            foreach (var child in root.Children)
                if (FindDto(child, id) is { } found) return found;
        return null;
    }

    private static BlockOutlineDto Outline(BlockDto root) =>
        new(root.Id, root.Type, root.Children?.Select(Outline).ToList() ?? []);

    private static DomainValidationException Invalid(string message) => new("invalid_patch", message);
}

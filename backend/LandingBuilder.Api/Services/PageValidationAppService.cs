using System.Text.Json;
using LandingBuilder.Api.Mcp;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Shared.DTOs;
using MongoDB.Bson;

namespace LandingBuilder.Api.Services;

public sealed class PageValidationAppService(
    BlockCatalog catalog, IFormRepository forms, IMediaRepository media,
    IVirtualHostRepository domains) : IPageValidationAppService
{
    public async Task<IReadOnlyDictionary<string, Dictionary<string, object>>> GetBlockDefaultsAsync(string userId) =>
        (await catalog.GetRequiredAsync()).Blocks.ToDictionary(
            block => block.Key, block => ReadDefaults(block.Value), StringComparer.Ordinal);

    public async Task<List<PageValidationIssueDto>> ValidateAsync(string userId, Page page, bool requireCatalog = true)
    {
        var issues = new List<PageValidationIssueDto>();
        if (!SlugValidator.IsValid(page.Slug))
            issues.Add(new("invalid_slug", null, "slug", "Slug must match ^[a-z0-9-]{3,64}$."));
        if (page.Domain is { } domain && (!VirtualHostValidator.IsValid(domain) || !await domains.DomainExistsAsync(domain)))
            issues.Add(new("unknown_domain", null, "domain", "The page's domain is not registered."));

        var (valid, code) = BlockTreeValidator.Validate(page.Root);
        if (!valid)
        {
            issues.Add(new(code!, page.Root?.Id, "root", $"Use unique nonempty IDs, at most {BlockTreeValidator.MaxBlocks} blocks and depth {BlockTreeValidator.MaxDepth}."));
            return issues;
        }

        var contract = requireCatalog ? await catalog.GetRequiredAsync() : await catalog.GetAsync();
        if (contract is null) return issues;
        var references = new Dictionary<(string Kind, string Id), bool>();
        await ValidateBlockAsync(page.Root, true);
        return issues;

        async Task ValidateBlockAsync(BlockNode block, bool isRoot)
        {
            if (!contract.Blocks.TryGetValue(block.Type, out var definition))
            {
                issues.Add(new("unknown_block_type", block.Id, "type", "Use a block type from the catalog."));
            }
            else
            {
                if ((isRoot || block.Children is { Count: > 0 }) && !definition.GetProperty("isContainer").GetBoolean())
                    issues.Add(new("invalid_children", block.Id, "children", "Only container blocks can be the root or have children."));

                var effectiveProps = ReadDefaults(definition);
                foreach (var (key, value) in block.Props) effectiveProps[key] = value;
                var props = JsonSerializer.SerializeToElement(effectiveProps);
                foreach (var (path, message) in BlockPropertySchema.Validate(props, definition.GetProperty("schema"), "props"))
                    issues.Add(new("invalid_property", block.Id, path, message));

                foreach (var field in definition.GetProperty("references").EnumerateObject())
                {
                    var isArray = field.Name.EndsWith("/*", StringComparison.Ordinal);
                    var name = isArray ? field.Name[..^2] : field.Name;
                    if (!props.TryGetProperty(name, out var value)) continue;
                    var kind = field.Value.GetString()!;
                    if (isArray && value.ValueKind == JsonValueKind.Array)
                    {
                        var index = 0;
                        foreach (var item in value.EnumerateArray())
                            await ValidateReferenceAsync(block.Id, $"props.{name}[{index++}]", kind, item);
                    }
                    else if (!isArray)
                        await ValidateReferenceAsync(block.Id, $"props.{name}", kind, value);
                }
            }

            if (block.Children is not null)
                foreach (var child in block.Children) await ValidateBlockAsync(child, false);
        }

        async Task ValidateReferenceAsync(string blockId, string path, string kind, JsonElement value)
        {
            if (value.ValueKind != JsonValueKind.String || value.GetString() is not { Length: > 0 } reference) return;
            if (kind == "media" && ObjectId.TryParse(reference, out _))
            {
                issues.Add(new("invalid_reference", blockId, path, "Use the URL /api/media/{id} for library media."));
                return;
            }
            var id = kind == "media" ? LocalMediaId(reference) : reference;
            if (id is null) return; // Media fields also accept external and ordinary site-relative URLs.
            if (!references.TryGetValue((kind, id), out var exists))
            {
                exists = ObjectId.TryParse(id, out _) && (kind == "form"
                    ? await forms.GetByIdAsync(id) is not null
                    : await media.GetMetaByIdAsync(id) is not null);
                references[(kind, id)] = exists;
            }
            if (!exists) issues.Add(new("unknown_reference", blockId, path, $"The referenced {kind} does not exist."));
        }
    }

    private static string? LocalMediaId(string value)
    {
        const string prefix = "/api/media/";
        if (!value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return null;
        return value[prefix.Length..].Split('?', '#')[0];
    }

    private static Dictionary<string, object> ReadDefaults(JsonElement definition) =>
        definition.GetProperty("defaultProps").EnumerateObject()
            .ToDictionary(property => property.Name, property => (object)property.Value, StringComparer.Ordinal);
}

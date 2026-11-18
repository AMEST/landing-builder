using System.Text.Json;
using LandingBuilder.Api.Authorization;
using LandingBuilder.Api.Mcp;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Services;
using LandingBuilder.Core.Settings;
using Microsoft.Extensions.Options;

namespace LandingBuilder.Api.Services;

public sealed class McpCatalogAppService(BlockCatalog catalog, IUserRepository users, IOptions<MediaOptions> media,
    IOptions<SecurityOptions> security) : IMcpCatalogAppService
{
    public async Task<object> GetServerInfoAsync(string userId)
    {
        var user = await users.GetByIdAsync(userId);
        if (user is not { IsActive: true })
            throw new DomainValidationException("forbidden", "Insufficient permissions.", 403);
        var data = await catalog.GetRequiredAsync();
        return new
        {
            sdkVersion = McpExtensions.SdkVersion,
            protocolVersions = McpExtensions.ProtocolVersions,
            transport = "streamable_http",
            schemaVersion = 1,
            catalogVersion = data.Version,
            role = user.Role,
            permissions = UserPermissions.ForRole(user.Role),
            tools = McpToolPermissions.ForRole(user.Role).Order().ToArray(),
            limits = new
            {
                maxDepth = BlockTreeValidator.MaxDepth,
                maxBlocks = BlockTreeValidator.MaxBlocks,
                maxPatchOperations = PageEditingAppService.MaxOperations,
                maxPageSize = 100,
                maxMediaBytes = McpTransportLimits.MediaBytes(media.Value),
                maxRequestBytes = McpTransportLimits.RequestBytes(media.Value),
                allowedMediaMime = media.Value.AllowedMime
            },
            allowUnsafeHtml = security.Value.AllowUnsafeHtml,
            customStyles = true,
            publishedEditsAreLive = true
        };
    }

    public async Task<object> ListBlocksAsync(string userId)
    {
        var data = await catalog.GetRequiredAsync();
        return new
        {
            catalogVersion = data.Version,
            blocks = data.Blocks.Values.Select(block => new
            {
                type = block.GetProperty("type"),
                label = block.GetProperty("label"),
                description = block.GetProperty("description"),
                isContainer = block.GetProperty("isContainer")
            }).ToArray()
        };
    }

    public async Task<object> GetBlockCatalogAsync(string userId, IReadOnlyList<string>? types)
    {
        var data = await catalog.GetRequiredAsync();
        var blocks = types?.Distinct(StringComparer.Ordinal).Select(type =>
            type is not null && data.Blocks.TryGetValue(type, out var block)
                ? block
                : throw new DomainValidationException("unknown_block_type", "Use a block type returned by list_blocks.")).ToArray();
        return new { schemaVersion = 1, catalogVersion = data.Version, blocks = blocks ?? data.Blocks.Values.ToArray() };
    }

    public async Task<JsonElement> GetPageRecipesAsync(string userId) => (await catalog.GetRequiredAsync()).Recipes;
}

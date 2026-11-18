using System.ComponentModel;
using LandingBuilder.Api.Services;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace LandingBuilder.Api.Mcp.Tools;

[McpServerToolType]
public sealed class CatalogTools(McpToolExecutor tools, IMcpCatalogAppService catalog)
{
    [McpServerTool(Name = "get_server_info", ReadOnly = true, OpenWorld = false)]
    [Description("Get protocol versions, capabilities, permissions, publishing behavior and current server limits.")]
    public Task<CallToolResult> GetServerInfo() => tools.RunAsync(catalog.GetServerInfoAsync);

    [McpServerTool(Name = "list_blocks", ReadOnly = true, OpenWorld = false)]
    [Description("List the available block types and what each block does.")]
    public Task<CallToolResult> ListBlocks() => tools.RunAsync(catalog.ListBlocksAsync);

    [McpServerTool(Name = "get_block_catalog", ReadOnly = true, OpenWorld = false)]
    [Description("Get complete block contracts and examples. Omit types to return the whole catalog.")]
    public Task<CallToolResult> GetBlockCatalog(string[]? types = null) => tools.RunAsync(user => catalog.GetBlockCatalogAsync(user, types));

    [McpServerTool(Name = "get_page_recipes", ReadOnly = true, OpenWorld = false)]
    [Description("Get example compositions for a hero, benefits, contact details and a form. Set existing form IDs and media URLs. The server can generate block IDs on insertion.")]
    public Task<CallToolResult> GetPageRecipes() => tools.RunAsync(async user => new { recipes = await catalog.GetPageRecipesAsync(user) });
}

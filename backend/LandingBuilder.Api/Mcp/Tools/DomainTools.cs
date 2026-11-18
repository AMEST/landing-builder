using System.ComponentModel;
using LandingBuilder.Api.Services;
using LandingBuilder.Shared.DTOs;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace LandingBuilder.Api.Mcp.Tools;

[McpServerToolType]
public sealed class DomainTools(McpToolExecutor tools, IVirtualHostsAppService domains)
{
    [McpServerTool(Name = "list_domains", ReadOnly = true, OpenWorld = false)]
    [Description("List registered virtual hosts. Filter by a domain name fragment.")]
    public Task<CallToolResult> ListDomains(string? search = null, int page = 1, int pageSize = 20) =>
        tools.RunAsync(async user => ToolPage.From((await domains.ListAsync(user))
            .Where(domain => search is null || domain.Domain.Contains(search, StringComparison.OrdinalIgnoreCase)), page, pageSize));

    [McpServerTool(Name = "get_domain", ReadOnly = true, OpenWorld = false)]
    [Description("Read a registered virtual host by ID.")]
    public Task<CallToolResult> GetDomain(string domainId) =>
        tools.RunAsync(user => domains.GetAsync(user, McpToolExecutor.RequireId(domainId)), domainId);

    [McpServerTool(Name = "create_domain", Destructive = false, OpenWorld = true)]
    [Description("Register a virtual host with the builder. DNS records and certificates are configured separately.")]
    public Task<CallToolResult> CreateDomain(string domain) =>
        tools.RunAsync(user => domains.CreateAsync(user, new CreateVirtualHostRequest(domain)));

    [McpServerTool(Name = "delete_domain", Destructive = true, OpenWorld = true)]
    [Description("Delete a virtual host. Move its pages before deleting it.")]
    public Task<CallToolResult> DeleteDomain(string domainId) => tools.RunAsync(async user =>
        McpToolExecutor.Deleted(await domains.DeleteAsync(user, McpToolExecutor.RequireId(domainId)), domainId), domainId);
}

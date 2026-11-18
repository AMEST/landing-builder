using System.ComponentModel;
using LandingBuilder.Api.Services;
using LandingBuilder.Shared.DTOs;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace LandingBuilder.Api.Mcp.Tools;

[McpServerToolType]
public sealed class SiteSettingsTools(McpToolExecutor tools, ISiteSettingsAppService settings)
{
    [McpServerTool(Name = "get_site_settings", ReadOnly = true, OpenWorld = false)]
    [Description("Read the site's appearance, SEO defaults and language.")]
    public Task<CallToolResult> GetSiteSettings() => tools.RunAsync(settings.GetAsync);

    [McpServerTool(Name = "update_site_settings", Destructive = true, OpenWorld = true)]
    [Description("Replace site appearance and SEO defaults. Read current settings first and include the fields you want to retain. Changes affect all public pages.")]
    public Task<CallToolResult> UpdateSiteSettings(SiteSettingsDto siteSettings) =>
        tools.RunAsync(user => settings.UpdateAsync(user, siteSettings));
}

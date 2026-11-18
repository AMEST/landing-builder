using System.Reflection;
using LandingBuilder.Api.Authorization;
using LandingBuilder.Api.Mcp.Tools;
using ModelContextProtocol.Server;

namespace LandingBuilder.Api.Mcp;

internal static class McpToolPermissions
{
    private static readonly (Type Type, string? Permission)[] Groups =
    [
        (typeof(CatalogTools), null),
        (typeof(PageTools), UserPermissions.Pages),
        (typeof(MediaTools), UserPermissions.Media),
        (typeof(FormTools), UserPermissions.Forms),
        (typeof(SubmissionTools), UserPermissions.Submissions),
        (typeof(DomainTools), UserPermissions.Domains),
        (typeof(SiteSettingsTools), UserPermissions.Settings)
    ];

    public static IReadOnlyList<Type> Types { get; } = Array.AsReadOnly(Groups.Select(group => group.Type).ToArray());

    private static readonly Dictionary<string, string?> Permissions = Groups.SelectMany(group => group.Type.GetMethods()
        .Select(method => method.GetCustomAttribute<McpServerToolAttribute>())
        .OfType<McpServerToolAttribute>()
        .Select(tool => (Name: tool.Name ?? throw new InvalidOperationException("Every tool needs an explicit name."), group.Permission)))
        .ToDictionary(tool => tool.Name, tool => tool.Permission, StringComparer.Ordinal);

    public static IEnumerable<string> ForRole(string role) => Permissions.Keys.Where(name => Allows(name, role));

    public static bool Allows(string name, string? role) =>
        role is not null && LandingBuilder.Core.Models.UserRoles.All.Contains(role)
        && Permissions.TryGetValue(name, out var permission)
        && (permission is null || UserPermissions.Allows(role, permission));

    public static string? ForTool(string name) => Permissions[name];
}

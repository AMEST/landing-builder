using LandingBuilder.Core.Models;

namespace LandingBuilder.Api.Authorization;

public static class UserPermissions
{
    public const string Pages = "pages.manage";
    public const string Forms = "forms.manage";
    public const string Media = "media.manage";
    public const string Submissions = "submissions.manage";
    public const string Domains = "domains.manage";
    public const string Settings = "settings.manage";
    public const string Users = "users.manage";
    public const string ContentBackup = "backup.content.manage";
    public const string MediaBackup = "backup.media.manage";
    public const string Mcp = "mcp.manage";
    public const string DomainOptions = "pages.domain-options";
    public const string FormOptions = "submissions.form-options";

    public static IReadOnlyList<string> All { get; } = Array.AsReadOnly(new[]
        { Pages, Forms, Media, Submissions, Domains, Settings, Users, ContentBackup, MediaBackup, Mcp, DomainOptions, FormOptions });

    public static string[] ForRole(string role) => role switch
    {
        UserRoles.Admin => All.ToArray(),
        UserRoles.Editor => new[] { Pages, Forms, Media, Submissions, MediaBackup, DomainOptions, FormOptions },
        UserRoles.Manager => new[] { Submissions, FormOptions },
        _ => Array.Empty<string>()
    };

    public static bool Allows(string role, string permission) => ForRole(role).Contains(permission, StringComparer.Ordinal);
}

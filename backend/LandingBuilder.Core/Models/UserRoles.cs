namespace LandingBuilder.Core.Models;

public static class UserRoles
{
    public const string Admin = "admin";
    public const string Editor = "editor";
    public const string Manager = "manager";
    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
        { Admin, Editor, Manager };
}

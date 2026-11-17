using System.Text.RegularExpressions;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;

namespace LandingBuilder.Api.Services;

public static partial class UserValidation
{
    [GeneratedRegex("^[a-z0-9_-]{3,32}$", RegexOptions.CultureInvariant)]
    private static partial Regex LoginPattern();

    public static string NormalizeLogin(string? login) => (login ?? "").Trim().ToLowerInvariant();

    public static bool IsValidPassword(string? password) =>
        !string.IsNullOrWhiteSpace(password) && password.Length is >= 8 and <= 128;

    public static void EnsurePassword(string? password, IPreferredLanguageService language)
    {
        if (!IsValidPassword(password))
            throw new DomainValidationException("weak_password",
                language.Text("Пароль должен содержать от 8 до 128 символов", "Password must contain 8 to 128 characters"));
    }

    public static void EnsureLogin(string login, IPreferredLanguageService language)
    {
        if (!LoginPattern().IsMatch(login))
            throw new DomainValidationException("invalid_login",
                language.Text("Логин: 3–32 символа a-z, 0-9, _ или -", "Login must contain 3–32 characters: a-z, 0-9, _ or -"));
    }

    public static void EnsureRole(string? role, IPreferredLanguageService language)
    {
        if (role is null || !UserRoles.All.Contains(role))
            throw new DomainValidationException("invalid_role",
                language.Text("Допустимые роли: admin, editor, manager", "Allowed roles: admin, editor, manager"));
    }
}

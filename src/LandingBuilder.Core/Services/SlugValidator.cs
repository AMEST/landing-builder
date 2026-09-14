using System.Text.RegularExpressions;

namespace LandingBuilder.Core.Services;

public static partial class SlugValidator
{
    [GeneratedRegex("^[a-z0-9-]{3,64}$")]
    private static partial Regex SlugRegex();

    public static bool IsValid(string? slug) =>
        !string.IsNullOrWhiteSpace(slug) && SlugRegex().IsMatch(slug);
}
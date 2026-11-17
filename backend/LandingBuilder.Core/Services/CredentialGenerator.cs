using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace LandingBuilder.Core.Services;

public static partial class CredentialGenerator
{
    [GeneratedRegex("[^a-z]")]
    private static partial Regex NonLetterRegex();

    private static readonly string[] Words =
    {
        "falcon", "orbit", "lamp", "cactus", "nebula", "comet", "spark", "harbor",
        "crystal", "phantom", "zephyr", "meadow", "echo", "fable", "glacier", "mantis",
        "raven", "sierra", "tundra", "ember", "violet", "willow", "yarrow", "zenith"
    };

    public static string GenerateLogin() => $"admin_{PickWord()}";

    public static string GeneratePassword() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();

    private static string PickWord()
    {
        var w = Words[RandomNumberGenerator.GetInt32(Words.Length)];
        return NonLetterRegex().Replace(w.ToLowerInvariant(), "");
    }
}

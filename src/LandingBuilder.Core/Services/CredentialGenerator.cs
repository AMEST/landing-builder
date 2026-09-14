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

    public static string GeneratePassword()
    {
        var rnd = Random.Shared;
        var words = new List<string>();
        var pool = new List<string>(Words);
        for (var i = 0; i < 4; i++)
        {
            var idx = rnd.Next(pool.Count);
            words.Add(pool[idx]);
            pool.RemoveAt(idx);
        }
        var digits = rnd.Next(10, 100).ToString("00");
        return $"{string.Join('-', words)}-{digits}";
    }

    private static string PickWord()
    {
        var w = Words[Random.Shared.Next(Words.Length)];
        return NonLetterRegex().Replace(w.ToLowerInvariant(), "");
    }
}
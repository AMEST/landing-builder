namespace LandingBuilder.Api.Services;

public enum PreferredLanguage
{
    English,
    Russian
}

public interface IPreferredLanguageService
{
    PreferredLanguage Language { get; }
    string Text(string russian, string english);
}

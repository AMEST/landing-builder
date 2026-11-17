using LandingBuilder.Api.Services;
using Microsoft.AspNetCore.Http;

namespace LandingBuilder.Tests.Api.Services;

public class PreferredLanguageServiceTests
{
    private static PreferredLanguageService Service(string acceptLanguage) =>
        new(TestLanguage.Accessor(acceptLanguage));

    [Theory]
    // Браузерный заголовок: русский первый.
    [InlineData("ru-RU,ru;q=0.9,en-US;q=0.8,en;q=0.7", PreferredLanguage.Russian)]
    [InlineData("ru", PreferredLanguage.Russian)]
    [InlineData("RU-ru", PreferredLanguage.Russian)]
    [InlineData("ru-BY", PreferredLanguage.Russian)]
    [InlineData("en-US;q=0.8,ru;q=0.9", PreferredLanguage.Russian)]
    [InlineData("en-US,ru-RU;q=0.9", PreferredLanguage.English)] // без q у en-US приоритет 1
    // Английский выше, равен или не упоминается.
    [InlineData("en-US, ru;q=0.8", PreferredLanguage.English)]
    [InlineData("ru-RU;q=0.8, en-US;q=0.9", PreferredLanguage.English)]
    [InlineData("ru-RU;q=0.8, en-US;q=0.8", PreferredLanguage.English)]
    [InlineData("en-GB", PreferredLanguage.English)]
    [InlineData("de,fr;q=0.9", PreferredLanguage.English)]
    // Заведомо некорректные значения — не исключение, а предсказуемый выбор.
    [InlineData("q=0.9", PreferredLanguage.English)]
    [InlineData(";;;", PreferredLanguage.English)]
    [InlineData(", ,", PreferredLanguage.English)]
    [InlineData("ru-RU;q=abc", PreferredLanguage.Russian)]
    [InlineData("ru-RU;q=NaN", PreferredLanguage.Russian)]
    [InlineData("ru-RU;q=1.5", PreferredLanguage.Russian)]
    [InlineData("ru-RU;q=-1", PreferredLanguage.Russian)]
    [InlineData("ru-RU;q=0", PreferredLanguage.English)]
    [InlineData("", PreferredLanguage.English)]
    public void ShouldSelectExpectedLanguage_WhenAcceptLanguageIsParsed(string header, PreferredLanguage expected) =>
        Service(header).Language.Should().Be(expected);

    [Fact]
    public void ShouldSelectEnglish_WhenAcceptLanguageIsAbsent() =>
        new PreferredLanguageService(new HttpContextAccessor()).Language.Should().Be(PreferredLanguage.English);

    [Fact]
    public void ShouldNotThrow_WhenHeaderValueIsNull()
    {
        // StringValues допускает явный null в значении — парсер обязан его пережить:
        // иначе исключение из обработчика ошибок замаскировало бы исходную ошибку.
        var http = new DefaultHttpContext();
        http.Request.Headers["Accept-Language"] = new string?[] { null };

        var act = () => new PreferredLanguageService(new HttpContextAccessor { HttpContext = http }).Language;

        act.Should().NotThrow().Which.Should().Be(PreferredLanguage.English);
    }

    [Fact]
    public void ShouldSelectEnglish_WhenRussianHasLowerPriorityThanHeaderInEarlierLine()
    {
        var http = new DefaultHttpContext();
        http.Request.Headers["Accept-Language"] = new[] { "en-US,en;q=0.9", "ru-RU;q=0.5" };

        var act = () => new PreferredLanguageService(new HttpContextAccessor { HttpContext = http }).Language;

        act.Should().NotThrow().Which.Should().Be(PreferredLanguage.English);
    }

    [Fact]
    public void ShouldReturnExpectedText_WhenLanguageIsRussian() =>
        Service("ru-RU, en-US;q=0.8").Text("Поле «Имя» обязательно", "Field 'Name' is required")
            .Should().Be("Поле «Имя» обязательно");

    [Fact]
    public void ShouldReturnExpectedText_WhenLanguageIsEnglish() =>
        Service("en-US, ru-RU;q=0.8").Text("Поле «Имя» обязательно", "Field 'Name' is required")
            .Should().Be("Field 'Name' is required");
}
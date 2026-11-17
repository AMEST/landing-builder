using LandingBuilder.Api.Services;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Settings;
using LandingBuilder.Shared.DTOs;
using Microsoft.Extensions.Options;

namespace LandingBuilder.Tests.Api.Services;

public class SiteSettingsAppServiceTests
{
    private readonly ISiteSettingsRepository _settings = A.Fake<ISiteSettingsRepository>();
    private readonly SiteSettingsAppService _sut;

    public SiteSettingsAppServiceTests()
    {
        _sut = new SiteSettingsAppService(
            _settings, Options.Create(new SecurityOptions { AllowUnsafeHtml = true }), A.Fake<IUserAccessAppService>());
    }

    private static SiteSettingsAppService CreateWithSecurity(bool allowUnsafeHtml, out ISiteSettingsRepository repo)
    {
        repo = A.Fake<ISiteSettingsRepository>();
        var settingsRepo = repo;
        return new SiteSettingsAppService(
            settingsRepo, Options.Create(new SecurityOptions { AllowUnsafeHtml = allowUnsafeHtml }), A.Fake<IUserAccessAppService>());
    }

    [Fact]
    public async Task ShouldReturnEmptyDto_WhenNoSettingsStored()
    {
        A.CallTo(() => _settings.GetAsync()).Returns((SiteSettings?)null);

        var result = await _sut.GetAsync("user");

        result.SiteTitle.Should().BeNull();
        result.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public async Task ShouldReturnMappedSettings_WhenStored()
    {
        A.CallTo(() => _settings.GetAsync())
            .Returns(new SiteSettings { Id = "s", SiteTitle = "Title", Language = "ru" });

        var result = await _sut.GetAsync("user");

        result.SiteTitle.Should().Be("Title");
        result.Language.Should().Be("ru");
    }

    [Fact]
    public async Task ShouldUpsertAndReturn_WhenUpdating()
    {
        var dto = new SiteSettingsDto("Title", null, null, null, null, "ru", null);
        A.CallTo(() => _settings.UpsertAsync(A<SiteSettings>._))
            .Returns(new SiteSettings { SiteTitle = "Title", Language = "ru" });

        var result = await _sut.UpdateAsync("user", dto);

        result.SiteTitle.Should().Be("Title");
        A.CallTo(() => _settings.UpsertAsync(A<SiteSettings>._)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task ShouldReturnEmptyPublicSettings_WhenNothingStored()
    {
        A.CallTo(() => _settings.GetAsync()).Returns((SiteSettings?)null);

        var result = await _sut.GetPublicAsync();

        result.SiteTitle.Should().BeNull();
        result.AllowUnsafeHtml.Should().BeTrue();
    }

    [Fact]
    public async Task ShouldIncludePublicFields_WhenSettingsStored()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(new SiteSettings
        {
            SiteTitle = "Title",
            Favicon = "/favicon.ico",
            CustomCss = "body{}",
            Language = "ru"
        });

        var result = await _sut.GetPublicAsync();

        result.SiteTitle.Should().Be("Title");
        result.Favicon.Should().Be("/favicon.ico");
        result.CustomCss.Should().Be("body{}");
        result.Language.Should().Be("ru");
        result.AllowUnsafeHtml.Should().BeTrue();
    }

    [Fact]
    public async Task ShouldReportUnsafeHtmlDisabled_WhenSecurityDisallows()
    {
        var sut = CreateWithSecurity(false, out _);

        var result = await sut.GetPublicAsync();

        result.AllowUnsafeHtml.Should().BeFalse();
    }
}

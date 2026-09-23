using LandingBuilder.Api.Mappers;
using LandingBuilder.Core.Models;
using LandingBuilder.Shared.DTOs;

namespace LandingBuilder.Tests.Api.Mappers;

public class SiteSettingsMapperTests
{
    [Fact]
    public void ShouldRoundTripSettings_WhenMappingThroughDto()
    {
        var settings = new SiteSettings
        {
            Id = "singleton",
            SiteTitle = "Title",
            Favicon = "/favicon.ico",
            CustomCss = "body{}",
            MetaDescription = "desc",
            OgImage = "/og.png",
            Language = "ru",
            UpdatedAt = new DateTime(2024, 2, 2, 0, 0, 0, DateTimeKind.Utc)
        };

        var entity = settings.ToDto().ToEntity();

        settings.ToDto().SiteTitle.Should().Be("Title");
        entity.SiteTitle.Should().Be("Title");
        entity.Favicon.Should().Be("/favicon.ico");
        entity.CustomCss.Should().Be("body{}");
        entity.MetaDescription.Should().Be("desc");
        entity.OgImage.Should().Be("/og.png");
        entity.Language.Should().Be("ru");
        entity.UpdatedAt.Should().Be(settings.UpdatedAt);
    }

    [Fact]
    public void ShouldMapNulls_WhenDtoFieldsAreNull()
    {
        var dto = new SiteSettingsDto(null, null, null, null, null, null, null);

        var entity = dto.ToEntity();

        entity.SiteTitle.Should().BeEmpty();
        entity.Favicon.Should().BeNull();
    }
}
using LandingBuilder.Core.Services;

namespace LandingBuilder.Tests.Core;

public class SlugValidatorTests
{
    [Theory]
    [InlineData("abc")]
    [InlineData("a-b-c")]
    [InlineData("1234567890")]
    [InlineData("my-landing-page-2024")]
    public void ShouldReturnTrue_WhenSlugIsValid(string slug)
    {
        SlugValidator.IsValid(slug).Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ab")]
    [InlineData("ABC")]
    [InlineData("a_b")]
    [InlineData("a b")]
    [InlineData("a.b")]
    public void ShouldReturnFalse_WhenSlugIsInvalid(string? slug)
    {
        SlugValidator.IsValid(slug).Should().BeFalse();
    }

    [Fact]
    public void ShouldReturnTrue_WhenSlugHasMaxLength()
    {
        SlugValidator.IsValid(new string('a', 64)).Should().BeTrue();
    }

    [Fact]
    public void ShouldReturnFalse_WhenSlugIsTooLong()
    {
        SlugValidator.IsValid(new string('a', 65)).Should().BeFalse();
    }
}
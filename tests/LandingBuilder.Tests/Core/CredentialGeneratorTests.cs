using System.Text.RegularExpressions;
using LandingBuilder.Core.Services;

namespace LandingBuilder.Tests.Core;

public class CredentialGeneratorTests
{
    [Fact]
    public void Should_ReturnPrefixedLogin_WhenGenerated()
    {
        CredentialGenerator.GenerateLogin().Should().MatchRegex("^admin_[a-z]+$");
    }

    [Fact]
    public void Should_ReturnRandomHexPassword_WhenPasswordIsGenerated()
    {
        var password = CredentialGenerator.GeneratePassword();

        password.Should().MatchRegex("^[a-f0-9]{48}$");
    }

    [Fact]
    public void Should_ReturnDifferentPasswords_WhenGeneratedRepeatedly()
    {
        Enumerable.Range(0, 50).Select(_ => CredentialGenerator.GeneratePassword())
            .Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void Should_ReturnValidPassword_WhenGenerated()
    {
        CredentialGenerator.GeneratePassword().Length.Should().BeInRange(8, 128);
    }

    [Fact]
    public void Should_ReturnValidLogins_WhenCalledRepeatedly()
    {
        var regex = new Regex("^admin_[a-z]+$");

        for (var i = 0; i < 50; i++)
            regex.IsMatch(CredentialGenerator.GenerateLogin()).Should().BeTrue();
    }
}

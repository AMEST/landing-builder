using System.Text.RegularExpressions;
using LandingBuilder.Core.Services;

namespace LandingBuilder.Tests.Core;

public class CredentialGeneratorTests
{
    [Fact]
    public void ShouldReturnPrefixedLogin_WhenGenerated()
    {
        CredentialGenerator.GenerateLogin().Should().MatchRegex("^admin_[a-z]+$");
    }

    [Fact]
    public void ShouldMatchWordPattern_WhenPasswordGenerated()
    {
        var password = CredentialGenerator.GeneratePassword();

        password.Should().MatchRegex("^[a-z]+-[a-z]+-[a-z]+-[a-z]+-[0-9]{2}$");
    }

    [Fact]
    public void ShouldUseDistinctWords_WhenPasswordGenerated()
    {
        var password = CredentialGenerator.GeneratePassword();
        var words = password.Split('-')[..4];

        words.Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void ShouldReturnDigitsInRange_WhenPasswordGenerated()
    {
        var password = CredentialGenerator.GeneratePassword();
        var digits = int.Parse(password[^2..]);

        digits.Should().BeInRange(10, 99);
    }

    [Fact]
    public void ShouldReturnValidLogins_WhenCalledRepeatedly()
    {
        var regex = new Regex("^admin_[a-z]+$");

        for (var i = 0; i < 50; i++)
            regex.IsMatch(CredentialGenerator.GenerateLogin()).Should().BeTrue();
    }
}
using LandingBuilder.Api.Services;

namespace LandingBuilder.Tests.Api.Services;

public class CsvFormatTests
{
    [Fact]
    public void ShouldReturnQuotedEmptyString_WhenValueIsNull()
    {
        CsvFormat.Escape(null).Should().Be("\"\"");
    }

    [Fact]
    public void ShouldWrapValueInQuotes_WhenValueIsPlain()
    {
        CsvFormat.Escape("hello").Should().Be("\"hello\"");
    }

    [Fact]
    public void ShouldDoubleQuotes_WhenValueContainsQuote()
    {
        CsvFormat.Escape("say \"hi\"").Should().Be("\"say \"\"hi\"\"\"");
    }

    [Theory]
    [InlineData("=SUM(A1)")]
    [InlineData("+1")]
    [InlineData("-1")]
    [InlineData("@cmd")]
    public void ShouldPrefixApostrophe_WhenValueLooksLikeFormula(string value)
    {
        CsvFormat.Escape(value).Should().Be($"\"'{value}\"");
    }

    [Fact]
    public void ShouldNotPrefixApostrophe_WhenValueIsNormal()
    {
        CsvFormat.Escape("John").Should().Be("\"John\"");
    }
}
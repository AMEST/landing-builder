using LandingBuilder.Core.Services;

namespace LandingBuilder.Tests.Core;

public class NanoidTests
{
    private const string Alphabet = "useandom-26T198340PX75pxJACKVERYMINDBUSHWOLF_GQZbfghjklqvwyzrict";

    [Fact]
    public void ShouldReturn21Chars_WhenSizeNotSpecified()
    {
        Nanoid.Generate().Should().HaveLength(21);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(8)]
    [InlineData(50)]
    public void ShouldReturnRequestedLength_WhenSizeSpecified(int size)
    {
        Nanoid.Generate(size).Should().HaveLength(size);
    }

    [Fact]
    public void ShouldUseOnlyAlphabetChars_WhenGenerated()
    {
        var value = Nanoid.Generate(200);

        value.All(c => Alphabet.Contains(c)).Should().BeTrue();
    }

    [Fact]
    public void ShouldReturnDifferentValues_WhenCalledTwice()
    {
        Nanoid.Generate().Should().NotBe(Nanoid.Generate());
    }
}
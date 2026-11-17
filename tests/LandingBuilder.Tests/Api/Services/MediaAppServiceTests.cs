using LandingBuilder.Api.Services;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Core.Settings;
using Microsoft.Extensions.Options;

namespace LandingBuilder.Tests.Api.Services;

public class MediaAppServiceTests
{
    private readonly IMediaRepository _media = A.Fake<IMediaRepository>();
    private readonly IOptions<MediaOptions> _options = Options.Create(new MediaOptions
    {
        MaxSizeMb = 1,
        AllowedMime = new[] { "image/png", "image/jpeg" }
    });
    private readonly MediaAppService _sut;

    public MediaAppServiceTests() =>
        _sut = new MediaAppService(_media, _options, TestLanguage.EnglishPreferred(), A.Fake<IUserAccessAppService>());

    private static MediaFile Meta(string id = "m1") => new()
    {
        Id = id,
        FileName = "abc.png",
        OriginalName = "photo.png",
        ContentType = "image/png",
        Size = 10,
        UploadDate = DateTime.UtcNow
    };

    [Fact]
    public async Task ShouldThrow_WhenUploadedFileIsEmpty()
    {
        var act = () => _sut.UploadAsync("user", new MemoryStream(), "a.png", "a.png", "image/png", 0);

        var ex = (await act.Should().ThrowAsync<DomainValidationException>()).Which;
        ex.Code.Should().Be("empty_file");
    }

    [Fact]
    public async Task ShouldThrow_WhenFileExceedsSizeLimit()
    {
        var act = () => _sut.UploadAsync("user", new MemoryStream(), "a.png", "a.png", "image/png", 2 * 1024 * 1024);

        var ex = (await act.Should().ThrowAsync<DomainValidationException>()).Which;
        ex.Code.Should().Be("file_too_large");
    }

    [Fact]
    public async Task ShouldThrow_WhenMimeTypeIsNotAllowed()
    {
        var act = () => _sut.UploadAsync("user", new MemoryStream(), "a.exe", "a.exe", "application/octet-stream", 10);

        var ex = (await act.Should().ThrowAsync<DomainValidationException>()).Which;
        ex.Code.Should().Be("unsupported_type");
    }

    [Fact]
    public async Task ShouldSaveWithGeneratedName_WhenUploadIsValid()
    {
        string? savedName = null;
        string? savedOriginal = null;
        string? savedContentType = null;
        A.CallTo(() => _media.SaveAsync(A<Stream>._, A<string>._, A<string>._, A<string>._, A<string?>._))
            .Invokes((Stream _, string name, string original, string ct, string? __) =>
            {
                savedName = name;
                savedOriginal = original;
                savedContentType = ct;
            })
            .Returns(Meta());

        var result = await _sut.UploadAsync("user", new MemoryStream(new byte[10]), "photo.png", "photo.png", "image/png", 10);

        savedName.Should().NotBeNull();
        savedName!.Should().EndWith(".png");
        Path.GetFileNameWithoutExtension(savedName).Should().HaveLength(21);
        savedOriginal.Should().Be("photo.png");
        savedContentType.Should().Be("image/png");
        result.Id.Should().Be("m1");
        result.Url.Should().Be("/api/media/m1");
    }

    [Fact]
    public async Task ShouldAcceptMimeWithParameters_WhenUploading()
    {
        A.CallTo(() => _media.SaveAsync(A<Stream>._, A<string>._, A<string>._, A<string>._, A<string?>._))
            .Returns(Meta());

        var result = await _sut.UploadAsync(
            "user", new MemoryStream(new byte[10]), "a.png", "a.png", "image/png; charset=binary", 10);

        result.Id.Should().Be("m1");
    }

    [Fact]
    public async Task ShouldReturnNull_WhenMediaMetaIsMissing()
    {
        A.CallTo(() => _media.GetMetaByIdAsync("missing")).Returns((MediaFile?)null);

        (await _sut.GetAsync("missing")).Should().BeNull();
    }

    [Fact]
    public async Task ShouldReturnNull_WhenMediaStreamIsMissing()
    {
        A.CallTo(() => _media.GetMetaByIdAsync("m1")).Returns(Meta());
        A.CallTo(() => _media.OpenReadByIdAsync("m1")).Returns((Stream?)null);

        (await _sut.GetAsync("m1")).Should().BeNull();
    }

    [Fact]
    public async Task ShouldReturnContent_WhenMediaExists()
    {
        A.CallTo(() => _media.GetMetaByIdAsync("m1")).Returns(Meta());
        A.CallTo(() => _media.OpenReadByIdAsync("m1")).Returns(new MemoryStream(new byte[3]));

        var result = await _sut.GetAsync("m1");

        result.Should().NotBeNull();
        result!.Meta.Id.Should().Be("m1");
    }

    [Fact]
    public async Task ShouldReturnNullMeta_WhenMediaIsMissing()
    {
        A.CallTo(() => _media.GetMetaByIdAsync("missing")).Returns((MediaFile?)null);

        (await _sut.GetMetaAsync("user", "missing")).Should().BeNull();
    }

    [Fact]
    public async Task ShouldMapAllMedia_WhenListing()
    {
        A.CallTo(() => _media.GetAllAsync()).Returns(new List<MediaFile> { Meta("m1"), Meta("m2") });

        var result = await _sut.ListAsync("user");

        result.Should().HaveCount(2);
        result.Select(m => m.Url).Should().Equal("/api/media/m1", "/api/media/m2");
    }

    [Fact]
    public async Task ShouldDelegate_WhenDeletingMedia()
    {
        A.CallTo(() => _media.DeleteAsync("m1")).Returns(true);

        (await _sut.DeleteAsync("user", "m1")).Should().BeTrue();
    }

    [Theory]
    [InlineData("ru-RU, en-US;q=0.8", "Файл пуст")]
    [InlineData("en-US, ru-RU;q=0.8", "The file is empty")]
    public async Task ShouldLocalizeError_WhenUploadedFileIsEmpty(string acceptLanguage, string expectedMessage)
    {
        var sut = new MediaAppService(_media, _options, TestLanguage.For(acceptLanguage), A.Fake<IUserAccessAppService>());

        var act = () => sut.UploadAsync("user", new MemoryStream(), "a.png", "a.png", "image/png", 0);
        var ex = (await act.Should().ThrowAsync<DomainValidationException>()).Which;

        ex.Code.Should().Be("empty_file");
        ex.Message.Should().Be(expectedMessage);
    }
}

using System.IO.Compression;
using System.Text;
using System.Text.Json;
using LandingBuilder.Api.Services;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Core.Settings;
using LandingBuilder.Shared.DTOs;
using Microsoft.Extensions.Options;

namespace LandingBuilder.Tests.Api.Services;

public class BackupAppServiceTests
{
    private readonly IPageRepository _pages = A.Fake<IPageRepository>();
    private readonly IVirtualHostRepository _hosts = A.Fake<IVirtualHostRepository>();
    private readonly IFormRepository _forms = A.Fake<IFormRepository>();
    private readonly ISubmissionRepository _submissions = A.Fake<ISubmissionRepository>();
    private readonly ISiteSettingsRepository _settings = A.Fake<ISiteSettingsRepository>();
    private readonly IMediaRepository _media = A.Fake<IMediaRepository>();
    private readonly BackupAppService _sut;

    public BackupAppServiceTests()
    {
        // Русский Accept-Language: проверки ниже сверяют русские формулировки ошибок.
        _sut = new BackupAppService(
            _pages, _hosts, _forms, _submissions, _settings, _media,
            Options.Create(new BackupOptions { MaxContentMb = 1, MaxMediaMb = 1 }),
            TestLanguage.For(TestLanguage.Russian), A.Fake<IUserAccessAppService>());
    }

    private static BlockDto Block() => new("root", "section", new Dictionary<string, object>());
    private static PageDto PageDto(string slug = "home", string? domain = null, bool isHome = false, BlockDto? root = null) =>
        new("507f1f77bcf86cd799439011", slug, "Title", domain, "draft", isHome,
            DateTime.UtcNow, DateTime.UtcNow, null, null, root ?? Block());
    private static VirtualHostDto HostDto(string domain = "example.com") =>
        new("507f1f77bcf86cd799439012", domain, DateTime.UtcNow, 0);
    private static FormFullDto FormDto(string id = "form-1") =>
        new(id, "Form", DateTime.UtcNow,
            new List<FormFieldDto> { new("name", "Name", "text", true, null, null, null) },
            "Send", "Thanks", null, null);

    private static BackupContentDto Content(
        List<PageDto>? pages = null, List<FormFullDto>? forms = null,
        List<VirtualHostDto>? hosts = null, string version = "1") =>
        new(version, DateTime.UtcNow, null,
            hosts ?? new List<VirtualHostDto>(),
            pages ?? new List<PageDto> { PageDto() },
            forms ?? new List<FormFullDto> { FormDto() },
            new List<BackupSubmissionDto>());

    private static byte[] Json(object value) => JsonSerializer.SerializeToUtf8Bytes(value);

    private static byte[] BuildZip(string manifestJson, Dictionary<string, byte[]> files)
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            var manifestEntry = zip.CreateEntry("manifest.json");
            using (var stream = manifestEntry.Open())
                stream.Write(Encoding.UTF8.GetBytes(manifestJson));

            foreach (var (id, bytes) in files)
            {
                var entry = zip.CreateEntry($"media/{id}");
                using var stream = entry.Open();
                stream.Write(bytes);
            }
        }
        return ms.ToArray();
    }

    [Fact]
    public async Task ShouldExportContentJson_WhenRequested()
    {
        A.CallTo(() => _settings.GetAsync()).Returns(new SiteSettings { Id = "s", SiteTitle = "Title" });
        A.CallTo(() => _hosts.GetAllAsync()).Returns(new List<VirtualHost> { new() { Id = "vh", Domain = "example.com" } });
        A.CallTo(() => _pages.GetAllAsync()).Returns(new List<Page>
        {
            new() { Id = "p1", Slug = "home", Domain = "example.com", Title = "Home", Root = new BlockNode { Id = "r", Type = "section" } }
        });
        A.CallTo(() => _forms.GetAllAsync()).Returns(new List<Form> { new() { Id = "f1", Name = "Form" } });
        A.CallTo(() => _submissions.GetAllAsync(null, null, null, null))
            .Returns(new List<Submission> { new() { Id = "s1", FormId = "f1" } });

        var result = await _sut.ExportContentAsync("user");

        result.ContentType.Should().Be("application/json; charset=utf-8");
        result.FileName.Should().StartWith("landing-backup-content-").And.EndWith(".json");
        var content = JsonSerializer.Deserialize<BackupContentDto>(result.Content,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        content!.SchemaVersion.Should().Be("1");
        content.VirtualHosts.Should().HaveCount(1);
        content.VirtualHosts[0].Domain.Should().Be("example.com");
        content.Pages.Should().HaveCount(1);
        content.Pages[0].Domain.Should().Be("example.com");
        content.Forms.Should().HaveCount(1);
        content.Submissions.Should().HaveCount(1);
    }

    [Fact]
    public async Task ShouldThrow_WhenContentExceedsLimit()
    {
        var content = new byte[2 * 1024 * 1024];

        var act = () => _sut.ImportContentAsync("user", content);

        var ex = (await act.Should().ThrowAsync<DomainValidationException>()).Which;
        ex.Code.Should().Be("backup_too_large");
    }

    [Fact]
    public async Task ShouldThrow_WhenContentIsNotJson()
    {
        var act = () => _sut.ImportContentAsync("user", Encoding.UTF8.GetBytes("not json"));

        var ex = (await act.Should().ThrowAsync<DomainValidationException>()).Which;
        ex.Code.Should().Be("invalid_backup");
    }

    [Fact]
    public async Task ShouldThrow_WhenSchemaVersionUnsupported()
    {
        var act = () => _sut.ImportContentAsync("user", Json(Content(version: "99")));

        var ex = (await act.Should().ThrowAsync<DomainValidationException>()).Which;
        ex.Code.Should().Be("unsupported_backup_version");
    }

    [Fact]
    public async Task ShouldThrow_WhenPageHasNoSlug()
    {
        var content = Content(pages: new List<PageDto> { PageDto(slug: "") });

        var act = () => _sut.ImportContentAsync("user", Json(content));

        var ex = (await act.Should().ThrowAsync<DomainValidationException>()).Which;
        ex.Code.Should().Be("invalid_backup");
    }

    [Fact]
    public async Task ShouldThrow_WhenPageHasNoRoot()
    {
        var content = Content(pages: new List<PageDto> { PageDto() with { Root = null! } });

        var act = () => _sut.ImportContentAsync("user", Json(content));

        var ex = (await act.Should().ThrowAsync<DomainValidationException>()).Which;
        ex.Message.Should().Contain("блочного дерева");
    }

    [Fact]
    public async Task ShouldThrow_WhenSlugsAreDuplicated()
    {
        var content = Content(pages: new List<PageDto> { PageDto("dup"), PageDto("dup") });

        var act = () => _sut.ImportContentAsync("user", Json(content));

        var ex = (await act.Should().ThrowAsync<DomainValidationException>()).Which;
        ex.Message.Should().Contain("Дублирующийся slug");
    }

    [Fact]
    public async Task ShouldFailImport_WhenDuplicateDomainSlug()
    {
        var hosts = new List<VirtualHostDto> { HostDto("example.com") };
        var pages = new List<PageDto>
        {
            PageDto("about", "example.com"),
            PageDto("about", "example.com")
        };
        var content = Content(pages: pages, hosts: hosts);

        var act = () => _sut.ImportContentAsync("user", Json(content));

        var ex = (await act.Should().ThrowAsync<DomainValidationException>()).Which;
        ex.Message.Should().Contain("Дублирующийся slug");
    }

    [Fact]
    public async Task ShouldThrow_WhenMultipleHomePages()
    {
        var content = Content(pages: new List<PageDto> { PageDto("a", isHome: true), PageDto("b", isHome: true) });

        var act = () => _sut.ImportContentAsync("user", Json(content));

        var ex = (await act.Should().ThrowAsync<DomainValidationException>()).Which;
        ex.Message.Should().Contain("Несколько домашних страниц");
    }

    [Fact]
    public async Task ShouldFailImport_WhenMultipleHomesInDomainZone()
    {
        var hosts = new List<VirtualHostDto> { HostDto("example.com") };
        var pages = new List<PageDto>
        {
            PageDto("a", "example.com", isHome: true),
            PageDto("a2", "example.com", isHome: true)
        };
        var content = Content(pages: pages, hosts: hosts);

        var act = () => _sut.ImportContentAsync("user", Json(content));

        var ex = (await act.Should().ThrowAsync<DomainValidationException>()).Which;
        ex.Message.Should().Contain("Несколько домашних страниц");
    }

    [Fact]
    public async Task ShouldFailImport_WhenUnknownDomainReferenced()
    {
        var pages = new List<PageDto> { PageDto("about", "example.com") };
        var content = Content(pages: pages);

        var act = () => _sut.ImportContentAsync("user", Json(content));

        var ex = (await act.Should().ThrowAsync<DomainValidationException>()).Which;
        ex.Message.Should().Contain("незарегистрированному");
    }

    [Fact]
    public async Task ShouldFailImport_WhenInvalidVirtualHostDomain()
    {
        var hosts = new List<VirtualHostDto> { HostDto("http://example.com") };
        var content = Content(hosts: hosts);

        var act = () => _sut.ImportContentAsync("user", Json(content));

        var ex = (await act.Should().ThrowAsync<DomainValidationException>()).Which;
        ex.Message.Should().Contain("Некорректный домен");
    }

    [Fact]
    public async Task ShouldImportEmptyDomain_AsDefaultZone()
    {
        var content = Content(pages: new List<PageDto> { PageDto("about", domain: "") });
        IReadOnlyCollection<Page>? inserted = null;
        A.CallTo(() => _pages.InsertManyAsync(A<IReadOnlyCollection<Page>>._))
            .Invokes((IReadOnlyCollection<Page> items) => inserted = items);

        await _sut.ImportContentAsync("user", Json(content));

        inserted.Should().NotBeNull();
        inserted!.Single().Domain.Should().BeNull();
    }

    [Fact]
    public async Task ShouldCanonicalizePageDomain_WhenImporting()
    {
        var hosts = new List<VirtualHostDto> { HostDto("example.com") };
        var content = Content(
            pages: new List<PageDto> { PageDto("about", domain: "Example.COM.") },
            hosts: hosts);
        IReadOnlyCollection<Page>? inserted = null;
        A.CallTo(() => _pages.InsertManyAsync(A<IReadOnlyCollection<Page>>._))
            .Invokes((IReadOnlyCollection<Page> items) => inserted = items);

        await _sut.ImportContentAsync("user", Json(content));

        inserted.Should().NotBeNull();
        inserted!.Single().Domain.Should().Be("example.com");
    }

    [Fact]
    public async Task ShouldCanonicalizeHostDomain_WhenImporting()
    {
        var hosts = new List<VirtualHostDto> { HostDto("Example.COM.") };
        var content = Content(
            pages: new List<PageDto> { PageDto("about", domain: "example.com") },
            hosts: hosts);
        IReadOnlyCollection<VirtualHost>? inserted = null;
        A.CallTo(() => _hosts.InsertManyAsync(A<IReadOnlyCollection<VirtualHost>>._))
            .Invokes((IReadOnlyCollection<VirtualHost> items) => inserted = items);

        await _sut.ImportContentAsync("user", Json(content));

        inserted.Should().NotBeNull();
        inserted!.Single().Domain.Should().Be("example.com");
    }

    [Fact]
    public async Task ShouldThrow_WhenFormHasNoId()
    {
        var content = Content(forms: new List<FormFullDto> { FormDto(id: "") });

        var act = () => _sut.ImportContentAsync("user", Json(content));

        var ex = (await act.Should().ThrowAsync<DomainValidationException>()).Which;
        ex.Message.Should().Contain("Форма без Id");
    }

    [Fact]
    public async Task ShouldThrow_WhenFormIdsAreDuplicated()
    {
        var content = Content(forms: new List<FormFullDto> { FormDto("dup"), FormDto("dup") });

        var act = () => _sut.ImportContentAsync("user", Json(content));

        var ex = (await act.Should().ThrowAsync<DomainValidationException>()).Which;
        ex.Message.Should().Contain("Дублирующийся Id");
    }

    [Fact]
    public async Task ShouldReplaceAllContent_WhenImportIsValid()
    {
        var content = Content(
            pages: new List<PageDto> { PageDto("home", isHome: true), PageDto("about") },
            forms: new List<FormFullDto> { FormDto("f1") });
        A.CallTo(() => _settings.GetAsync()).Returns(new SiteSettings { Id = "s", SiteTitle = "Title" });

        var result = await _sut.ImportContentAsync("user", Json(content));

        result.Pages.Should().Be(2);
        result.Forms.Should().Be(1);
        A.CallTo(() => _hosts.DeleteAllAsync()).MustHaveHappenedOnceExactly();
        A.CallTo(() => _hosts.InsertManyAsync(A<IReadOnlyCollection<VirtualHost>>._)).MustHaveHappenedOnceExactly();
        A.CallTo(() => _pages.DeleteAllAsync()).MustHaveHappenedOnceExactly();
        A.CallTo(() => _pages.InsertManyAsync(A<IReadOnlyCollection<Page>>._)).MustHaveHappenedOnceExactly();
        A.CallTo(() => _forms.DeleteAllAsync()).MustHaveHappenedOnceExactly();
        A.CallTo(() => _submissions.DeleteAllAsync()).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task ShouldRoundTripVirtualHosts_WhenExportingAndImporting()
    {
        A.CallTo(() => _hosts.GetAllAsync()).Returns(new List<VirtualHost> { new() { Id = "vh", Domain = "example.com" } });
        A.CallTo(() => _pages.GetAllAsync()).Returns(new List<Page>
        {
            new() { Id = "p1", Slug = "about", Domain = "example.com", Title = "About", Root = new BlockNode { Id = "r", Type = "section" } }
        });
        A.CallTo(() => _forms.GetAllAsync()).Returns(new List<Form>());
        A.CallTo(() => _submissions.GetAllAsync(null, null, null, null)).Returns(new List<Submission>());

        var exported = await _sut.ExportContentAsync("user");
        var roundTrip = JsonSerializer.Deserialize<BackupContentDto>(exported.Content,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        var result = await _sut.ImportContentAsync("user", exported.Content);

        roundTrip!.VirtualHosts.Should().HaveCount(1);
        roundTrip.VirtualHosts[0].Domain.Should().Be("example.com");
        result.Pages.Should().Be(1);
        A.CallTo(() => _hosts.DeleteAllAsync()).MustHaveHappenedOnceExactly();
        A.CallTo(() => _hosts.InsertManyAsync(A<IReadOnlyCollection<VirtualHost>>._))
            .WhenArgumentsMatch(args => ((IReadOnlyCollection<VirtualHost>)args[0]!).Single().Domain == "example.com")
            .MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task ShouldSkipSettingsUpsert_WhenBackupHasNoSettings()
    {
        await _sut.ImportContentAsync("user", Json(Content()));

        A.CallTo(() => _settings.UpsertAsync(A<SiteSettings>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task ShouldExportMediaZipWithManifest_WhenRequested()
    {
        A.CallTo(() => _media.GetAllAsync()).Returns(new List<MediaFile>
        {
            new() { Id = "m1", FileName = "a.png", OriginalName = "a.png", ContentType = "image/png", Size = 3 }
        });
        A.CallTo(() => _media.ReadAllBytesAsync("m1")).Returns(new byte[] { 1, 2, 3 });

        var result = await _sut.ExportMediaAsync("user");

        result.ContentType.Should().Be("application/zip");
        result.FileName.Should().Contain("media").And.EndWith(".zip");
        using var zip = new ZipArchive(new MemoryStream(result.Content), ZipArchiveMode.Read);
        zip.GetEntry("manifest.json").Should().NotBeNull();
        zip.GetEntry("media/m1").Should().NotBeNull();
    }

    [Fact]
    public async Task ShouldSkipMissingMediaFiles_WhenExporting()
    {
        A.CallTo(() => _media.GetAllAsync()).Returns(new List<MediaFile>
        {
            new() { Id = "m1", FileName = "a.png", OriginalName = "a.png", ContentType = "image/png", Size = 0 },
            new() { Id = "m2", FileName = "b.png", OriginalName = "b.png", ContentType = "image/png", Size = 0 }
        });
        A.CallTo(() => _media.ReadAllBytesAsync("m1")).Returns((byte[]?)null);
        A.CallTo(() => _media.ReadAllBytesAsync("m2")).Returns(new byte[] { 1 });

        var result = await _sut.ExportMediaAsync("user");

        using var zip = new ZipArchive(new MemoryStream(result.Content), ZipArchiveMode.Read);
        zip.GetEntry("media/m1").Should().BeNull();
        zip.GetEntry("media/m2").Should().NotBeNull();
    }

    [Fact]
    public async Task ShouldThrow_WhenMediaArchiveExceedsLimit()
    {
        var act = () => _sut.ImportMediaAsync("user", new byte[2 * 1024 * 1024]);

        var ex = (await act.Should().ThrowAsync<DomainValidationException>()).Which;
        ex.Code.Should().Be("backup_too_large");
    }

    [Fact]
    public async Task ShouldThrow_WhenMediaArchiveIsNotZip()
    {
        var act = () => _sut.ImportMediaAsync("user", Encoding.UTF8.GetBytes("not a zip"));

        var ex = (await act.Should().ThrowAsync<DomainValidationException>()).Which;
        ex.Code.Should().Be("invalid_backup");
    }

    [Fact]
    public async Task ShouldThrow_WhenManifestIsMissing()
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
            zip.CreateEntry("other.txt");
        var bytes = ms.ToArray();

        var act = () => _sut.ImportMediaAsync("user", bytes);

        var ex = (await act.Should().ThrowAsync<DomainValidationException>()).Which;
        ex.Message.Should().Contain("manifest.json");
    }

    [Fact]
    public async Task ShouldThrow_WhenManifestVersionIsUnsupported()
    {
        var manifest = new MediaManifestDto("99", new List<MediaManifestEntryDto>());
        var bytes = BuildZip(JsonSerializer.Serialize(manifest), new Dictionary<string, byte[]>());

        var act = () => _sut.ImportMediaAsync("user", bytes);

        var ex = (await act.Should().ThrowAsync<DomainValidationException>()).Which;
        ex.Code.Should().Be("invalid_backup");
    }

    [Fact]
    public async Task ShouldThrow_WhenMediaFileIsMissingFromArchive()
    {
        var manifest = new MediaManifestDto("1", new List<MediaManifestEntryDto>
        {
            new("missing", "f.png", "f.png", "image/png", null, DateTime.UtcNow, 1)
        });
        var bytes = BuildZip(JsonSerializer.Serialize(manifest), new Dictionary<string, byte[]>());

        var act = () => _sut.ImportMediaAsync("user", bytes);

        var ex = (await act.Should().ThrowAsync<DomainValidationException>()).Which;
        ex.Message.Should().Contain("media/missing");
    }

    [Fact]
    public async Task ShouldRestoreMedia_WhenArchiveIsValid()
    {
        var manifest = new MediaManifestDto("1", new List<MediaManifestEntryDto>
        {
            new("m1", "a.png", "a.png", "image/png", null, DateTime.UtcNow, 3)
        });
        var bytes = BuildZip(JsonSerializer.Serialize(manifest), new Dictionary<string, byte[]>
        {
            ["m1"] = new byte[] { 1, 2, 3 }
        });
        IReadOnlyCollection<MediaRestoreItem>? restored = null;
        A.CallTo(() => _media.RestoreManyAsync(A<IReadOnlyCollection<MediaRestoreItem>>._))
            .Invokes((IReadOnlyCollection<MediaRestoreItem> items) => restored = items);

        var result = await _sut.ImportMediaAsync("user", bytes);

        result.MediaFiles.Should().Be(1);
        A.CallTo(() => _media.DeleteAllAsync()).MustHaveHappenedOnceExactly();
        restored.Should().NotBeNull();
        restored!.Single().Id.Should().Be("m1");
        restored.Single().Content.Should().Equal(1, 2, 3);
    }

    [Theory]
    [InlineData("ru-RU, en-US;q=0.8", "Размер бэкапа превышает лимит 1 МБ")]
    [InlineData("en-US, ru-RU;q=0.8", "Backup exceeds the 1 MB limit")]
    public async Task ShouldLocalizeError_WhenContentBackupIsTooLarge(string acceptLanguage, string expectedMessage)
    {
        var sut = new BackupAppService(
            _pages, _hosts, _forms, _submissions, _settings, _media,
            Options.Create(new BackupOptions { MaxContentMb = 1, MaxMediaMb = 1 }),
            TestLanguage.For(acceptLanguage), A.Fake<IUserAccessAppService>());

        var act = () => sut.ImportContentAsync("user", new byte[1024 * 1024 + 1]);
        var ex = (await act.Should().ThrowAsync<DomainValidationException>()).Which;

        ex.Code.Should().Be("backup_too_large");
        ex.Message.Should().Be(expectedMessage);
    }
}

using LandingBuilder.Api.Mcp;
using LandingBuilder.Core.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace LandingBuilder.Tests.Api.Mcp;

public class BlockCatalogTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Should_LoadAvailableCatalog_WhenRunningFromBackendProject(bool generated)
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var backend = root.CreateSubdirectory(Path.Combine("backend", "LandingBuilder.Api"));
            var savedVersion = new string('a', 64);
            var generatedVersion = new string('b', 64);
            await WriteCatalogAsync(root.CreateSubdirectory(Path.Combine("frontend", "mcp")), savedVersion);
            if (generated)
                await WriteCatalogAsync(root.CreateSubdirectory(Path.Combine("frontend", "artifacts", "mcp")), generatedVersion);
            var host = A.Fake<IWebHostEnvironment>();
            A.CallTo(() => host.ContentRootPath).Returns(backend.FullName);

            var catalog = await new BlockCatalog(new ConfigurationBuilder().Build(), host).GetRequiredAsync();

            catalog.Version.Should().Be(generated ? generatedVersion : savedVersion);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task ShouldThrow_CatalogUnavailable_WhenArtifactVersionIsUnsupported()
    {
        var path = Path.Combine(Path.GetTempPath(), $"catalog-{Guid.NewGuid():N}.json");
        await File.WriteAllTextAsync(path, """{"schemaVersion":2}""");
        try
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
                { ["Mcp:CatalogPath"] = path }).Build();
            var host = A.Fake<IWebHostEnvironment>();
            A.CallTo(() => host.ContentRootPath).Returns(Path.GetTempPath());
            var catalog = new BlockCatalog(configuration, host);

            var error = await Assert.ThrowsAsync<DomainValidationException>(() => catalog.GetRequiredAsync());
            error.Code.Should().Be("catalog_unavailable");
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static Task WriteCatalogAsync(DirectoryInfo directory, string version) =>
        File.WriteAllTextAsync(Path.Combine(directory.FullName, "block-catalog.json"), $$"""
            {
              "schemaVersion": 1,
              "catalogVersion": "{{version}}",
              "blocks": [{"type":"section","isContainer":true,"references":{},"defaultProps":{},"schema":{} }],
              "recipes": []
            }
            """);
}

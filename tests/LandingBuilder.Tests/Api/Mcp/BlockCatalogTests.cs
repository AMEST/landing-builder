using LandingBuilder.Api.Mcp;
using LandingBuilder.Core.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace LandingBuilder.Tests.Api.Mcp;

public class BlockCatalogTests
{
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
}

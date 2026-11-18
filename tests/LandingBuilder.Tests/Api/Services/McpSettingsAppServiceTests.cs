using System.Text.Json;
using LandingBuilder.Api.Mcp;
using LandingBuilder.Api.Services;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Shared.DTOs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace LandingBuilder.Tests.Api.Services;

public class McpSettingsAppServiceTests
{
    private readonly IMcpSettingsRepository _settings = A.Fake<IMcpSettingsRepository>();
    private readonly IUserRepository _users = A.Fake<IUserRepository>();
    private readonly McpTokenVerifier _tokens = new();
    private readonly McpSettingsAppService _service;
    private McpSettings _stored = new();

    public McpSettingsAppServiceTests()
    {
        var host = A.Fake<IWebHostEnvironment>();
        A.CallTo(() => host.ContentRootPath).Returns(Path.GetTempPath());
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["Mcp:CatalogPath"] = $"missing-{Guid.NewGuid():N}.json" }).Build();
        _service = new(_settings, _users, A.Fake<IUserAccessAppService>(), new BlockCatalog(config, host), _tokens);
        A.CallTo(() => _settings.GetAsync(A<CancellationToken>._)).ReturnsLazily(() => _stored);
        A.CallTo(() => _users.GetByIdAsync("admin")).Returns(new User { Id = "admin", Role = UserRoles.Admin, Login = "owner", SecurityVersion = 10 });
        A.CallTo(() => _settings.SetCredentialAsync(A<McpSettings>._, "admin", A<long>._))
            .ReturnsLazily((McpSettings credential, string _, long revision) =>
            {
                if (revision != _stored.Revision) return Task.FromResult<McpSettings?>(null);
                credential.Revision = revision + 1;
                credential.Enabled = _stored.Enabled;
                _stored = credential;
                return Task.FromResult<McpSettings?>(credential);
            });
    }

    [Fact]
    public async Task Should_ReturnGeneratedSecretOnce_WhenCreatingAndRevokingToken()
    {
        var issued = await _service.SetTokenAsync("admin", new(0));
        var token = issued.Token!;
        token.Should().MatchRegex("^[a-zA-Z0-9_-]{43}$");
        _stored.OwnerSecurityVersion.Should().Be(10);
        (await _tokens.VerifyAsync(token, _stored.TokenHash!, default)).Should().BeTrue();
        _tokens.WasVerified(token, _stored.TokenHash!).Should().BeTrue();
        _tokens.WasVerified(new string('x', 43), _stored.TokenHash!).Should().BeFalse();
        (await _tokens.VerifyAsync(new string('x', 43), _stored.TokenHash!, default)).Should().BeFalse();
        var serialized = JsonSerializer.Serialize(await _service.GetAsync("admin"));
        serialized.Should().NotContain(token).And.NotContain(_stored.TokenHash!);
        (await _service.RevokeAsync("admin", 1)).HasToken.Should().BeFalse();
    }

    [Fact]
    public async Task Should_StoreCustomSecretVerbatim_WhenReplacingCredential()
    {
        var initial = await _service.SetTokenAsync("admin", new(0));
        var previousId = _stored.TokenId;
        var replacement = new string('~', 32);

        var updated = await _service.SetTokenAsync("admin", new(1, replacement));
        updated.Token.Should().BeNull();
        _stored.TokenId.Should().NotBe(previousId);
        (await _tokens.VerifyAsync(replacement, _stored.TokenHash!, default)).Should().BeTrue();
        (await _tokens.VerifyAsync(initial.Token!, _stored.TokenHash!, default)).Should().BeFalse();
        var error = await Assert.ThrowsAsync<DomainValidationException>(() => _service.RevokeAsync("admin", 1));
        error.Code.Should().Be("version_conflict");
    }

    [Theory]
    [InlineData("short")]
    [InlineData(" 12345678901234567890123456789012")]
    [InlineData("é12345678901234567890123456789012")]
    public async Task ShouldThrow_InvalidToken_WhenCustomSecretBreaksFormat(string token)
    {
        var error = await Assert.ThrowsAsync<DomainValidationException>(() => _service.SetTokenAsync("admin", new(0, token)));
        error.Code.Should().Be("invalid_token");
        _stored.TokenHash.Should().BeNull();
    }

    [Fact]
    public async Task ShouldThrow_CatalogUnavailable_WhenEnablingWithMissingArtifact()
    {
        var error = await Assert.ThrowsAsync<DomainValidationException>(() => _service.SetEnabledAsync("admin", new(true, 0)));
        error.Code.Should().Be("catalog_unavailable");
        A.CallTo(() => _settings.SetEnabledAsync(true, "admin", 0)).MustNotHaveHappened();
    }
}

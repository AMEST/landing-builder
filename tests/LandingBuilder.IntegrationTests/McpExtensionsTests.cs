using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using LandingBuilder.Core.Models;
using LandingBuilder.Shared.DTOs;
using ModelContextProtocol.Client;
using MongoDB.Driver;
using Xunit;

namespace LandingBuilder.IntegrationTests;

[Trait("Category", "Integration")]
[Collection("Mongo integration")]
public class McpExtensionsTests(MongoFixture mongo) : IAsyncLifetime
{
    private const string SettingsPath = "/api/settings/mcp";
    private readonly UserTestApplication _app = mongo.Application;
    private HttpClient _admin = null!;

    public async Task InitializeAsync()
    {
        await _app.StartScenarioAsync();
        _admin = _app.Browser();
        using var login = await _admin.PostAsJsonAsync("/api/auth/login", new { login = _app.Login, password = _app.Password });
        login.EnsureSuccessStatusCode();
    }

    public async Task DisposeAsync()
    {
        _admin.Dispose();
        await _app.DropScenarioAsync();
    }

    [Fact]
    public async Task Should_EnforceLiveSettingsAndCredentialIsolation_WhenClientsConnect()
    {
        using var transport = _app.Browser();
        using var initiallyDisabled = await transport.PostAsJsonAsync("/mcp", new { });
        initiallyDisabled.StatusCode.Should().Be(HttpStatusCode.NotFound);
        initiallyDisabled.Headers.WwwAuthenticate.Should().BeEmpty();
        (await _admin.GetFromJsonAsync<McpSettingsDto>(SettingsPath))!.HasToken.Should().BeFalse();

        var credential = await IssueAsync(0);
        var enabled = await SetEnabledAsync(true, credential.Settings.Revision);
        using var cookieOnly = await _admin.PostAsJsonAsync("/mcp", new { });
        cookieOnly.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        cookieOnly.Headers.WwwAuthenticate.Single().Scheme.Should().Be("Bearer");

        transport.DefaultRequestHeaders.Authorization = new("Bearer", credential.Token);
        using var unknown = await transport.GetAsync("/mcp/missing");
        unknown.StatusCode.Should().Be(HttpStatusCode.NotFound);
        unknown.Content.Headers.ContentType?.MediaType.Should().NotBe("text/html");
        using var unsupported = await transport.PutAsJsonAsync("/mcp", new { });
        unsupported.StatusCode.Should().Be(HttpStatusCode.MethodNotAllowed);
        unsupported.Content.Headers.ContentType?.MediaType.Should().NotBe("text/html");
        using var rest = await transport.GetAsync(SettingsPath);
        rest.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        using var badOrigin = new HttpRequestMessage(HttpMethod.Post, "/mcp");
        badOrigin.Headers.Add("Origin", "https://unrelated.example");
        using var rejectedOrigin = await transport.SendAsync(badOrigin);
        rejectedOrigin.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var disabled = await SetEnabledAsync(false, enabled.Revision);
        disabled.HasToken.Should().BeTrue();
        using var nowDisabled = await transport.PostAsJsonAsync("/mcp", new { });
        nowDisabled.StatusCode.Should().Be(HttpStatusCode.NotFound);
        enabled = await SetEnabledAsync(true, disabled.Revision);
        var replacement = await IssueAsync(enabled.Revision);
        using var stale = await transport.PostAsJsonAsync("/mcp", new { });
        stale.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        transport.DefaultRequestHeaders.Authorization = new("Bearer", replacement.Token);
        await using (var client = await ConnectAsync(transport, "2025-11-25"))
        {
            var names = (await client.ListToolsAsync()).Select(tool => tool.Name);
            names.Should().Contain(["get_block_catalog", "patch_page", "delete_domain"]);
            names.Should().NotContain(["replace_page", "create_user"]);
        }

        using var revoked = await _admin.DeleteAsync(SettingsPath + "/token?expectedRevision=" + replacement.Settings.Revision);
        revoked.EnsureSuccessStatusCode();
        var revokedSettings = await revoked.Content.ReadFromJsonAsync<McpSettingsDto>();
        revokedSettings!.HasToken.Should().BeFalse();
        revokedSettings.Enabled.Should().BeTrue();
        using var revokedConnection = await transport.PostAsJsonAsync("/mcp", new { });
        revokedConnection.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Should_RevokeAccess_WhenOwnerSecurityVersionChanges()
    {
        var credential = await IssueAsync(0);
        await SetEnabledAsync(true, credential.Settings.Revision);
        using var transport = _app.Browser();
        transport.DefaultRequestHeaders.Authorization = new("Bearer", credential.Token);
        await using var client = await ConnectAsync(transport, "2026-07-28");
        (await client.ListToolsAsync()).Should().NotBeEmpty();

        using var changePassword = await _admin.PostAsJsonAsync("/api/auth/change-password",
            new { currentPassword = _app.Password, newPassword = Guid.NewGuid().ToString("N") });
        changePassword.EnsureSuccessStatusCode();
        using var expired = await transport.PostAsJsonAsync("/mcp", new { });
        expired.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Should_RevokeAccess_WhenOwnerIsDemotedOrDeleted(bool delete)
    {
        var login = "mcp_owner";
        var password = Guid.NewGuid().ToString("N");
        using var created = await _admin.PostAsJsonAsync("/api/users", new { login, password, role = "admin" });
        created.EnsureSuccessStatusCode();
        var owner = (await created.Content.ReadFromJsonAsync<UserDto>())!;
        using var ownerBrowser = _app.Browser();
        using var signedIn = await ownerBrowser.PostAsJsonAsync("/api/auth/login", new { login, password });
        signedIn.EnsureSuccessStatusCode();
        using var issued = await ownerBrowser.PostAsJsonAsync(SettingsPath + "/token", new SetMcpTokenRequest(0));
        issued.EnsureSuccessStatusCode();
        var credential = (await issued.Content.ReadFromJsonAsync<McpTokenDto>())!;
        await SetEnabledAsync(true, credential.Settings.Revision);

        using var transport = _app.Browser();
        transport.DefaultRequestHeaders.Authorization = new("Bearer", credential.Token);
        await using var client = await ConnectAsync(transport, "2026-07-28");
        (await client.ListToolsAsync()).Should().HaveCount(38);

        using var changed = delete
            ? await _admin.DeleteAsync($"/api/users/{owner.Id}?expectedRevision={owner.Revision}")
            : await _admin.PatchAsJsonAsync($"/api/users/{owner.Id}/role", new { role = "editor", expectedRevision = owner.Revision });
        changed.EnsureSuccessStatusCode();
        using var forbidden = await transport.PostAsJsonAsync("/mcp", new { });
        forbidden.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Should_KeepCredentialConsistent_WhenTokenRotationRacesEnabledChange()
    {
        var credential = await IssueAsync(0);
        var revision = credential.Settings.Revision;
        var changes = await Task.WhenAll(
            _admin.PutAsJsonAsync(SettingsPath, new SetMcpEnabledRequest(true, revision)),
            _admin.PostAsJsonAsync(SettingsPath + "/token", new SetMcpTokenRequest(revision)));
        using var toggle = changes[0];
        using var rotate = changes[1];
        changes.Select(response => response.StatusCode).Should().BeEquivalentTo([HttpStatusCode.OK, HttpStatusCode.Conflict]);
        var final = (await _admin.GetFromJsonAsync<McpSettingsDto>(SettingsPath))!;
        final.Revision.Should().Be(revision + 1);
        final.HasToken.Should().BeTrue();
        final.Enabled.Should().Be(toggle.IsSuccessStatusCode);
        var stored = await _app.Database.GetCollection<McpSettings>("mcpsettings").Find(_ => true).SingleAsync();
        stored.TokenHash.Should().NotBeNullOrWhiteSpace().And.NotBe(credential.Token);
        if (rotate.IsSuccessStatusCode)
        {
            var issued = await rotate.Content.ReadFromJsonAsync<McpTokenDto>();
            issued!.Settings.Revision.Should().Be(final.Revision);
        }
    }

    [Fact]
    public async Task Should_SaveVersionedPublicContentAndProcessSubmission_WhenUsingOfficialClient()
    {
        var credential = await IssueAsync(0);
        var enabled = await SetEnabledAsync(true, credential.Settings.Revision);
        using var transport = _app.Browser();
        transport.DefaultRequestHeaders.Authorization = new("Bearer", credential.Token);
        await using var client = await ConnectAsync(transport, "2026-07-28");
        (await CallAsync(client, "list_blocks")).GetProperty("blocks").GetArrayLength().Should().Be(14);
        await CallAsync(client, "create_domain", ("domain", "mcp.example.test"));
        var form = await CallAsync(client, "create_form", ("form", new
        {
            name = "Contact form",
            fields = new[] { new { key = "full_name", label = "Full Name", type = "text", required = true } },
            submitLabel = "Send",
            successMessage = "Thanks"
        }));
        var formId = form.GetProperty("id").GetString()!;
        var media = await CallAsync(client, "upload_media", ("fileName", "photo.png"), ("mime", "image/png"), ("base64", "AQIDBA=="));
        var mediaId = media.GetProperty("mediaId").GetString()!;
        media.GetProperty("url").GetString().Should().Be("/api/media/" + mediaId);
        var file = await CallAsync(client, "get_media", ("mediaId", mediaId), ("includeContent", true));
        file.GetProperty("contentBase64").GetString().Should().Be("AQIDBA==");

        var invalidUploads = new[]
        {
            (Base64: "bad!", Mime: "image/png", Code: "invalid_base64"),
            (Base64: "", Mime: "image/png", Code: "empty_file"),
            (Base64: "AQIDBA==", Mime: "text/plain", Code: "unsupported_type"),
            (Base64: Convert.ToBase64String(new byte[4 * 1024 * 1024 + 1]), Mime: "image/png", Code: "file_too_large"),
            (Base64: new string('A', 6 * 1024 * 1024), Mime: "image/png", Code: "file_too_large")
        };
        foreach (var (base64, mime, code) in invalidUploads)
        {
            var error = await client.CallToolAsync("upload_media", new Dictionary<string, object?>
                { ["fileName"] = "photo.png", ["mime"] = mime, ["base64"] = base64 });
            error.IsError.Should().BeTrue();
            error.StructuredContent!.Value.GetProperty("code").GetString().Should().Be(code);
        }

        var draft = await CallAsync(client, "create_page", ("slug", "contact"), ("title", "Contact"), ("domain", "mcp.example.test"));
        var pageId = draft.GetProperty("id").GetString()!;
        var original = (await _admin.GetFromJsonAsync<PageDto>("/api/pages/" + pageId))!;
        var patch = await CallAsync(client, "patch_page", ("pageId", pageId), ("expectedRevision", original.Revision),
            ("operations", new[]
            {
                new { op = "insert_block", parentId = original.Root.Id, index = 0, block = new
                    { type = "image", props = new Dictionary<string, object> { ["src"] = media.GetProperty("url").GetString()! } } },
                new { op = "insert_block", parentId = original.Root.Id, index = 1, block = new
                    { type = "feedback", props = new Dictionary<string, object> { ["formId"] = formId } } }
            }));
        var revision = patch.GetProperty("page").GetProperty("revision").GetInt64();
        using var oldRest = await _admin.PutAsJsonAsync("/api/pages/" + pageId,
            new UpdatePageRequest(original.Title, original.Slug, original.Status, original.Domain, original.Seo, original.Root, original.Revision));
        oldRest.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await oldRest.Content.ReadFromJsonAsync<ApiErrorDto>())!.Type.Should().Be("version_conflict");

        var invalidPatch = await client.CallToolAsync("patch_page", new Dictionary<string, object?>
        {
            ["pageId"] = pageId, ["expectedRevision"] = revision,
            ["operations"] = new[] { new { op = "insert_block", parentId = original.Root.Id, index = 0, block = new
                { type = "feedback", props = new { formId = "000000000000000000000001" } } } }
        });
        invalidPatch.IsError.Should().BeTrue();
        invalidPatch.StructuredContent!.Value.GetProperty("code").GetString().Should().Be("invalid_page");
        invalidPatch.StructuredContent.Value.GetProperty("details")[0].GetProperty("path").GetString().Should().Be("props.formId");

        var edited = (await _admin.GetFromJsonAsync<PageDto>("/api/pages/" + pageId))!;
        edited.Revision.Should().Be(revision);
        var mcpWrite = client.CallToolAsync("update_page_metadata", new Dictionary<string, object?>
            { ["pageId"] = pageId, ["expectedRevision"] = revision, ["title"] = "MCP edit" }).AsTask();
        var restWrite = _admin.PutAsJsonAsync("/api/pages/" + pageId,
            new UpdatePageRequest("REST edit", edited.Slug, edited.Status, edited.Domain, edited.Seo, edited.Root, revision));
        await Task.WhenAll(mcpWrite, restWrite);
        using var restResult = await restWrite;
        var mcpResult = await mcpWrite;
        if (restResult.IsSuccessStatusCode)
        {
            mcpResult.IsError.Should().BeTrue();
            mcpResult.StructuredContent!.Value.GetProperty("code").GetString().Should().Be("version_conflict");
        }
        else
        {
            restResult.StatusCode.Should().Be(HttpStatusCode.Conflict);
            mcpResult.IsError.Should().NotBeTrue();
        }
        var list = await CallAsync(client, "list_pages", ("domain", "mcp.example.test"), ("status", "draft"), ("search", "edit"), ("pageSize", 1));
        var listed = list.GetProperty("items").EnumerateArray().Should().ContainSingle().Which;
        listed.GetProperty("title").GetString().Should().Be(restResult.IsSuccessStatusCode ? "REST edit" : "MCP edit");
        revision = Revision(listed);
        revision.Should().NotBe(edited.Revision);

        var missing = await client.CallToolAsync("get_page", new Dictionary<string, object?> { ["pageId"] = "missing" });
        missing.IsError.Should().BeTrue();
        missing.StructuredContent!.Value.GetProperty("code").GetString().Should().Be("not_found");
        (await CallAsync(client, "validate_page", ("pageId", pageId))).GetProperty("valid").GetBoolean().Should().BeTrue();
        var preview = await CallAsync(client, "get_page_preview", ("pageId", pageId));
        preview.GetProperty("previewUrl").GetString().Should().EndWith("/preview/" + pageId);
        using var publicBrowser = _app.Browser();
        using var anonymousPreview = await publicBrowser.GetAsync("/api/public/pages/preview/" + pageId);
        anonymousPreview.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var home = await CallAsync(client, "set_home_page", ("pageId", pageId), ("expectedRevision", revision));
        var published = await CallAsync(client, "publish_page", ("pageId", pageId), ("expectedRevision", Revision(home)));
        published.GetProperty("publicUrl").GetString().Should().Be("http://mcp.example.test/");
        publicBrowser.DefaultRequestHeaders.Host = "mcp.example.test";
        var served = (await publicBrowser.GetFromJsonAsync<PageDto>("/api/public/pages/home"))!;
        served.Root.Children.Should().HaveCount(2);

        using var submit = await publicBrowser.PostAsJsonAsync($"/api/public/forms/{formId}/submit", new { full_name = "Ada", _pageId = pageId });
        submit.EnsureSuccessStatusCode();
        var submissions = await CallAsync(client, "list_submissions", ("formId", formId), ("status", "new"));
        var summary = submissions.GetProperty("items").EnumerateArray().Should().ContainSingle().Which;
        summary.TryGetProperty("data", out _).Should().BeFalse();
        var submissionId = summary.GetProperty("id").GetString()!;
        var submission = await CallAsync(client, "get_submission", ("submissionId", submissionId));
        submission.GetProperty("data").GetProperty("full_name").GetString().Should().Be("Ada");
        await CallAsync(client, "update_submission", ("submissionId", submissionId), ("status", "processed"));
        var csv = await CallAsync(client, "export_submissions", ("formId", formId), ("status", "processed"));
        csv.GetProperty("csv").GetString().Should().Contain("Full Name").And.Contain("Ada");

        var unpublished = await CallAsync(client, "unpublish_page", ("pageId", pageId), ("expectedRevision", Revision(published)));
        using var noLongerPublic = await publicBrowser.GetAsync("/api/public/pages/home");
        noLongerPublic.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var backup = await _admin.GetByteArrayAsync("/api/backup/content");
        JsonDocument.Parse(backup).RootElement.TryGetProperty("mcpSettings", out _).Should().BeFalse();
        using var multipart = new MultipartFormDataContent { { new ByteArrayContent(backup), "file", "backup.json" } };
        using var imported = await _admin.PostAsync("/api/backup/content", multipart);
        imported.EnsureSuccessStatusCode();
        var restored = await CallAsync(client, "get_page", ("pageId", pageId));
        Revision(restored.GetProperty("page")).Should().NotBe(Revision(unpublished));
        var afterImport = await _admin.GetFromJsonAsync<McpSettingsDto>(SettingsPath);
        afterImport!.Revision.Should().Be(enabled.Revision);
    }

    private async Task<McpTokenDto> IssueAsync(long revision)
    {
        using var response = await _admin.PostAsJsonAsync(SettingsPath + "/token", new SetMcpTokenRequest(revision));
        response.EnsureSuccessStatusCode();
        response.Headers.CacheControl!.NoStore.Should().BeTrue();
        return (await response.Content.ReadFromJsonAsync<McpTokenDto>())!;
    }

    private async Task<McpSettingsDto> SetEnabledAsync(bool enabled, long revision)
    {
        using var response = await _admin.PutAsJsonAsync(SettingsPath, new SetMcpEnabledRequest(enabled, revision));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<McpSettingsDto>())!;
    }

    private static Task<McpClient> ConnectAsync(HttpClient http, string version) =>
        McpClient.CreateAsync(new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = new Uri(http.BaseAddress!, "/mcp"),
            TransportMode = HttpTransportMode.StreamableHttp,
            EnableStandaloneGetStream = false
        }, http), new McpClientOptions { ProtocolVersion = version });

    private static async Task<JsonElement> CallAsync(McpClient client, string name, params (string Key, object? Value)[] parameters)
    {
        var result = await client.CallToolAsync(name, parameters.ToDictionary(p => p.Key, p => p.Value));
        result.IsError.Should().NotBeTrue(result.StructuredContent?.GetRawText());
        return result.StructuredContent!.Value;
    }

    private static long Revision(JsonElement result) => result.GetProperty("revision").GetInt64();
}

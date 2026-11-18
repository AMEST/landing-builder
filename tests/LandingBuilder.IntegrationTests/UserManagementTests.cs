using System.Net;
using System.Net.Http.Json;
using System.Text;
using AwesomeAssertions;
using LandingBuilder.Api.Authorization;
using LandingBuilder.Api.Seeding;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Settings;
using LandingBuilder.Shared.DTOs;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MongoDB.Driver;
using Skidbladnir.DataProtection.MongoDb;
using Xunit;

namespace LandingBuilder.IntegrationTests;

public sealed class UserTestApplication : WebApplicationFactory<Program>
{
    public string Password { get; } = Guid.NewGuid().ToString("N");
    public string Login { get; } = "seed_" + Guid.NewGuid().ToString("N")[..12];
    public string DatabaseName { get; private set; } = "lb_users_test_" + Guid.NewGuid().ToString("N");
    public IMongoDatabase Database { get; private set; }
    private readonly string _connection;
    private readonly string _keyDatabaseName = "lb_test_keys_" + Guid.NewGuid().ToString("N");

    public UserTestApplication(string connection)
    {
        _connection = connection;
        Database = new MongoClient(connection).GetDatabase(DatabaseName);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Mongo:ConnectionString", _connection);
        builder.UseSetting("Mongo:DatabaseName", DatabaseName);
        builder.ConfigureServices(services =>
        {
            // Always replace Mongo registrations: tests must never reach a developer database.
            services.RemoveAll<IMongoDatabase>();
            services.RemoveAll<MongoClient>();
            services.AddScoped(_ => Database);
            services.AddSingleton(new MongoClient(_connection));
            services.Configure<MongoOptions>(o => { o.ConnectionString = _connection; o.DatabaseName = DatabaseName; });
            services.Configure<AdminSeedOptions>(o => { o.LoginSeed = Login; o.PasswordSeed = Password; });
            services.Configure<MediaOptions>(o => o.AllowedMime = new[] { "image/png", "image/jpeg" });
            var keyConnection = new MongoUrlBuilder(_connection)
                { DatabaseName = _keyDatabaseName, AuthenticationSource = "admin" }.ToString();
            services.AddDataProtection().PersistKeysToMongoDb(keyConnection, "data_protection_keys");
        });
    }

    public HttpClient Browser()
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add("X-Forwarded-For", "10." + Random.Shared.Next(1, 254) + "." + Random.Shared.Next(1, 254) + "." + Random.Shared.Next(1, 254));
        return client;
    }

    public async Task StartScenarioAsync()
    {
        // Reuse the host while resolving repositories against a fresh scenario database.
        // Data Protection keeps a separate Mongo database for the lifetime of the host.
        _ = Services;
        await Database.Client.DropDatabaseAsync(DatabaseName);
        DatabaseName = "lb_users_test_" + Guid.NewGuid().ToString("N");
        Database = new MongoClient(_connection).GetDatabase(DatabaseName);
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IUserRepository>().InitializeAsync();
        await scope.ServiceProvider.GetRequiredService<IPageRepository>().InitializeAsync();
        await scope.ServiceProvider.GetRequiredService<SuperadminSeeder>().SeedIfEmptyAsync();
    }

    public Task DropScenarioAsync() => Database.Client.DropDatabaseAsync(DatabaseName);

    public async Task CleanupAsync()
    {
        await DisposeAsync();
        await Database.Client.DropDatabaseAsync(DatabaseName);
        await Database.Client.DropDatabaseAsync(_keyDatabaseName);
    }
}

[Trait("Category", "Integration")]
[Collection("Mongo integration")]
public class UserManagementTests(MongoFixture mongo) : IAsyncLifetime
{
    private readonly UserTestApplication _app = mongo.Application;
    private HttpClient _admin = null!;

    public async Task InitializeAsync()
    {
        await _app.StartScenarioAsync();
        _admin = _app.Browser();
        (await _admin.PostAsJsonAsync("/api/auth/login", new { login = _app.Login, password = _app.Password }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
    }
    public async Task DisposeAsync()
    {
        _admin.Dispose();
        await _app.DropScenarioAsync();
    }

    private async Task<(UserDto User, string Password)> CreateAsync(string role, string? login = null)
    {
        var password = Guid.NewGuid().ToString("N");
        var response = await _admin.PostAsJsonAsync("/api/users", new { login = login ?? "user_" + Guid.NewGuid().ToString("N")[..12], password, role });
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return ((await response.Content.ReadFromJsonAsync<UserDto>())!, password);
    }

    private async Task<HttpClient> LoginAsync(UserDto user, string password)
    {
        var client = _app.Browser();
        (await client.PostAsJsonAsync("/api/auth/login", new { login = user.Login, password }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        return client;
    }

    [Fact]
    public void Should_DeclareAccessPolicy_WhenControllerEndpointIsRegistered()
    {
        var endpoints = _app.Services.GetRequiredService<EndpointDataSource>().Endpoints;
        var actions = endpoints.Where(e => e.Metadata.GetMetadata<ControllerActionDescriptor>() is not null).ToList();
        actions.Should().NotBeEmpty();
        foreach (var endpoint in actions)
        {
            var action = endpoint.Metadata.GetMetadata<ControllerActionDescriptor>()!;
            var authorization = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>();
            var anonymous = endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null;
            if (anonymous) authorization.Should().BeEmpty(action.ControllerName + "." + action.ActionName);
            else
            {
                authorization.Should().NotBeEmpty(action.ControllerName + "." + action.ActionName);
                if (action.ControllerName != "Auth")
                    authorization.Should().Contain(a => !string.IsNullOrEmpty(a.Policy),
                        action.ControllerName + "." + action.ActionName);
            }
        }
    }

    [Theory]
    [InlineData(UserRoles.Admin)]
    [InlineData(UserRoles.Editor)]
    [InlineData(UserRoles.Manager)]
    public async Task Should_EnforceHttpPermissions_WhenRoleRequestsEveryProtectedFamily(string role)
    {
        var (user, password) = await CreateAsync(role);
        using var client = await LoginAsync(user, password);
        foreach (var (method, path, permission, body) in Routes())
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), path);
            if (method is "POST" or "PUT" or "PATCH") request.Content = RequestContent(method, path, body);
            using var response = await client.SendAsync(request);
            var allowed = UserPermissions.Allows(role, permission);
            if (!allowed) response.StatusCode.Should().Be(HttpStatusCode.Forbidden, role + " " + method + " " + path);
            else
            {
                response.StatusCode.Should().NotBe(HttpStatusCode.Forbidden, method + " " + path);
                response.StatusCode.Should().NotBe(HttpStatusCode.Unauthorized, method + " " + path);
                ((int)response.StatusCode).Should().BeLessThan(500, method + " " + path);
            }
        }
    }

    private static IEnumerable<(string Method, string Path, string Permission, object? Body)> Routes()
    {
        const string missing = "0123456789abcdef01234567";
        yield return ("GET", "/api/pages", UserPermissions.Pages, null);
        yield return ("GET", "/api/pages/domain-options", UserPermissions.DomainOptions, null);
        yield return ("GET", "/api/settings/mcp", UserPermissions.Mcp, null);
        yield return ("PUT", "/api/settings/mcp", UserPermissions.Mcp, null);
        yield return ("POST", "/api/settings/mcp/token", UserPermissions.Mcp, null);
        yield return ("DELETE", "/api/settings/mcp/token", UserPermissions.Mcp, null);
        yield return ("GET", "/api/pages/" + missing, UserPermissions.Pages, null);
        yield return ("POST", "/api/pages", UserPermissions.Pages, new { slug = "test-page", title = "Test" });
        yield return ("PUT", "/api/pages/" + missing, UserPermissions.Pages, null);
        yield return ("POST", "/api/pages/" + missing + "/publish", UserPermissions.Pages, null);
        yield return ("POST", "/api/pages/" + missing + "/unpublish", UserPermissions.Pages, null);
        yield return ("POST", "/api/pages/" + missing + "/duplicate", UserPermissions.Pages, null);
        yield return ("PUT", "/api/pages/" + missing + "/home", UserPermissions.Pages, null);
        yield return ("PUT", "/api/pages/" + missing + "/replace", UserPermissions.Pages, null);
        yield return ("DELETE", "/api/pages/" + missing, UserPermissions.Pages, null);
        yield return ("GET", "/api/public/pages/preview/" + missing, UserPermissions.Pages, null);
        yield return ("GET", "/api/forms", UserPermissions.Forms, null);
        yield return ("GET", "/api/forms/" + missing, UserPermissions.Forms, null);
        yield return ("POST", "/api/forms", UserPermissions.Forms, null);
        yield return ("PUT", "/api/forms/" + missing, UserPermissions.Forms, null);
        yield return ("DELETE", "/api/forms/" + missing, UserPermissions.Forms, null);
        yield return ("GET", "/api/forms/" + missing + "/submissions", UserPermissions.Submissions, null);
        yield return ("GET", "/api/forms/" + missing + "/submissions/export.csv", UserPermissions.Submissions, null);
        yield return ("GET", "/api/submissions", UserPermissions.Submissions, null);
        yield return ("GET", "/api/submissions/form-options", UserPermissions.FormOptions, null);
        yield return ("GET", "/api/submissions/export.csv", UserPermissions.Submissions, null);
        yield return ("PATCH", "/api/submissions/" + missing, UserPermissions.Submissions, null);
        yield return ("DELETE", "/api/submissions/" + missing, UserPermissions.Submissions, null);
        yield return ("GET", "/api/media", UserPermissions.Media, null);
        yield return ("POST", "/api/media", UserPermissions.Media, null);
        yield return ("GET", "/api/media/" + missing + "/meta", UserPermissions.Media, null);
        yield return ("DELETE", "/api/media/" + missing, UserPermissions.Media, null);
        yield return ("GET", "/api/virtual-hosts", UserPermissions.Domains, null);
        yield return ("GET", "/api/virtual-hosts/" + missing, UserPermissions.Domains, null);
        yield return ("POST", "/api/virtual-hosts", UserPermissions.Domains, null);
        yield return ("DELETE", "/api/virtual-hosts/" + missing, UserPermissions.Domains, null);
        yield return ("GET", "/api/settings", UserPermissions.Settings, null);
        yield return ("PUT", "/api/settings", UserPermissions.Settings, null);
        yield return ("GET", "/api/backup/content", UserPermissions.ContentBackup, null);
        yield return ("POST", "/api/backup/content", UserPermissions.ContentBackup, null);
        yield return ("GET", "/api/backup/media", UserPermissions.MediaBackup, null);
        yield return ("POST", "/api/backup/media", UserPermissions.MediaBackup, null);
        yield return ("GET", "/api/users", UserPermissions.Users, null);
        yield return ("GET", "/api/users/" + missing, UserPermissions.Users, null);
        yield return ("POST", "/api/users", UserPermissions.Users, null);
        yield return ("PATCH", "/api/users/" + missing + "/role", UserPermissions.Users, new { role = UserRoles.Manager, expectedRevision = 1 });
        yield return ("POST", "/api/users/" + missing + "/password", UserPermissions.Users, new { newPassword = Guid.NewGuid().ToString("N"), expectedRevision = 1 });
        yield return ("DELETE", "/api/users/" + missing + "?expectedRevision=1", UserPermissions.Users, null);
    }

    private static HttpContent RequestContent(string method, string path, object? body)
    {
        if (method == "POST" && (path == "/api/media" || path.StartsWith("/api/backup/", StringComparison.Ordinal)))
        {
            var multipart = new MultipartFormDataContent();
            multipart.Add(new ByteArrayContent(Array.Empty<byte>()), "file", "fixture.bin");
            return multipart;
        }
        return JsonContent.Create(body ?? new { });
    }

    [Fact]
    public async Task Should_Return401WithoutRedirect_WhenAnonymousRequestsProtectedEndpoints()
    {
        using var client = _app.Browser();
        foreach (var (method, path, _, _) in Routes())
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), path);
            if (method is "POST" or "PUT" or "PATCH") request.Content = RequestContent(method, path, null);
            var response = await client.SendAsync(request);
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized, method + " " + path);
            response.Headers.Location.Should().BeNull();
        }
    }

    [Fact]
    public async Task Should_RevokeOldCookie_WhenAdminIsDemoted()
    {
        var (user, password) = await CreateAsync(UserRoles.Admin);
        using var session = await LoginAsync(user, password);
        (await session.GetAsync("/api/users")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await _admin.PatchAsJsonAsync("/api/users/" + user.Id + "/role", new { role = UserRoles.Manager, expectedRevision = user.Revision }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        (await session.GetAsync("/api/users")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        using var newSession = await LoginAsync(user, password);
        (await newSession.GetAsync("/api/users")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await newSession.GetAsync("/api/submissions")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Should_RevokeAllSessions_WhenAdminResetsPassword()
    {
        var (user, password) = await CreateAsync(UserRoles.Editor);
        using var first = await LoginAsync(user, password);
        using var second = await LoginAsync(user, password);
        var replacement = Guid.NewGuid().ToString("N");
        (await _admin.PostAsJsonAsync("/api/users/" + user.Id + "/password", new { newPassword = replacement, expectedRevision = user.Revision }))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await first.GetAsync("/api/pages")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await second.GetAsync("/api/auth/me")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        using var fresh = await LoginAsync(user, replacement);
        (await fresh.GetAsync("/api/pages")).StatusCode.Should().Be(HttpStatusCode.OK);
        using var rejected = _app.Browser();
        (await rejected.PostAsJsonAsync("/api/auth/login", new { login = user.Login, password }))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Should_RevokeOwnSessions_WhenManagerChangesPassword()
    {
        var (user, password) = await CreateAsync(UserRoles.Manager);
        using var first = await LoginAsync(user, password);
        using var second = await LoginAsync(user, password);
        var replacement = Guid.NewGuid().ToString("N");
        (await first.PostAsJsonAsync("/api/auth/change-password", new { currentPassword = password, newPassword = replacement }))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await first.GetAsync("/api/auth/me")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await second.GetAsync("/api/submissions")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        using var fresh = await LoginAsync(user, replacement);
        (await fresh.GetAsync("/api/submissions")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Should_PreserveContentAndRejectCookie_WhenUserIsDeleted()
    {
        var (user, password) = await CreateAsync(UserRoles.Editor);
        using var session = await LoginAsync(user, password);
        var created = await session.PostAsJsonAsync("/api/pages", new { title = "Keep content", slug = "keep-content" });
        var page = (await created.Content.ReadFromJsonAsync<PageSummaryDto>())!;
        (await _admin.DeleteAsync("/api/users/" + user.Id + "?expectedRevision=" + user.Revision)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await session.GetAsync("/api/auth/me")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _admin.GetAsync("/api/pages/" + page.Id)).StatusCode.Should().Be(HttpStatusCode.OK);
        var replacement = await CreateAsync(UserRoles.Manager, user.Login);
        replacement.User.Id.Should().NotBe(user.Id);
    }

    [Fact]
    public async Task Should_ProtectOriginalAdminAndIgnoreProtectedInputFields_WhenRequestsAreForged()
    {
        var users = (await _admin.GetFromJsonAsync<PagedUsersDto>("/api/users"))!;
        var original = users.Items.Single(u => u.IsProtected);
        (await _admin.DeleteAsync("/api/users/" + original.Id + "?expectedRevision=1")).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await _admin.PatchAsJsonAsync("/api/users/" + original.Id + "/role",
            new { role = UserRoles.Editor, expectedRevision = 1, isProtected = false })).StatusCode.Should().Be(HttpStatusCode.Conflict);
        var noOp = await _admin.PatchAsJsonAsync("/api/users/" + original.Id + "/role",
            new { role = UserRoles.Admin, expectedRevision = 1, isProtected = false, isActive = false });
        noOp.StatusCode.Should().Be(HttpStatusCode.OK);
        (await _admin.GetAsync("/api/users")).StatusCode.Should().Be(HttpStatusCode.OK);
        var stored = await _app.Database.GetCollection<User>("users").Find(u => u.Id == original.Id).SingleAsync();
        stored.IsProtected.Should().BeTrue();
        stored.IsActive.Should().BeTrue();
        stored.SecurityVersion.Should().Be(1);
        var forged = await _admin.PostAsJsonAsync("/api/users", new
        {
            login = "forged_user", password = Guid.NewGuid().ToString("N"), role = UserRoles.Manager,
            isProtected = true, securityVersion = 999, passwordHash = "ignored"
        });
        forged.StatusCode.Should().Be(HttpStatusCode.Created);
        (await forged.Content.ReadFromJsonAsync<UserDto>())!.IsProtected.Should().BeFalse();
    }

    [Fact]
    public async Task Should_ReturnOneConflict_WhenNormalizedLoginsAreCreatedConcurrently()
    {
        var password = Guid.NewGuid().ToString("N");
        var responses = await Task.WhenAll(
            _admin.PostAsJsonAsync("/api/users", new { login = "Race_User", password, role = UserRoles.Editor }),
            _admin.PostAsJsonAsync("/api/users", new { login = "race_user", password, role = UserRoles.Manager }));
        responses.Select(r => r.StatusCode).Should().BeEquivalentTo(new[] { HttpStatusCode.Created, HttpStatusCode.Conflict });
        (await _app.Database.GetCollection<User>("users").CountDocumentsAsync(u => u.NormalizedLogin == "race_user")).Should().Be(1);
    }

    [Fact]
    public async Task Should_ReturnMinimalFormOptionsAndAllowSubmissionWork_WhenUserIsManager()
    {
        var formResponse = await _admin.PostAsJsonAsync("/api/forms", new
        {
            id = "", name = "Contact", createdAt = DateTime.UtcNow, submitLabel = "Send", successMessage = "Saved",
            fields = new[] { new { key = "customer_email", label = "Customer email", type = "email", required = true } },
            notifications = new { telegram = new { enabled = false, chatId = "private-config", template = "private-template" } },
            antiSpam = new { honeypotField = "website", minSubmitTimeMs = 2000 }
        });
        formResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var form = (await formResponse.Content.ReadFromJsonAsync<FormFullDto>())!;
        using var publicClient = _app.Browser();
        (await publicClient.PostAsJsonAsync("/api/public/forms/" + form.Id + "/submit", new { customer_email = "fixture@example.test" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        var (user, password) = await CreateAsync(UserRoles.Manager);
        using var manager = await LoginAsync(user, password);
        var optionsResponse = await manager.GetAsync("/api/submissions/form-options");
        var body = await optionsResponse.Content.ReadAsStringAsync();
        body.Should().NotContain("notifications").And.NotContain("antiSpam").And.NotContain("private-config");
        var options = (await optionsResponse.Content.ReadFromJsonAsync<List<SubmissionFormOptionDto>>())!;
        options.Single().Fields.Single().Should().Be(new SubmissionFieldOptionDto("customer_email", "Customer email"));
        var submissions = (await manager.GetFromJsonAsync<PagedSubmissionsDto>("/api/submissions?formId=" + form.Id))!;
        var submission = submissions.Items.Single();
        (await manager.PatchAsJsonAsync("/api/submissions/" + submission.Id, new { status = "processed", notes = "Handled" })).StatusCode.Should().Be(HttpStatusCode.OK);
        (await manager.GetAsync("/api/submissions/export.csv?formId=" + form.Id)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await manager.DeleteAsync("/api/submissions/" + submission.Id)).StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Should_AllowExistingDomainSelectionWithoutDomainManagement_WhenUserIsEditor()
    {
        (await _admin.PostAsJsonAsync("/api/virtual-hosts", new { domain = "example.test" })).StatusCode.Should().Be(HttpStatusCode.OK);
        var (user, password) = await CreateAsync(UserRoles.Editor);
        using var editor = await LoginAsync(user, password);
        var options = (await editor.GetFromJsonAsync<List<PageDomainOptionDto>>("/api/pages/domain-options"))!;
        options.Select(o => o.Domain).Should().BeEquivalentTo(new string?[] { null, "example.test" });
        (await editor.PostAsJsonAsync("/api/pages", new { title = "Domain page", slug = "domain-page", domain = "example.test" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        (await editor.GetAsync("/api/virtual-hosts")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Should_HideSecretsAndReturnEmpty404_WhenUserApiIsRead()
    {
        var response = await _admin.GetAsync("/api/users");
        var body = await response.Content.ReadAsStringAsync();
        body.Should().NotContain("passwordHash").And.NotContain("securityVersion").And.NotContain(_app.Password);
        var missing = await _admin.GetAsync("/api/users/0123456789abcdef01234567");
        missing.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await missing.Content.ReadAsStringAsync()).Should().BeEmpty();
    }
}

using LandingBuilder.Api.Authorization;
using LandingBuilder.Api.Services;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Core.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace LandingBuilder.Tests.Api.Services;

public class UserAccessAppServiceTests
{
    [Fact]
    public async Task Should_CheckAccessBeforeBusinessLogic_WhenProtectedAppServicesAreCalledDirectly()
    {
        var access = A.Fake<IUserAccessAppService>();
        A.CallTo(() => access.EnsureAsync("actor", A<string>._))
            .ThrowsAsync(new DomainValidationException("forbidden", "Forbidden", 403));
        using var http = new HttpClient();
        using var provider = new ServiceCollection()
            .AddLogging()
            .AddSingleton(access)
            .AddSingleton(A.Fake<IPageRepository>())
            .AddSingleton(A.Fake<IPageValidationAppService>())
            .AddSingleton(A.Fake<IFormRepository>())
            .AddSingleton(A.Fake<ISubmissionRepository>())
            .AddSingleton(A.Fake<IMediaRepository>())
            .AddSingleton(A.Fake<ISiteSettingsRepository>())
            .AddSingleton(A.Fake<IVirtualHostRepository>())
            .AddSingleton(TestLanguage.EnglishPreferred())
            .AddSingleton(Options.Create(new MediaOptions()))
            .AddSingleton(Options.Create(new BackupOptions()))
            .AddSingleton(Options.Create(new SecurityOptions()))
            .AddSingleton(new RateLimiter())
            .AddSingleton(new TelegramNotifier(http, NullLogger<TelegramNotifier>.Instance, Options.Create(new TelegramOptions())))
            .BuildServiceProvider();
        foreach (var type in new[]
                 { typeof(PagesAppService), typeof(FormsAppService), typeof(MediaAppService), typeof(SubmissionsAppService),
                     typeof(VirtualHostsAppService), typeof(SiteSettingsAppService), typeof(BackupAppService), typeof(PublicPagesAppService) })
        {
            var service = ActivatorUtilities.CreateInstance(provider, type);
            foreach (var method in type.GetMethods().Where(m => m.GetParameters().FirstOrDefault()?.Name == "userId"))
            {
                var args = method.GetParameters().Select(p => p.ParameterType == typeof(string) ? "actor"
                    : p.ParameterType.IsValueType ? Activator.CreateInstance(p.ParameterType) : null).ToArray();
                var error = await Assert.ThrowsAsync<DomainValidationException>(async () => await (Task)method.Invoke(service, args)!);
                error.Code.Should().Be("forbidden", type.Name + "." + method.Name);
            }
        }
    }

    [Theory]
    [InlineData(UserRoles.Admin, UserPermissions.Users, true)]
    [InlineData(UserRoles.Editor, UserPermissions.Pages, true)]
    [InlineData(UserRoles.Editor, UserPermissions.Submissions, true)]
    [InlineData(UserRoles.Editor, UserPermissions.MediaBackup, true)]
    [InlineData(UserRoles.Editor, UserPermissions.Domains, false)]
    [InlineData(UserRoles.Editor, UserPermissions.Settings, false)]
    [InlineData(UserRoles.Editor, UserPermissions.ContentBackup, false)]
    [InlineData(UserRoles.Editor, UserPermissions.Users, false)]
    [InlineData(UserRoles.Editor, UserPermissions.Mcp, false)]
    [InlineData(UserRoles.Manager, UserPermissions.Submissions, true)]
    [InlineData(UserRoles.Manager, UserPermissions.FormOptions, true)]
    [InlineData(UserRoles.Manager, UserPermissions.Forms, false)]
    [InlineData(UserRoles.Manager, UserPermissions.Pages, false)]
    [InlineData("superadmin", UserPermissions.Users, false)]
    [InlineData("", UserPermissions.Submissions, false)]
    public async Task Should_EnforcePermission_WhenRoleIsKnownOrUnknown(string role, string permission, bool allowed)
    {
        var users = A.Fake<IUserRepository>();
        A.CallTo(() => users.GetByIdAsync("actor")).Returns(new User { Id = "actor", Role = role });
        var sut = new UserAccessAppService(users, TestLanguage.EnglishPreferred());
        if (allowed) await sut.EnsureAsync("actor", permission);
        else (await Assert.ThrowsAsync<DomainValidationException>(() => sut.EnsureAsync("actor", permission)))
            .StatusCode.Should().Be(403);
    }

    [Fact]
    public async Task ShouldThrow_Forbidden_WhenUserIsInactiveOrMissing()
    {
        var users = A.Fake<IUserRepository>();
        var sut = new UserAccessAppService(users, TestLanguage.EnglishPreferred());
        await Assert.ThrowsAsync<DomainValidationException>(() => sut.EnsureAsync(null, UserPermissions.Users));
        A.CallTo(() => users.GetByIdAsync("actor")).Returns(new User { Role = UserRoles.Admin, IsActive = false });
        await Assert.ThrowsAsync<DomainValidationException>(() => sut.EnsureAsync("actor", UserPermissions.Users));
    }
}

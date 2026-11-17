using System.Security.Claims;
using LandingBuilder.Api.Authentication;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace LandingBuilder.Tests.Api.Authentication;

public class UserCookieEventsTests
{
    private static CookieValidatePrincipalContext Context(ClaimsPrincipal principal)
    {
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddSingleton(A.Fake<IAuthenticationService>()).BuildServiceProvider()
        };
        return new CookieValidatePrincipalContext(context,
            new AuthenticationScheme("Cookies", null, typeof(CookieAuthenticationHandler)),
            new CookieAuthenticationOptions(), new AuthenticationTicket(principal, "Cookies"));
    }

    [Theory]
    [InlineData(false, UserRoles.Admin, 1, true)]
    [InlineData(true, UserRoles.Admin, 2, true)]
    [InlineData(true, "unknown", 1, true)]
    [InlineData(true, UserRoles.Admin, 1, false)]
    public async Task Should_RejectCookie_WhenUserOrSecurityVersionIsInvalid(bool active, string role, long version, bool exists)
    {
        var users = A.Fake<IUserRepository>();
        var user = new User { Id = "actor", Login = "person", Role = role, IsActive = active, SecurityVersion = version };
        A.CallTo(() => users.GetByIdAsync("actor")).Returns(exists ? user : null);
        var original = new User { Id = "actor", Login = "person", Role = UserRoles.Admin, SecurityVersion = 1 };
        var context = Context(UserCookieEvents.Principal(original));
        await new UserCookieEvents(users).ValidatePrincipal(context);
        context.Principal.Should().BeNull();
    }

    [Fact]
    public async Task Should_RejectLegacyCookie_WhenSecurityVersionIsMissing()
    {
        var users = A.Fake<IUserRepository>();
        A.CallTo(() => users.GetByIdAsync("actor")).Returns(new User { Id = "actor", Role = UserRoles.Admin });
        var principal = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, "actor") }, "Cookies"));
        var context = Context(principal);
        await new UserCookieEvents(users).ValidatePrincipal(context);
        context.Principal.Should().BeNull();
    }

    [Fact]
    public async Task Should_UseCurrentRole_WhenValidCookieContainsOldRole()
    {
        var users = A.Fake<IUserRepository>();
        var current = new User { Id = "actor", Login = "person", Role = UserRoles.Manager };
        A.CallTo(() => users.GetByIdAsync("actor")).Returns(current);
        var original = new User { Id = "actor", Login = "person", Role = UserRoles.Admin };
        var context = Context(UserCookieEvents.Principal(original));
        await new UserCookieEvents(users).ValidatePrincipal(context);
        context.Principal!.FindFirstValue(ClaimTypes.Role).Should().Be(UserRoles.Manager);
    }
}

using System.Globalization;
using System.Security.Claims;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace LandingBuilder.Api.Authentication;

public class UserCookieEvents(IUserRepository users) : CookieAuthenticationEvents
{
    public const string SecurityVersionClaim = "security_version";

    public static ClaimsPrincipal Principal(User user) => new(new ClaimsIdentity(new[]
    {
        new Claim(ClaimTypes.NameIdentifier, user.Id),
        new Claim(ClaimTypes.Name, user.Login),
        new Claim(ClaimTypes.Role, user.Role),
        new Claim(SecurityVersionClaim, user.SecurityVersion.ToString(CultureInfo.InvariantCulture))
    }, CookieAuthenticationDefaults.AuthenticationScheme));

    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var id = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = string.IsNullOrEmpty(id) ? null : await users.GetByIdAsync(id);
        if (user is null || !user.IsActive || !UserRoles.All.Contains(user.Role)
            || !long.TryParse(context.Principal?.FindFirstValue(SecurityVersionClaim),
                NumberStyles.None, CultureInfo.InvariantCulture, out var version)
            || version != user.SecurityVersion)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return;
        }
        context.ReplacePrincipal(Principal(user));
    }

    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }

    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }
}

using LandingBuilder.Api.Authorization;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Services;

namespace LandingBuilder.Api.Services;

public class UserAccessAppService(IUserRepository users, IPreferredLanguageService language) : IUserAccessAppService
{
    public async Task EnsureAsync(string? userId, string permission)
    {
        var user = string.IsNullOrEmpty(userId) ? null : await users.GetByIdAsync(userId);
        if (user is null || !user.IsActive || !UserPermissions.Allows(user.Role, permission))
            throw new DomainValidationException("forbidden",
                language.Text("Недостаточно прав", "Insufficient permissions"), 403);
    }
}

using System.Security.Cryptography;
using LandingBuilder.Api.Authorization;
using LandingBuilder.Api.Mcp;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Shared.DTOs;
using Microsoft.AspNetCore.WebUtilities;

namespace LandingBuilder.Api.Services;

public class McpSettingsAppService(
    IMcpSettingsRepository settings,
    IUserRepository users,
    IUserAccessAppService access,
    BlockCatalog catalog,
    McpTokenVerifier tokens) : IMcpSettingsAppService
{
    public async Task<McpSettingsDto> GetAsync(string userId)
    {
        await access.EnsureAsync(userId, UserPermissions.Mcp);
        return await DescribeAsync(await settings.GetAsync());
    }

    public async Task<McpSettingsDto> SetEnabledAsync(string userId, SetMcpEnabledRequest request)
    {
        await access.EnsureAsync(userId, UserPermissions.Mcp);
        if (request.Enabled) await catalog.GetRequiredAsync();
        var changed = await settings.SetEnabledAsync(request.Enabled, userId, request.ExpectedRevision) ?? throw Conflict();
        return await DescribeAsync(changed);
    }

    public async Task<McpTokenDto> SetTokenAsync(string userId, SetMcpTokenRequest request)
    {
        await access.EnsureAsync(userId, UserPermissions.Mcp);
        var user = await users.GetByIdAsync(userId);
        if (user is null || !user.IsActive || !UserPermissions.Allows(user.Role, UserPermissions.Mcp))
            throw new DomainValidationException("forbidden", "Insufficient permissions", 403);

        var token = request.Token ?? WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        if (!McpTokenVerifier.IsValid(token))
            throw new DomainValidationException("invalid_token", "Use 32–256 printable ASCII characters without spaces.");

        if ((await settings.GetAsync()).Revision != request.ExpectedRevision) throw Conflict();
        var changed = await settings.SetCredentialAsync(new McpSettings
        {
            TokenHash = await tokens.HashAsync(token),
            TokenId = Guid.NewGuid().ToString("N"),
            OwnerUserId = user.Id,
            OwnerSecurityVersion = user.SecurityVersion,
            TokenCreatedAt = DateTime.UtcNow
        }, userId, request.ExpectedRevision) ?? throw Conflict();

        return new McpTokenDto(ToDto(changed, user.Login), request.Token is null ? token : null);
    }

    public async Task<McpSettingsDto> RevokeAsync(string userId, long expectedRevision)
    {
        await access.EnsureAsync(userId, UserPermissions.Mcp);
        var changed = await settings.SetCredentialAsync(new McpSettings(), userId, expectedRevision) ?? throw Conflict();
        return ToDto(changed, null);
    }

    private async Task<McpSettingsDto> DescribeAsync(McpSettings settings)
    {
        var login = settings.OwnerUserId is { } ownerId ? (await users.GetByIdAsync(ownerId))?.Login : null;
        return ToDto(settings, login);
    }

    private static McpSettingsDto ToDto(McpSettings settings, string? login) =>
        new(settings.Enabled, settings.TokenHash is not null, settings.OwnerUserId, login, settings.TokenCreatedAt, settings.Revision);

    private static DomainValidationException Conflict() =>
        new("version_conflict", "MCP settings changed. Reload the settings and try again.", 409);
}

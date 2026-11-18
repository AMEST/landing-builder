using System.Security.Claims;
using System.Text.Encodings.Web;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace LandingBuilder.Api.Mcp;

public sealed class McpBearerHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IUserRepository users,
    RateLimiter limiter,
    McpTokenVerifier tokens) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "McpBearer";
    public const string TokenIdClaim = "mcp_token_id";
    internal static readonly object SettingsKey = new();
    internal static readonly object PeerKey = new();

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (Context.Items[SettingsKey] is not McpSettings { TokenHash: { } hash, OwnerUserId: { } ownerId, TokenId: { } tokenId }
            || Request.Headers.Authorization.Count != 1
            || Request.Headers.Authorization[0] is not { } header
            || !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var token = header["Bearer ".Length..];
        if (!McpTokenVerifier.IsValid(token))
            return AuthenticateResult.Fail("Invalid credential.");
        if (!tokens.WasVerified(token, hash)
            && (!await limiter.AllowAsync($"mcp:{tokenId}:{Context.Items[PeerKey]}", 5, TimeSpan.FromMinutes(15))
                || !await tokens.VerifyAsync(token, hash, Context.RequestAborted)))
            return AuthenticateResult.Fail("Invalid credential.");

        var owner = await users.GetByIdAsync(ownerId);
        var stored = (McpSettings)Context.Items[SettingsKey]!;
        if (owner is null || !owner.IsActive || !UserRoles.All.Contains(owner.Role)
            || owner.SecurityVersion != stored.OwnerSecurityVersion)
            return AuthenticateResult.Fail("Invalid credential.");

        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, owner.Id),
            new Claim(ClaimTypes.Role, owner.Role),
            new Claim(TokenIdClaim, tokenId)
        ], SchemeName));
        return AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer";
        return Task.CompletedTask;
    }
}

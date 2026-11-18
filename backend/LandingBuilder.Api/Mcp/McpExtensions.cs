using System.Security.Claims;
using System.Text.Json;
using LandingBuilder.Api.Services;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Settings;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;
using ModelContextProtocol.AspNetCore;

namespace LandingBuilder.Api.Mcp;

public static class McpExtensions
{
    private const string Path = "/mcp";
    public const string SdkVersion = "2.2.0";
    public static IReadOnlyList<string> ProtocolVersions { get; } =
        Array.AsReadOnly(new[] { "2026-07-28", "2025-11-25", "2025-06-18", "2025-03-26", "2024-11-05" });

    public static bool IsMcpRequest(this HttpContext context) =>
        context.Request.Path.StartsWithSegments(Path, StringComparison.OrdinalIgnoreCase);

    public static IServiceCollection AddLandingMcp(this IServiceCollection services)
    {
        services.AddSingleton<BlockCatalog>();
        services.AddSingleton<McpTokenVerifier>();
        services.AddScoped<IMcpSettingsAppService, McpSettingsAppService>();
        services.AddScoped<IPageValidationAppService, PageValidationAppService>();
        services.AddScoped<IPageEditingAppService, PageEditingAppService>();
        services.AddScoped<IMcpCatalogAppService, McpCatalogAppService>();
        services.AddScoped<McpToolExecutor>();
        services.AddAuthentication().AddScheme<AuthenticationSchemeOptions, McpBearerHandler>(McpBearerHandler.SchemeName, null);
        services.AddLogging(logging =>
            logging.AddFilter("ModelContextProtocol", LogLevel.None));

        services.AddMcpServer(options =>
            {
                options.ServerInfo = new() { Name = "Landing Builder", Version = "1.0.0" };
                options.ServerInstructions = "Read the block catalog before editing a page. Carry forward each revision returned by a page mutation.";
            })
            .WithHttpTransport(options =>
            {
                options.SessionMode = HttpServerSessionMode.Stateless;
            })
            .WithTools(toolTypes: McpToolPermissions.Types, serializerOptions: JsonSerializerOptions.Web)
            .WithRequestFilters(filters => filters.AddListToolsFilter(next => async (context, cancellationToken) =>
            {
                var result = await next(context, cancellationToken);
                var accessor = context.Services?.GetRequiredService<IHttpContextAccessor>();
                var role = accessor?.HttpContext?.User.FindFirstValue(ClaimTypes.Role);
                result.Tools = result.Tools.Where(tool => McpToolPermissions.Allows(tool.Name, role)).ToList();
                return result;
            }));
        return services;
    }

    public static void CaptureMcpPeer(this WebApplication app) => app.Use((context, next) =>
    {
        if (context.IsMcpRequest()) context.Items[McpBearerHandler.PeerKey] = context.Connection.RemoteIpAddress?.ToString();
        return next(context);
    });

    public static void UseMcpAccess(this WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            if (!context.IsMcpRequest())
            {
                await next(context);
                return;
            }

            var services = context.RequestServices;
            var settings = await services.GetRequiredService<IMcpSettingsRepository>().GetAsync(context.RequestAborted);
            context.Response.Headers.CacheControl = "no-store";
            if (!settings.Enabled)
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            context.Items[McpBearerHandler.SettingsKey] = settings;
            var result = await context.AuthenticateAsync(McpBearerHandler.SchemeName);
            if (!result.Succeeded)
            {
                await context.ChallengeAsync(McpBearerHandler.SchemeName);
                return;
            }

            if (!OriginAllowed(context.Request))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }

            var maxBytes = McpTransportLimits.RequestBytes(services.GetRequiredService<IOptions<MediaOptions>>().Value);
            if (context.Request.ContentLength > maxBytes)
            {
                context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
                return;
            }
            if (context.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limits)
                limits.MaxRequestBodySize = maxBytes;

            context.User = result.Principal!;
            await next(context);
        });
    }

    public static void MapLandingMcp(this WebApplication app) => app.MapMcp(Path);

    public static async Task InitializeMcpAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        await services.GetRequiredService<IPageRepository>().InitializeAsync();
        if ((await services.GetRequiredService<IMcpSettingsRepository>().GetAsync()).Enabled)
            await services.GetRequiredService<BlockCatalog>().GetRequiredAsync();
    }

    private static bool OriginAllowed(HttpRequest request)
    {
        if (!request.Headers.TryGetValue("Origin", out var origin)) return true;
        return origin.Count == 1
            && Uri.TryCreate(origin[0], UriKind.Absolute, out var uri)
            && Uri.TryCreate($"{request.Scheme}://{request.Host}", UriKind.Absolute, out var target)
            && uri.UserInfo.Length == 0 && uri.PathAndQuery == "/" && uri.Fragment.Length == 0
            && uri.Scheme == target.Scheme && uri.IdnHost == target.IdnHost && uri.Port == target.Port;
    }
}

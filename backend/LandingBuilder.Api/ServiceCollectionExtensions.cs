using LandingBuilder.Api.Authentication;
using LandingBuilder.Api.Authorization;
using LandingBuilder.Api.Mcp;
using LandingBuilder.Api.Seeding;
using LandingBuilder.Api.Services;
using LandingBuilder.Core.Services;
using LandingBuilder.Core.Settings;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace LandingBuilder.Api;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<MongoOptions>()
            .Bind(configuration.GetSection(MongoOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.ConnectionString), "Mongo:ConnectionString обязателен")
            .ValidateOnStart();
        services.AddOptions<AuthCookieOptions>()
            .Bind(configuration.GetSection(AuthCookieOptions.SectionName))
            .Validate(o => o.TtlDays is > 0 and <= 90, "Session:TtlDays должен быть в диапазоне 1..90")
            .ValidateOnStart();
        services.AddOptions<SecurityOptions>()
            .Bind(configuration.GetSection(SecurityOptions.SectionName))
            .ValidateOnStart();
        services.AddOptions<MediaOptions>()
            .Bind(configuration.GetSection(MediaOptions.SectionName))
            .Validate(o => o.MaxSizeMb is > 0 and <= 100, "Media:MaxSizeMb должен быть в диапазоне 1..100")
            .ValidateOnStart();
        services.AddOptions<TelegramOptions>()
            .Bind(configuration.GetSection(TelegramOptions.SectionName))
            .ValidateOnStart();
        services.AddOptions<AdminSeedOptions>()
            .Bind(configuration.GetSection(AdminSeedOptions.SectionName))
            .ValidateOnStart();
        services.AddOptions<BackupOptions>()
            .Bind(configuration.GetSection(BackupOptions.SectionName))
            .Validate(o => o.MaxContentMb is > 0 and <= 100, "Backup:MaxContentMb должен быть в диапазоне 1..100")
            .Validate(o => o.MaxMediaMb is > 0 and <= 1000, "Backup:MaxMediaMb должен быть в диапазоне 1..1000")
            .ValidateOnStart();

        return services;
    }

    public static IServiceCollection AddAuth(this IServiceCollection services, IConfiguration configuration)
    {
        var sessionOptions = configuration.GetSection(AuthCookieOptions.SectionName).Get<AuthCookieOptions>() ?? new AuthCookieOptions();

        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.ForwardDefaultSelector = context => context.IsMcpRequest() ? McpBearerHandler.SchemeName : null;
                options.Cookie.Name = "lb_session";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                // Session:Secure=true — всегда Secure (только HTTPS); false — Secure лишь при HTTPS-запросе.
                options.Cookie.SecurePolicy = sessionOptions.Secure
                    ? CookieSecurePolicy.Always
                    : CookieSecurePolicy.SameAsRequest;
                options.Cookie.MaxAge = TimeSpan.FromDays(sessionOptions.TtlDays);
                options.ExpireTimeSpan = TimeSpan.FromDays(sessionOptions.TtlDays);
                options.SlidingExpiration = true;
                options.EventsType = typeof(UserCookieEvents);
            });

        services.AddScoped<UserCookieEvents>();
        services.AddAuthorization(options =>
        {
            foreach (var permission in UserPermissions.All)
                options.AddPolicy(permission, policy =>
                    policy.AddAuthenticationSchemes(CookieAuthenticationDefaults.AuthenticationScheme)
                        .RequireAuthenticatedUser()
                        .RequireAssertion(context => context.User.FindAll(System.Security.Claims.ClaimTypes.Role)
                            .Any(claim => UserPermissions.Allows(claim.Value, permission))));
        });

        return services;
    }

    public static IServiceCollection AddAppServices(this IServiceCollection services)
    {
        services.AddScoped<IPagesAppService, PagesAppService>();
        services.AddScoped<IFormsAppService, FormsAppService>();
        services.AddScoped<ISubmissionsAppService, SubmissionsAppService>();
        services.AddScoped<IMediaAppService, MediaAppService>();
        services.AddScoped<ISiteSettingsAppService, SiteSettingsAppService>();
        services.AddScoped<IPublicPagesAppService, PublicPagesAppService>();
        services.AddScoped<ISpaMetaAppService, SpaMetaAppService>();
        services.AddScoped<IBackupAppService, BackupAppService>();
        services.AddScoped<IVirtualHostsAppService, VirtualHostsAppService>();
        services.AddMemoryCache();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserAccessAppService, UserAccessAppService>();
        services.AddScoped<IUsersAppService, UsersAppService>();
        services.AddSingleton<RateLimiter>();
        services.AddHostedService<RateLimiterCleanupService>();
        services.AddHttpClient<TelegramNotifier>();
        services.AddScoped<SuperadminSeeder>();

        return services;
    }

    public static IServiceCollection AddApiInfrastructure(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddSingleton<IPreferredLanguageService, PreferredLanguageService>();

        services.AddCors(options =>
        {
            options.AddPolicy("dev", policy =>
                policy.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173")
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials());
        });

        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails();

        services.AddControllers();

        // Ошибки биндинга/валидации модели MVC уходят мимо контроллеров и по умолчанию
        // содержат английские тексты — заменяем на локализованный ApiErrorDto.
        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = ApiErrorResponses.InvalidModelState;
            options.SuppressMapClientErrors = true;
        });

        services.AddEndpointsApiExplorer();
        services.AddHealthChecks()
            .AddCheck<MongoHealthCheck>("mongo");

        return services;
    }
}

using LandingBuilder.Api;
using LandingBuilder.Api.Seeding;
using LandingBuilder.Api.Services;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Services;
using LandingBuilder.Core.Settings;
using LandingBuilder.Data.Bson;
using LandingBuilder.Data.Repositories;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using MongoDB.Driver;
using Serilog;
using Skidbladnir.DataProtection.MongoDb;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, configuration) =>
    configuration.WriteTo.Console());

// Опции: секции конфигурации. Источники в порядке приоритета:
// appsettings.json -> appsettings.{Environment}.json -> env-переменные (Mongo__DatabaseName) -> user-secrets (в Development).
builder.Services.AddOptions<MongoOptions>()
    .Bind(builder.Configuration.GetSection(MongoOptions.SectionName))
    .Validate(o => !string.IsNullOrWhiteSpace(o.ConnectionString), "Mongo:ConnectionString обязателен")
    .ValidateOnStart();
builder.Services.AddOptions<AuthCookieOptions>()
    .Bind(builder.Configuration.GetSection(AuthCookieOptions.SectionName))
    .Validate(o => o.TtlDays is > 0 and <= 90, "Session:TtlDays должен быть в диапазоне 1..90")
    .ValidateOnStart();
builder.Services.AddOptions<SecurityOptions>()
    .Bind(builder.Configuration.GetSection(SecurityOptions.SectionName))
    .ValidateOnStart();
builder.Services.AddOptions<MediaOptions>()
    .Bind(builder.Configuration.GetSection(MediaOptions.SectionName))
    .Validate(o => o.MaxSizeMb is > 0 and <= 100, "Media:MaxSizeMb должен быть в диапазоне 1..100")
    .ValidateOnStart();
builder.Services.AddOptions<TelegramOptions>()
    .Bind(builder.Configuration.GetSection(TelegramOptions.SectionName))
    .ValidateOnStart();
builder.Services.AddOptions<AdminSeedOptions>()
    .Bind(builder.Configuration.GetSection(AdminSeedOptions.SectionName))
    .ValidateOnStart();

var mongoSettings = builder.Configuration.GetSection(MongoOptions.SectionName).Get<MongoOptions>() ?? new MongoOptions();
var mongoUrl = new MongoUrl(mongoSettings.ConnectionString);
var databaseName = string.IsNullOrWhiteSpace(mongoSettings.DatabaseName)
    ? mongoUrl.DatabaseName
    : mongoSettings.DatabaseName;
if (string.IsNullOrWhiteSpace(databaseName))
    throw new InvalidOperationException(
        "Не удалось определить имя базы данных: задайте Mongo:DatabaseName или укажите базу в connection string");

var mongoClient = new MongoClient(mongoUrl);
builder.Services.AddSingleton(mongoClient);
builder.Services.AddSingleton(mongoClient.GetDatabase(databaseName));

// BSON-сериализация JsonElement / ObjectProps — регистрируется в Data (ответственность хранения).
builder.Services.AddMongoBsonSerializers();

// Ключи шифрования cookie-аутентификации живут в MongoDB, чтобы дешифроваться любой репликой.
var dataProtectionConnectionString = new MongoUrlBuilder(mongoSettings.ConnectionString)
    { DatabaseName = databaseName }.ToMongoUrl().ToString();
builder.Services.AddDataProtection()
    .PersistKeysToMongoDb(dataProtectionConnectionString, "data_protection_keys");

var sessionOptions = builder.Configuration.GetSection(AuthCookieOptions.SectionName).Get<AuthCookieOptions>() ?? new AuthCookieOptions();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "lb_session";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest; // Secure в проде за https
        options.Cookie.MaxAge = TimeSpan.FromDays(sessionOptions.TtlDays);
        options.ExpireTimeSpan = TimeSpan.FromDays(sessionOptions.TtlDays);
        options.SlidingExpiration = true;
        options.Events = new CookieAuthenticationEvents
        {
            // Для /api отдаём 401/403, а не редирект на логин.
            OnRedirectToLogin = ctx =>
            {
                if (ctx.Request.Path.StartsWithSegments("/api"))
                {
                    ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                }
                ctx.Response.Redirect(ctx.RedirectUri);
                return Task.CompletedTask;
            },
            OnRedirectToAccessDenied = ctx =>
            {
                if (ctx.Request.Path.StartsWithSegments("/api"))
                {
                    ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                }
                ctx.Response.Redirect(ctx.RedirectUri);
                return Task.CompletedTask;
            },
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddScoped<IPageRepository, PageRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IFormRepository, FormRepository>();
builder.Services.AddScoped<ISubmissionRepository, SubmissionRepository>();
builder.Services.AddScoped<IMediaRepository, MediaRepository>();
builder.Services.AddScoped<ISiteSettingsRepository, SiteSettingsRepository>();

builder.Services.AddScoped<IPagesAppService, PagesAppService>();
builder.Services.AddScoped<IFormsAppService, FormsAppService>();
builder.Services.AddScoped<ISubmissionsAppService, SubmissionsAppService>();
builder.Services.AddScoped<IMediaAppService, MediaAppService>();
builder.Services.AddScoped<ISiteSettingsAppService, SiteSettingsAppService>();
builder.Services.AddScoped<IPublicPagesAppService, PublicPagesAppService>();

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddSingleton<RateLimiter>();
builder.Services.AddSingleton<IframeHostValidator>();
builder.Services.AddHttpClient<TelegramNotifier>();
builder.Services.AddScoped<SuperadminSeeder>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("dev", policy =>
        policy.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials());
});

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddHealthChecks()
    .AddCheck<MongoHealthCheck>("mongo");

var app = builder.Build();

app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
    app.UseCors("dev");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

// Статика из wwwroot + SPA fallback (кроме /api и /health).
// В dev в wwwroot лежит index.html-заглушка; в production туда копируется собранный фронтенд.
app.MapWhen(
    ctx => !ctx.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
        && !ctx.Request.Path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase),
    staticApp =>
    {
        staticApp.UseDefaultFiles();
        staticApp.UseStaticFiles();
        staticApp.Run(async ctx =>
        {
            ctx.Response.ContentType = "text/html; charset=utf-8";
            await ctx.Response.SendFileAsync("wwwroot/index.html");
        });
    });

await app.SeedAdminUserAsync(args);

app.Run();

public partial class Program;
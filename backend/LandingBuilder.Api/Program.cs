using LandingBuilder.Api;
using LandingBuilder.Api.Seeding;
using LandingBuilder.Api.Mcp;
using LandingBuilder.Api.Spa;
using LandingBuilder.Core.Services;
using LandingBuilder.Core.Settings;
using LandingBuilder.Data;
using LandingBuilder.Data.Bson;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using MongoDB.Driver;
using Serilog;
using Skidbladnir.DataProtection.MongoDb;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, configuration) =>
    configuration.WriteTo.Console());

// Опции: секции конфигурации. Источники в порядке приоритета:
// appsettings.json -> appsettings.{Environment}.json -> env-переменные (Mongo__DatabaseName) -> user-secrets (в Development).
// Остальные DI-регистрации сгруппированы в extension-методы: Api/ServiceCollectionExtensions, Data/DataServiceCollectionExtensions.
builder.Services.AddApplicationOptions(builder.Configuration);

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

builder.Services.AddAuth(builder.Configuration);
builder.Services.AddRepositories();
builder.Services.AddAppServices();
builder.Services.AddApiInfrastructure();
builder.Services.AddLandingMcp();

var app = builder.Build();

var forwardedHeadersOptions = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost,
    RequireHeaderSymmetry = false
};
// Доверенные прокси/подсети из Security:TrustedProxies (IP или CIDR через запятую).
// Пусто — заголовкам X-Forwarded-* доверяет любой клиент (поведение по умолчанию).
var securityOptions = builder.Configuration.GetSection(SecurityOptions.SectionName).Get<SecurityOptions>() ?? new SecurityOptions();
var (trustedProxies, trustedNetworks) = TrustedProxyParser.Parse(securityOptions.TrustedProxies);
forwardedHeadersOptions.KnownIPNetworks.Clear();
forwardedHeadersOptions.KnownProxies.Clear();
foreach (var network in trustedNetworks) forwardedHeadersOptions.KnownIPNetworks.Add(network);
foreach (var proxy in trustedProxies) forwardedHeadersOptions.KnownProxies.Add(proxy);
app.CaptureMcpPeer();
app.UseForwardedHeaders(forwardedHeadersOptions);

app.UseExceptionHandler();
app.UseMcpAccess();
if (app.Environment.IsDevelopment())
    app.UseWhen(context => !context.IsMcpRequest(), rest => rest.UseCors("dev"));
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapLandingMcp();
app.MapHealthChecks("/health");

// Статика из wwwroot + SPA fallback (кроме /api и /health).
// При отдаче index.html мета-теги (title, description, og:*) подставляются сервером
// из настроек сайта / SEO конкретной страницы — чтобы их видели краулеры без JS.
// В dev в wwwroot лежит index.html-заглушка; в production туда копируется собранный фронтенд.
app.MapSpaFallbackWithMeta();

await app.SeedAdminUserAsync(args);
await app.InitializeMcpAsync();

app.Run();

public partial class Program;

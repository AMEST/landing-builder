using System.Text;
using System.Text.Json;
using LandingBuilder.Api;
using LandingBuilder.Api.Services;
using LandingBuilder.Core.Services;
using LandingBuilder.Shared.DTOs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace LandingBuilder.Tests.Api;

public class GlobalExceptionHandlerTests
{
    [Theory]
    [InlineData("ru-RU, en-US;q=0.8", "Внутренняя ошибка сервера")]
    [InlineData("en-US, ru-RU;q=0.8", "Internal server error")]
    public async Task ShouldLocalizeTitle_WhenUnhandledExceptionIsHandled(string acceptLanguage, string expectedTitle)
    {
        var context = Context(acceptLanguage);

        var handled = await Handler().TryHandleAsync(context, new InvalidOperationException("boom"), CancellationToken.None);

        handled.Should().BeTrue();
        context.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        context.Response.ContentType.Should().Be(ApiErrorResponses.ContentType);
        (await Read(context)).Title.Should().Be(expectedTitle);
    }

    [Fact]
    public async Task ShouldNotLeakExceptionMessage_WhenUnhandledExceptionIsHandled()
    {
        var context = Context("en-US, ru-RU;q=0.8");

        await Handler().TryHandleAsync(
            context, new Exception("mongodb://user:pwd@host/db"), CancellationToken.None);

        var body = await Read(context);
        body.Type.Should().Be("internal_error");
        body.Detail.Should().BeNull();
        (await Raw(context)).Should().NotContain("mongodb://user:pwd@host");
    }

    [Fact]
    public async Task ShouldNotThrow_WhenAcceptLanguageHeaderIsMalformed()
    {
        var context = Context("ru-RU");
        context.Request.Headers["Accept-Language"] = new string?[] { null };

        var handled = await Handler().TryHandleAsync(context, new Exception("boom"), CancellationToken.None);

        handled.Should().BeTrue();
        context.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
    }

    [Theory]
    [InlineData("ru-RU, en-US;q=0.8", "Слишком много отправок")]
    [InlineData("en-US, ru-RU;q=0.8", "Too many submissions")]
    public async Task ShouldReturnDomainMessage_WhenDomainValidationExceptionIsThrown(string acceptLanguage, string expectedTitle)
    {
        var context = Context(acceptLanguage);

        var handled = await Handler().TryHandleAsync(
            context, new DomainValidationException("rate_limited", expectedTitle, 429), CancellationToken.None);

        handled.Should().BeTrue();
        context.Response.StatusCode.Should().Be(429);
        var body = await Read(context);
        body.Type.Should().Be("rate_limited");
        body.Title.Should().Be(expectedTitle);
        body.Status.Should().Be(429);
    }

    [Fact]
    public async Task ShouldReturnFalse_WhenResponseHasAlreadyStarted()
    {
        var context = Context("ru-RU");
        context.Features.Set<IHttpResponseFeature>(new StartedResponseFeature());
        context.Response.HasStarted.Should().BeTrue();

        var handled = await Handler().TryHandleAsync(context, new Exception("boom"), CancellationToken.None);

        handled.Should().BeFalse();
        (await Raw(context)).Should().BeEmpty();
    }

    [Theory]
    [InlineData("ru-RU, en-US;q=0.8", "Некорректные данные запроса")]
    [InlineData("en-US, ru-RU;q=0.8", "The request data is invalid")]
    public async Task ShouldReturnLocalizedError_WhenModelStateIsInvalid(string acceptLanguage, string expectedTitle)
    {
        var http = Context(acceptLanguage);
        var actionContext = new ActionContext(http, new RouteData(), new ActionDescriptor());
        actionContext.ModelState.AddModelError("request.Slug", "The Slug field is required.");

        var objectResult = ApiErrorResponses.InvalidModelState(actionContext)
            .Should().BeOfType<ObjectResult>().Which;

        objectResult.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        objectResult.ContentTypes.Should().Contain(ApiErrorResponses.ContentType);
        var error = objectResult.Value.Should().BeOfType<ApiErrorDto>().Which;
        error.Type.Should().Be("validation_error");
        error.Title.Should().Be(expectedTitle);
        error.Detail.Should().Contain("Slug");
    }

    [Fact]
    public void ShouldReturnEnglish_WhenLanguageServiceIsUnavailable()
    {
        // Запрос без зарегистрированного IPreferredLanguageService — ответ не должен падать.
        var http = new DefaultHttpContext();
        http.RequestServices = new ServiceCollection().BuildServiceProvider();

        var act = () => ApiErrorResponses.Localize(http, "Русский текст", "English text");

        act.Should().NotThrow().Which.Should().Be("English text");
    }

    private static GlobalExceptionHandler Handler() =>
        new(NullLogger<GlobalExceptionHandler>.Instance);

    private static DefaultHttpContext Context(string acceptLanguage)
    {
        var context = new DefaultHttpContext();
        context.Request.Headers.AcceptLanguage = acceptLanguage;
        context.RequestServices = Services(context);
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static IServiceProvider Services(HttpContext context) =>
        new ServiceCollection()
            .AddSingleton<IPreferredLanguageService>(new PreferredLanguageService(new FixedAccessor(context)))
            .BuildServiceProvider();

    private static Task<ApiErrorDto> Read(DefaultHttpContext context) =>
        Raw(context).ContinueWith(json => JsonSerializer.Deserialize<ApiErrorDto>(json.Result, Web)!);

    private static async Task<string> Raw(DefaultHttpContext context)
    {
        context.Response.Body.Position = 0;
        return await new StreamReader(context.Response.Body, Encoding.UTF8, leaveOpen: true).ReadToEndAsync();
    }

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private sealed class FixedAccessor(HttpContext context) : IHttpContextAccessor
    {
        public HttpContext? HttpContext { get; set; } = context;
    }

    /// <summary>Имитирует ответ, который уже ушёл клиенту: тело перезаписывать нельзя.</summary>
#pragma warning disable CS0618 // IHttpResponseFeature.Body обязателен в интерфейсе, но устарел
    private sealed class StartedResponseFeature : IHttpResponseFeature
    {
        public bool HasStarted => true;
        public Stream Body { get; set; } = Stream.Null;
        public IHeaderDictionary Headers { get; set; } = new HeaderDictionary();
        public string? ReasonPhrase { get; set; }
        public int StatusCode { get; set; }
        public void OnCompleted(Func<object, Task> callback, object state) { }
        public void OnStarting(Func<object, Task> callback, object state) { }
    }
#pragma warning restore CS0618
}
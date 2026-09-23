using System.Net;
using LandingBuilder.Core.Services;
using LandingBuilder.Core.Settings;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace LandingBuilder.Tests.Core;

public class TelegramNotifierTests
{
    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;

        public StubHttpMessageHandler(HttpStatusCode status) => _status = status;

        public int Calls { get; private set; }
        public string? LastBody { get; private set; }
        public Uri? LastUri { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            LastUri = request.RequestUri;
            if (request.Content is not null)
                LastBody = await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(_status);
        }
    }

    private static (TelegramNotifier Notifier, StubHttpMessageHandler Handler) Create(
        string token, HttpStatusCode status = HttpStatusCode.OK)
    {
        var handler = new StubHttpMessageHandler(status);
        var httpClient = new HttpClient(handler);
        var options = Options.Create(new TelegramOptions { BotToken = token });
        return (new TelegramNotifier(httpClient, NullLogger<TelegramNotifier>.Instance, options), handler);
    }

    [Fact]
    public void ShouldNotBeConfigured_WhenTokenIsEmpty()
    {
        Create(string.Empty).Notifier.IsConfigured.Should().BeFalse();
    }

    [Fact]
    public void ShouldBeConfigured_WhenTokenIsSet()
    {
        Create("secret").Notifier.IsConfigured.Should().BeTrue();
    }

    [Fact]
    public async Task ShouldReturnFalseWithoutHttpCall_WhenNotConfigured()
    {
        var (notifier, handler) = Create(string.Empty);

        var result = await notifier.SendAsync("chat", "hello", new Dictionary<string, object>());

        result.Should().BeFalse();
        handler.Calls.Should().Be(0);
    }

    [Fact]
    public async Task ShouldReturnTrue_WhenTelegramRespondsSuccessfully()
    {
        var (notifier, handler) = Create("secret");

        var result = await notifier.SendAsync("chat-1", "hello", new Dictionary<string, object>());

        result.Should().BeTrue();
        handler.Calls.Should().Be(1);
        handler.LastUri!.AbsoluteUri.Should().Contain("https://api.telegram.org/botsecret/sendMessage");
        handler.LastBody.Should().Contain("\"chat_id\":\"chat-1\"");
    }

    [Fact]
    public async Task ShouldRenderPlaceholders_WhenTemplateProvided()
    {
        var (notifier, handler) = Create("secret");
        var data = new Dictionary<string, object>
        {
            ["name"] = "Ivan",
            ["count"] = 3
        };

        await notifier.SendAsync("chat", "New request from {{name}}, items: {{count}}", data);

        handler.LastBody.Should().Contain("New request from Ivan, items: 3");
    }

    [Fact]
    public async Task ShouldLeaveUnknownPlaceholders_WhenDataMissingKey()
    {
        var (notifier, handler) = Create("secret");

        await notifier.SendAsync("chat", "{{unknown}}", new Dictionary<string, object>());

        handler.LastBody.Should().Contain("{{unknown}}");
    }
}
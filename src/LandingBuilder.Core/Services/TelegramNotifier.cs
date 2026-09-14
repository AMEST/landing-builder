using System.Text;
using LandingBuilder.Core.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LandingBuilder.Core.Services;

public class TelegramNotifier
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<TelegramNotifier> _logger;
    private readonly IOptions<TelegramOptions> _options;

    public TelegramNotifier(
        HttpClient httpClient,
        ILogger<TelegramNotifier> logger,
        IOptions<TelegramOptions> options)
    {
        _httpClient = httpClient;
        _logger = logger;
        _options = options;
    }

    public bool IsConfigured => !string.IsNullOrEmpty(_options.Value.BotToken);

    public async Task<bool> SendAsync(string chatId, string template, Dictionary<string, object> data)
    {
        if (!IsConfigured)
            return false;

        var token = _options.Value.BotToken!;
        var text = RenderTemplate(template, data);
        var url = $"https://api.telegram.org/bot{token}/sendMessage";

        const int maxAttempts = 3;
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                var payload = new
                {
                    chat_id = chatId,
                    text,
                    disable_web_page_preview = true
                };
                using var content = new StringContent(
                    System.Text.Json.JsonSerializer.Serialize(payload),
                    Encoding.UTF8, "application/json");

                using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                var response = await _httpClient.PostAsync(url, content, timeoutCts.Token);
                if (response.IsSuccessStatusCode)
                    return true;

                _logger.LogWarning("Telegram send attempt {Attempt} failed with {Status}", attempt, response.StatusCode);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Telegram send attempt {Attempt} threw", attempt);
            }

            await Task.Delay(TimeSpan.FromSeconds(2 * attempt));
        }

        _logger.LogError("Telegram notification failed after {Max} attempts", maxAttempts);
        return false;
    }

    private static string RenderTemplate(string template, Dictionary<string, object> data)
    {
        var sb = new StringBuilder(template);
        foreach (var (key, value) in data)
        {
            sb.Replace("{{" + key + "}}", value?.ToString() ?? "");
        }
        return sb.ToString();
    }
}
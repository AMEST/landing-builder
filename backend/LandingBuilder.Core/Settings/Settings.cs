namespace LandingBuilder.Core.Settings;

public class MongoOptions
{
    public const string SectionName = "Mongo";
    public string ConnectionString { get; set; } = "mongodb://localhost:27017";
    public string DatabaseName { get; set; } = string.Empty;
}

public class AuthCookieOptions
{
    public const string SectionName = "Session";
    public int TtlDays { get; set; } = 7;
    /// <summary>Форсировать флаг Secure у cookie-сессии. false — Secure только при HTTPS-запросе (удобно в dev).</summary>
    public bool Secure { get; set; }
}

public class SecurityOptions
{
    public const string SectionName = "Security";
    /// <summary>Разрешить произвольный HTML/CSS/JS в html-блоках без санитайзинга на фронте.</summary>
    public bool AllowUnsafeHtml { get; set; }
    /// <summary>
    /// Доверенные прокси и подсети для заголовков X-Forwarded-* — IP или CIDR через запятую
    /// (например, "10.0.0.0/8, 192.168.1.1"). Пусто — заголовкам доверяет любой клиент.
    /// </summary>
    public string TrustedProxies { get; set; } = string.Empty;
}

public class MediaOptions
{
    public const string SectionName = "Media";
    public int MaxSizeMb { get; set; } = 10;
    public string[] AllowedMime { get; set; } = Array.Empty<string>();
}

public class TelegramOptions
{
    public const string SectionName = "Telegram";
    public string BotToken { get; set; } = string.Empty;
}

public class AdminSeedOptions
{
    public const string SectionName = "AdminSeed";
    public string LoginSeed { get; set; } = string.Empty;
    public string PasswordSeed { get; set; } = string.Empty;
    public string? ProtectedAdminId { get; set; }
}

public class BackupOptions
{
    public const string SectionName = "Backup";
    public int MaxContentMb { get; set; } = 20;
    public int MaxMediaMb { get; set; } = 300;
}

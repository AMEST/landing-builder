using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace LandingBuilder.Core.Models;

public class Form
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = string.Empty;

    [BsonElement("name")]
    public string Name { get; set; } = string.Empty;

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [BsonElement("fields")]
    public List<FormField> Fields { get; set; } = new();

    [BsonElement("submitLabel")]
    public string SubmitLabel { get; set; } = "Отправить";

    [BsonElement("successMessage")]
    public string SuccessMessage { get; set; } = "Спасибо! Мы свяжемся с вами.";

    [BsonElement("notifications")]
    [BsonIgnoreIfNull]
    public FormNotifications? Notifications { get; set; }

    [BsonElement("antiSpam")]
    [BsonIgnoreIfNull]
    public AntiSpamConfig? AntiSpam { get; set; }
}

public class FormField
{
    [BsonElement("key")]
    public string Key { get; set; } = string.Empty;

    [BsonElement("label")]
    public string Label { get; set; } = string.Empty;

    [BsonElement("type")]
    public string Type { get; set; } = "text";

    [BsonElement("required")]
    public bool Required { get; set; }

    [BsonElement("placeholder")]
    public string Placeholder { get; set; } = string.Empty;

    [BsonElement("options")]
    [BsonIgnoreIfNull]
    public List<string>? Options { get; set; }

    [BsonElement("validation")]
    [BsonIgnoreIfNull]
    public FieldValidation? Validation { get; set; }
}

public class FieldValidation
{
    [BsonElement("maxLength")]
    public int? MaxLength { get; set; }
}

public class FormNotifications
{
    [BsonElement("telegram")]
    [BsonIgnoreIfNull]
    public TelegramConfig? Telegram { get; set; }
}

public class TelegramConfig
{
    [BsonElement("enabled")]
    public bool Enabled { get; set; }

    [BsonElement("chatId")]
    public string ChatId { get; set; } = string.Empty;

    [BsonElement("template")]
    public string Template { get; set; } = string.Empty;
}

public class AntiSpamConfig
{
    [BsonElement("honeypotField")]
    public string HoneypotField { get; set; } = "website";

    [BsonElement("minSubmitTimeMs")]
    public int MinSubmitTimeMs { get; set; } = 2000;
}

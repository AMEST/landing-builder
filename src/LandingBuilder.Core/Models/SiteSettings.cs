using MongoDB.Bson.Serialization.Attributes;

namespace LandingBuilder.Core.Models;

public class SiteSettings
{
    [BsonId]
    public string Id { get; set; } = string.Empty;

    [BsonElement("siteTitle")]
    public string SiteTitle { get; set; } = string.Empty;

    [BsonElement("favicon")]
    [BsonIgnoreIfNull]
    public string? Favicon { get; set; }

    [BsonElement("customCss")]
    [BsonIgnoreIfNull]
    public string? CustomCss { get; set; }

    [BsonElement("metaDescription")]
    [BsonIgnoreIfNull]
    public string? MetaDescription { get; set; }

    [BsonElement("ogImage")]
    [BsonIgnoreIfNull]
    public string? OgImage { get; set; }

    [BsonElement("language")]
    [BsonIgnoreIfNull]
    public string? Language { get; set; }

    [BsonElement("updatedAt")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
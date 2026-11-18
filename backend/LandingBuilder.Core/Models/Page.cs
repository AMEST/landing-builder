using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace LandingBuilder.Core.Models;

public class Page
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = string.Empty;

    [BsonElement("revision")]
    public long Revision { get; set; } = 1;

    [BsonElement("slug")]
    public string Slug { get; set; } = string.Empty;

    /// Домен, к которому привязана страница. null = default-зона (fallback).
    [BsonElement("domain")]
    [BsonIgnoreIfNull]
    public string? Domain { get; set; }

    [BsonElement("title")]
    public string Title { get; set; } = string.Empty;

    [BsonElement("status")]
    public string Status { get; set; } = "draft";

    [BsonElement("isHome")]
    public bool IsHome { get; set; }

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [BsonElement("updatedAt")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    [BsonElement("publishedAt")]
    [BsonIgnoreIfNull]
    public DateTime? PublishedAt { get; set; }

    [BsonElement("seo")]
    [BsonIgnoreIfNull]
    public SeoData? Seo { get; set; }

    [BsonElement("root")]
    public BlockNode Root { get; set; } = new();
}

public class SeoData
{
    [BsonElement("title")]
    public string Title { get; set; } = string.Empty;

    [BsonElement("description")]
    public string Description { get; set; } = string.Empty;

    [BsonElement("ogImage")]
    public string OgImage { get; set; } = string.Empty;
}

public class BlockNode
{
    [BsonElement("id")]
    public string Id { get; set; } = string.Empty;

    [BsonElement("type")]
    public string Type { get; set; } = string.Empty;

    [BsonElement("props")]
    public Dictionary<string, object> Props { get; set; } = new();

    [BsonElement("children")]
    [BsonIgnoreIfNull]
    public List<BlockNode>? Children { get; set; }
}

using MongoDB.Bson.Serialization.Attributes;

namespace LandingBuilder.Core.Models;

public class McpSettings
{
    public const string SingletonId = "mcp";

    [BsonId]
    public string Id { get; set; } = SingletonId;

    [BsonElement("enabled")]
    public bool Enabled { get; set; }

    [BsonElement("tokenHash"), BsonIgnoreIfNull]
    public string? TokenHash { get; set; }

    [BsonElement("tokenId"), BsonIgnoreIfNull]
    public string? TokenId { get; set; }

    [BsonElement("ownerUserId"), BsonIgnoreIfNull]
    public string? OwnerUserId { get; set; }

    [BsonElement("ownerSecurityVersion"), BsonIgnoreIfNull]
    public long? OwnerSecurityVersion { get; set; }

    [BsonElement("tokenCreatedAt"), BsonIgnoreIfNull]
    public DateTime? TokenCreatedAt { get; set; }

    [BsonElement("revision")]
    public long Revision { get; set; }

    [BsonElement("updatedAt")]
    public DateTime UpdatedAt { get; set; }

    [BsonElement("updatedBy")]
    public string UpdatedBy { get; set; } = string.Empty;
}

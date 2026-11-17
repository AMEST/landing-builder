using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace LandingBuilder.Core.Models;

public class User
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = string.Empty;

    [BsonElement("login")]
    public string Login { get; set; } = string.Empty;

    [BsonElement("normalizedLogin")]
    public string NormalizedLogin { get; set; } = string.Empty;

    [BsonElement("passwordHash")]
    public string PasswordHash { get; set; } = string.Empty;

    [BsonElement("role")]
    public string Role { get; set; } = string.Empty;

    [BsonElement("isProtected")]
    public bool IsProtected { get; set; }

    [BsonElement("securityVersion")]
    public long SecurityVersion { get; set; } = 1;

    [BsonElement("revision")]
    public long Revision { get; set; } = 1;

    [BsonElement("updatedAt")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [BsonElement("lastLoginAt")]
    [BsonIgnoreIfNull]
    public DateTime? LastLoginAt { get; set; }

    [BsonElement("isActive")]
    public bool IsActive { get; set; } = true;
}

using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace LandingBuilder.Core.Models;

public class VirtualHost
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = string.Empty;

    [BsonElement("domain")]
    public string Domain { get; set; } = string.Empty;

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
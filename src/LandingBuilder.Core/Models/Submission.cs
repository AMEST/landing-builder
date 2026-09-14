using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace LandingBuilder.Core.Models;

public class Submission
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = string.Empty;

    [BsonElement("formId")]
    [BsonRepresentation(BsonType.ObjectId)]
    public string FormId { get; set; } = string.Empty;

    [BsonElement("pageId")]
    [BsonRepresentation(BsonType.ObjectId)]
    [BsonIgnoreIfNull]
    public string? PageId { get; set; }

    [BsonElement("data")]
    public Dictionary<string, object> Data { get; set; } = new();

    [BsonElement("meta")]
    public SubmissionMeta Meta { get; set; } = new();

    [BsonElement("status")]
    public string Status { get; set; } = "new";

    [BsonElement("notes")]
    public string Notes { get; set; } = string.Empty;
}

public class SubmissionMeta
{
    [BsonElement("ip")]
    public string Ip { get; set; } = string.Empty;

    [BsonElement("userAgent")]
    public string UserAgent { get; set; } = string.Empty;

    [BsonElement("referer")]
    public string Referer { get; set; } = string.Empty;

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

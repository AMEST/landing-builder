using System.Text.Json;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;

namespace LandingBuilder.Data.Bson;

public sealed class JsonElementSerializer : SerializerBase<JsonElement>
{
    public static readonly JsonElementSerializer Instance = new();

    public override void Serialize(BsonSerializationContext context, BsonSerializationArgs args, JsonElement value)
    {
        if (value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            context.Writer.WriteNull();
            return;
        }

        BsonValueSerializer.Instance.Serialize(context, args, ToBsonValue(value));
    }

    public override JsonElement Deserialize(BsonDeserializationContext context, BsonDeserializationArgs args)
    {
        var bson = BsonValueSerializer.Instance.Deserialize(context, new BsonDeserializationArgs { NominalType = typeof(BsonValue) });
        if (bson.BsonType == BsonType.Null)
            return default;

        using var document = JsonDocument.Parse(bson.ToJson());
        return document.RootElement.Clone();
    }

    private static BsonValue ToBsonValue(JsonElement element)
    {
        var raw = element.GetRawText();
        var document = BsonDocument.Parse($"{{\"value\":{raw}}}");
        return document["value"];
    }
}
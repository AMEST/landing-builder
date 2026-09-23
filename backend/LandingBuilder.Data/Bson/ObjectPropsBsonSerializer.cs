using System.Text.Json;
using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;

namespace LandingBuilder.Data.Bson;

public sealed class ObjectPropsBsonSerializer : IBsonSerializer<Dictionary<string, object>>
{
    public static readonly ObjectPropsBsonSerializer Instance = new();

    // Релаксированный extended JSON: в отличие от shell-режима (ToJson() по умолчанию),
    // даёт валидный JSON для Int64/DateTime/ObjectId и т.п., пригодный для JsonDocument.Parse.
    private static readonly JsonWriterSettings JsonSettings = new()
    {
        OutputMode = JsonOutputMode.RelaxedExtendedJson
    };

    public Type ValueType => typeof(Dictionary<string, object>);

    object IBsonSerializer.Deserialize(BsonDeserializationContext context, BsonDeserializationArgs args) =>
        DeserializeValue(context, args);

    void IBsonSerializer.Serialize(BsonSerializationContext context, BsonSerializationArgs args, object value) =>
        Serialize(context, args, (Dictionary<string, object>)value);

    public Dictionary<string, object> Deserialize(BsonDeserializationContext context, BsonDeserializationArgs args) =>
        DeserializeValue(context, args);

    private Dictionary<string, object> DeserializeValue(BsonDeserializationContext context, BsonDeserializationArgs args)
    {
        var bson = BsonValueSerializer.Instance.Deserialize(context, new BsonDeserializationArgs { NominalType = typeof(BsonValue) });
        var result = new Dictionary<string, object>();
        if (bson is not BsonDocument document)
            return result;

        foreach (var element in document.Elements)
            result[element.Name] = ToJsonValue(element.Value);
        return result;
    }

    public void Serialize(BsonSerializationContext context, BsonSerializationArgs args, Dictionary<string, object> value)
    {
        var writer = context.Writer;
        writer.WriteStartDocument();
        foreach (var (key, item) in value)
        {
            writer.WriteName(key);
            WriteValue(context, args, item);
        }
        writer.WriteEndDocument();
    }

    private static void WriteValue(BsonSerializationContext context, BsonSerializationArgs args, object? value)
    {
        switch (value)
        {
            case null:
                context.Writer.WriteNull();
                break;
            case JsonElement json:
                JsonElementSerializer.Instance.Serialize(context, args, json);
                break;
            case string text:
                context.Writer.WriteString(text);
                break;
            case bool flag:
                context.Writer.WriteBoolean(flag);
                break;
            case int number:
                context.Writer.WriteInt32(number);
                break;
            case long number:
                context.Writer.WriteInt64(number);
                break;
            case double number:
                context.Writer.WriteDouble(number);
                break;
            default:
                JsonElementSerializer.Instance.Serialize(context, args, JsonSerializer.SerializeToElement(value));
                break;
        }
    }

    private static object ToJsonValue(BsonValue value)
    {
        if (value.BsonType == BsonType.Null)
            return null!;

        using var document = JsonDocument.Parse(value.ToJson(JsonSettings));
        return document.RootElement.Clone();
    }
}
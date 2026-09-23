using System.Text.Json;
using LandingBuilder.Data.Bson;
using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;

namespace LandingBuilder.Tests.Data;

public class JsonElementSerializerTests
{
    private static byte[] WriteField(Action<BsonSerializationContext> write)
    {
        using var ms = new MemoryStream();
        using (var writer = new BsonBinaryWriter(ms))
        {
            writer.WriteStartDocument();
            writer.WriteName("v");
            write(BsonSerializationContext.CreateRoot(writer));
            writer.WriteEndDocument();
        }
        return ms.ToArray();
    }

    private static BsonValue Serialize(JsonElement element) =>
        ReadField(WriteField(context => JsonElementSerializer.Instance.Serialize(context, default, element)));

    private static BsonValue ReadField(byte[] bytes)
    {
        using var reader = new BsonBinaryReader(new MemoryStream(bytes));
        reader.ReadStartDocument();
        reader.ReadName();
        var context = BsonDeserializationContext.CreateRoot(reader);
        return BsonValueSerializer.Instance.Deserialize(
            context, new BsonDeserializationArgs { NominalType = typeof(BsonValue) });
    }

    private static JsonElement Deserialize(byte[] bytes)
    {
        using var reader = new BsonBinaryReader(new MemoryStream(bytes));
        reader.ReadStartDocument();
        reader.ReadName();
        var context = BsonDeserializationContext.CreateRoot(reader);
        return JsonElementSerializer.Instance.Deserialize(context, default);
    }

    private static JsonElement Parse(string json) => JsonDocument.Parse(json).RootElement.Clone();

    [Fact]
    public void ShouldSerializeNull_WhenValueKindIsNull()
    {
        Serialize(Parse("null")).Should().Be(BsonNull.Value);
    }

    [Fact]
    public void ShouldSerializeString_WhenValueIsString()
    {
        Serialize(Parse("\"text\"")).Should().Be(new BsonString("text"));
    }

    [Fact]
    public void ShouldSerializeNumber_WhenValueIsNumber()
    {
        Serialize(Parse("42")).Should().Be(new BsonInt32(42));
    }

    [Fact]
    public void ShouldSerializeDocument_WhenValueIsObject()
    {
        var bson = Serialize(Parse("""{"a":1,"b":"x"}"""));

        bson.Should().BeOfType<BsonDocument>();
        bson["a"].Should().Be(new BsonInt32(1));
        bson["b"].Should().Be(new BsonString("x"));
    }

    [Fact]
    public void ShouldSerializeArray_WhenValueIsArray()
    {
        var bson = Serialize(Parse("[1,2,3]"));

        bson.Should().BeOfType<BsonArray>();
        bson.AsBsonArray.Should().HaveCount(3);
    }

    [Fact]
    public void ShouldRoundTrip_WhenDeserializing()
    {
        var bytes = WriteField(context =>
            JsonElementSerializer.Instance.Serialize(context, default, Parse("""{"a":1}""")));

        var result = Deserialize(bytes);

        result.GetProperty("a").GetInt32().Should().Be(1);
    }

    [Fact]
    public void ShouldReturnDefault_WhenBsonIsNull()
    {
        using var ms = new MemoryStream();
        using (var writer = new BsonBinaryWriter(ms))
        {
            writer.WriteStartDocument();
            writer.WriteName("v");
            writer.WriteNull();
            writer.WriteEndDocument();
        }

        var result = Deserialize(ms.ToArray());

        result.ValueKind.Should().Be(JsonValueKind.Undefined);
    }
}
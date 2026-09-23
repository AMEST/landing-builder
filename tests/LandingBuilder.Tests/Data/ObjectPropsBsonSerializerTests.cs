using System.Text.Json;
using LandingBuilder.Data.Bson;
using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Bson.Serialization;

namespace LandingBuilder.Tests.Data;

public class ObjectPropsBsonSerializerTests
{
    private static Dictionary<string, object> RoundTrip(Dictionary<string, object> value)
    {
        var bytes = WriteField(context =>
            ObjectPropsBsonSerializer.Instance.Serialize(context, default, value));
        return ReadField(bytes);
    }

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

    private static Dictionary<string, object> ReadField(byte[] bytes)
    {
        using var reader = new BsonBinaryReader(new MemoryStream(bytes));
        reader.ReadStartDocument();
        reader.ReadName();
        var context = BsonDeserializationContext.CreateRoot(reader);
        return ObjectPropsBsonSerializer.Instance.Deserialize(context, default);
    }

    private static JsonElement Json(string json) => JsonDocument.Parse(json).RootElement.Clone();

    [Fact]
    public void ShouldRoundTripPrimitives_WhenSerializing()
    {
        var source = new Dictionary<string, object>
        {
            ["text"] = "hello",
            ["flag"] = true,
            ["int"] = 7,
            ["long"] = 9_000_000_000L,
            ["double"] = 1.5
        };

        var result = RoundTrip(source);

        result["text"].Should().BeOfType<JsonElement>()
            .Which.GetString().Should().Be("hello");
        result["flag"].Should().BeOfType<JsonElement>()
            .Which.GetBoolean().Should().BeTrue();
        result["int"].Should().BeOfType<JsonElement>()
            .Which.GetInt32().Should().Be(7);
        result["long"].Should().BeOfType<JsonElement>()
            .Which.GetInt64().Should().Be(9_000_000_000L);
        result["double"].Should().BeOfType<JsonElement>()
            .Which.GetDouble().Should().Be(1.5);
    }

    [Fact]
    public void ShouldRoundTripNull_WhenValueIsNull()
    {
        var result = RoundTrip(new Dictionary<string, object> { ["x"] = null! });

        result.Should().ContainKey("x");
        result["x"].Should().BeNull();
    }

    [Fact]
    public void ShouldRoundTripJsonObject_WhenValueIsJsonElement()
    {
        var result = RoundTrip(new Dictionary<string, object>
        {
            ["obj"] = Json("""{"inner":"value","n":1}""")
        });

        var element = result["obj"].Should().BeOfType<JsonElement>().Which;
        element.GetProperty("inner").GetString().Should().Be("value");
        element.GetProperty("n").GetInt32().Should().Be(1);
    }

    [Fact]
    public void ShouldRoundTripJsonArray_WhenValueIsJsonElement()
    {
        var result = RoundTrip(new Dictionary<string, object>
        {
            ["arr"] = Json("""[1,"two",true]""")
        });

        var element = result["arr"].Should().BeOfType<JsonElement>().Which;
        element.GetArrayLength().Should().Be(3);
        element[1].GetString().Should().Be("two");
    }

    [Fact]
    public void ShouldSerializeUnknownTypes_WhenValueIsComplexObject()
    {
        var result = RoundTrip(new Dictionary<string, object>
        {
            ["guid"] = Guid.Parse("00000000-0000-0000-0000-000000000001")
        });

        result["guid"].Should().BeOfType<JsonElement>()
            .Which.GetString().Should().Be("00000000-0000-0000-0000-000000000001");
    }

    [Fact]
    public void ShouldReturnEmptyDictionary_WhenBsonIsNotDocument()
    {
        using var ms = new MemoryStream();
        using (var writer = new BsonBinaryWriter(ms))
        {
            writer.WriteStartDocument();
            writer.WriteName("v");
            writer.WriteInt32(5);
            writer.WriteEndDocument();
        }

        ReadField(ms.ToArray()).Should().BeEmpty();
    }
}
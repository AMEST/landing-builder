using System.Text.Json;
using LandingBuilder.Core.Models;
using LandingBuilder.Data.Bson;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;

namespace LandingBuilder.Tests.Data;

public class MongoBsonConfigExtensionsTests
{
    [Fact]
    public void ShouldReturnSameCollection_WhenRegisteringSerializers()
    {
        var services = new ServiceCollection();

        var result = services.AddMongoBsonSerializers();

        result.Should().BeSameAs(services);
    }

    [Fact]
    public void ShouldRegisterJsonElementSerializer_WhenCalled()
    {
        new ServiceCollection().AddMongoBsonSerializers();

        BsonSerializer.LookupSerializer<JsonElement>().Should().BeSameAs(JsonElementSerializer.Instance);
    }

    [Fact]
    public void ShouldRegisterBlockNodeClassMap_WhenCalled()
    {
        new ServiceCollection().AddMongoBsonSerializers();

        BsonClassMap.IsClassMapRegistered(typeof(BlockNode)).Should().BeTrue();
        var classMap = BsonClassMap.LookupClassMap(typeof(BlockNode));
        classMap.GetMemberMap(nameof(BlockNode.Props)).GetSerializer().Should().BeSameAs(ObjectPropsBsonSerializer.Instance);
    }

    [Fact]
    public void ShouldBeIdempotent_WhenCalledTwice()
    {
        new ServiceCollection().AddMongoBsonSerializers();
        var act = () => new ServiceCollection().AddMongoBsonSerializers();

        act.Should().NotThrow();
    }

    [Fact]
    public void Should_PreserveBlockIdsAndProps_WhenReadingAndRewritingLegacyPageTree()
    {
        new ServiceCollection().AddMongoBsonSerializers();
        // Driver 2 stored the Id of embedded blocks as _id despite [BsonElement("id")].
        var stored = BsonDocument.Parse("""
            {
              "_id": { "$oid": "507f1f77bcf86cd799439011" },
              "root": {
                "_id": "blk_root", "type": "section",
                "props": { "nested": { "enabled": true, "values": [1, 2.5, "text"] } },
                "children": [
                  { "_id": "blk_child", "type": "text", "props": { "text": "hello" } }
                ]
              }
            }
            """);

        var page = BsonSerializer.Deserialize<Page>(stored);

        page.Root.Id.Should().Be("blk_root");
        page.Root.Children.Should().ContainSingle().Which.Id.Should().Be("blk_child");
        var nested = page.Root.Props["nested"].Should().BeOfType<JsonElement>().Which;
        nested.GetProperty("enabled").GetBoolean().Should().BeTrue();
        nested.GetProperty("values")[1].GetDouble().Should().Be(2.5);
        var rewritten = page.ToBsonDocument()["root"].AsBsonDocument;
        rewritten["_id"].AsString.Should().Be("blk_root");
        rewritten["children"][0]["_id"].AsString.Should().Be("blk_child");
        rewritten["props"].Should().Be(stored["root"]["props"]);
    }
}

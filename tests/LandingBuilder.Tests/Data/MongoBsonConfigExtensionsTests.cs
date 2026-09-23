using System.Text.Json;
using LandingBuilder.Core.Models;
using LandingBuilder.Data.Bson;
using Microsoft.Extensions.DependencyInjection;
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
}
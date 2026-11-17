using System.Text.Json;
using LandingBuilder.Core.Models;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson.Serialization;

namespace LandingBuilder.Data.Bson;

public static class MongoBsonConfigExtensions
{
    public static IServiceCollection AddMongoBsonSerializers(this IServiceCollection services)
    {
        // System.Text.Json.JsonElement в props блоков: кастомный BSON-сериалайзер,
        // чтобы JSON-объекты из редактора записывались в Mongo как настоящие BSON-документы/массивы.
        BsonSerializer.TryRegisterSerializer(typeof(JsonElement), JsonElementSerializer.Instance);
        if (!BsonClassMap.IsClassMapRegistered(typeof(BlockNode)))
        {
            BsonClassMap.RegisterClassMap<BlockNode>(classMap =>
            {
                classMap.AutoMap();
                // Driver 2 stored embedded block IDs as _id; preserve the existing tree format.
                classMap.GetMemberMap(block => block.Id).SetElementName("_id");
                classMap.GetMemberMap(block => block.Props).SetSerializer(ObjectPropsBsonSerializer.Instance);
            });
        }
        return services;
    }
}

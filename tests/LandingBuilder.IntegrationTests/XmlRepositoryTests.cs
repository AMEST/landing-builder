using System.Xml.Linq;
using AwesomeAssertions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using Skidbladnir.DataProtection.MongoDb;
using Xunit;

namespace LandingBuilder.IntegrationTests;

[Collection("Mongo integration")]
[Trait("Category", "Integration")]
public class XmlRepositoryTests(MongoFixture mongo) : IAsyncLifetime
{
    private const string CollectionName = "data_protection_keys";
    private readonly string _databaseName = "lb_xml_repository_test_" + Guid.NewGuid().ToString("N");
    private IMongoDatabase _database = null!;

    public Task InitializeAsync()
    {
        _database = new MongoClient(mongo.ConnectionString).GetDatabase(_databaseName);
        return Task.CompletedTask;
    }

    public Task DisposeAsync() => _database.Client.DropDatabaseAsync(_databaseName);

    private ServiceProvider CreateProvider(string collectionName = CollectionName, string applicationName = "compatibility")
    {
        var services = new ServiceCollection();
        var connection = new MongoUrlBuilder(mongo.ConnectionString)
            { DatabaseName = _databaseName, AuthenticationSource = "admin" }.ToString();
        services.AddDataProtection()
            .SetApplicationName(applicationName)
            .PersistKeysToMongoDb(connection, collectionName);
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task Should_PreserveLegacyBsonLayoutAndXml_WhenElementIsStored()
    {
        using var provider = CreateProvider();
        var repository = provider.GetRequiredService<IOptions<KeyManagementOptions>>().Value.XmlRepository!;
        var keyId = Guid.NewGuid().ToString();
        var element = new XElement("key", new XAttribute("id", keyId), new XElement("value", "<escaped>&value"));

        repository.StoreElement(element, "friendly-name");

        var stored = await _database.GetCollection<BsonDocument>(CollectionName)
            .Find(FilterDefinition<BsonDocument>.Empty).SingleAsync();
        stored["_id"].BsonType.Should().Be(BsonType.ObjectId);
        stored["KeyId"].AsString.Should().Be(keyId);
        stored["Key"].AsString.Should().Be(element.ToString(SaveOptions.DisableFormatting));
        XNode.DeepEquals(repository.GetAllElements().Single(), element).Should().BeTrue();
    }

    [Fact]
    public async Task Should_ReadKeysAndRevocations_WhenDocumentsUseLegacyLayout()
    {
        var keyId = Guid.NewGuid().ToString();
        var key = new XElement("key", new XAttribute("id", keyId));
        var revocation = new XElement("revocation", new XElement("key", new XAttribute("id", keyId)));
        await _database.GetCollection<BsonDocument>(CollectionName).InsertManyAsync(new[]
        {
            new BsonDocument { { "_id", ObjectId.GenerateNewId() }, { "KeyId", keyId }, { "Key", key.ToString() } },
            new BsonDocument { { "_id", ObjectId.GenerateNewId() }, { "KeyId", BsonNull.Value }, { "Key", revocation.ToString() } }
        });
        using var provider = CreateProvider();
        var repository = provider.GetRequiredService<IOptions<KeyManagementOptions>>().Value.XmlRepository!;

        var elements = repository.GetAllElements();

        elements.Should().HaveCount(2);
        elements.Should().Contain(e => XNode.DeepEquals(e, key));
        elements.Should().Contain(e => XNode.DeepEquals(e, revocation));
    }

    [Fact]
    public async Task Should_DecryptExistingPayload_WhenAnotherServiceProviderUsesPersistedKeys()
    {
        var payload = Guid.NewGuid().ToString("N");
        string encrypted;
        using (var first = CreateProvider())
        {
            encrypted = first.GetRequiredService<IDataProtectionProvider>().CreateProtector("auth-cookie").Protect(payload);
        }
        (await _database.GetCollection<BsonDocument>(CollectionName)
            .CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty)).Should().BeGreaterThan(0);

        using var second = CreateProvider();
        var protector = second.GetRequiredService<IDataProtectionProvider>().CreateProtector("auth-cookie");
        protector.Unprotect(encrypted).Should().Be(payload);
    }

    [Fact]
    public async Task Should_UseConfiguredCollection_WhenRegistrationUsesConfigurationObject()
    {
        var services = new ServiceCollection();
        services.AddDataProtection().PersistKeysToMongoDb(new DataProtectionMongoModuleConfiguration
        {
            ConnectionString = new MongoUrlBuilder(mongo.ConnectionString)
                { DatabaseName = _databaseName, AuthenticationSource = "admin" }.ToString(),
            CollectionName = "custom_keys"
        });
        using var provider = services.BuildServiceProvider();
        var repository = provider.GetRequiredService<IOptions<KeyManagementOptions>>().Value.XmlRepository!;

        repository.StoreElement(new XElement("revocation", new XElement("reason", "test")), "revocation");

        (await _database.GetCollection<BsonDocument>("custom_keys")
            .CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty)).Should().Be(1);
        (await _database.GetCollection<BsonDocument>(CollectionName)
            .CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty)).Should().Be(0);
        repository.GetAllElements().Single().Name.LocalName.Should().Be("revocation");
    }
}

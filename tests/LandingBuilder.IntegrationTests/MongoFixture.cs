using Testcontainers.MongoDb;
using Xunit;

namespace LandingBuilder.IntegrationTests;

public sealed class MongoFixture : IAsyncLifetime
{
    private readonly MongoDbContainer _container = new MongoDbBuilder().WithImage("mongo:7.0.16").Build();
    public string ConnectionString => _container.GetConnectionString();
    public UserTestApplication Application { get; private set; } = null!;
    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        Application = new UserTestApplication(ConnectionString);
    }
    public async Task DisposeAsync()
    {
        await Application.CleanupAsync();
        await _container.DisposeAsync();
    }
}

[CollectionDefinition("Mongo integration")]
public class MongoCollection : ICollectionFixture<MongoFixture>;

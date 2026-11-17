using System.Security.Cryptography;
using AwesomeAssertions;
using LandingBuilder.Core.Models;
using LandingBuilder.Data.Repositories;
using MongoDB.Bson;
using MongoDB.Driver;
using Xunit;

namespace LandingBuilder.IntegrationTests;

[Collection("Mongo integration")]
[Trait("Category", "Integration")]
public class MediaRepositoryTests(MongoFixture mongo) : IAsyncLifetime
{
    private readonly string _databaseName = "lb_media_repository_test_" + Guid.NewGuid().ToString("N");
    private IMongoDatabase _database = null!;
    private MediaRepository _repository = null!;

    public Task InitializeAsync()
    {
        _database = new MongoClient(mongo.ConnectionString).GetDatabase(_databaseName);
        _repository = new MediaRepository(_database);
        return Task.CompletedTask;
    }

    public Task DisposeAsync() => _database.Client.DropDatabaseAsync(_databaseName);

    [Fact]
    public async Task Should_PreserveContentAndMetadata_WhenFileSpansMultipleGridFsChunks()
    {
        var content = RandomNumberGenerator.GetBytes(600_000);
        await using var source = new MemoryStream(content);
        var saved = await _repository.SaveAsync(source, "stored.pdf", "original.pdf", "application/pdf", "actor");
        var metadata = await _repository.GetMetaByIdAsync(saved.Id);
        metadata.Should().NotBeNull();
        metadata!.OriginalName.Should().Be("original.pdf");
        metadata.ContentType.Should().Be("application/pdf");
        metadata.UploadedBy.Should().Be("actor");
        metadata.Size.Should().Be(content.Length);
        (await _repository.ReadAllBytesAsync(saved.Id)).Should().Equal(content);
        await using (var download = await _repository.OpenReadByIdAsync(saved.Id))
        {
            download.Should().NotBeNull();
            using var buffer = new MemoryStream();
            await download!.CopyToAsync(buffer);
            buffer.ToArray().Should().Equal(content);
        }
        (await _repository.DeleteAsync(saved.Id)).Should().BeTrue();
        (await _repository.OpenReadByIdAsync(saved.Id)).Should().BeNull();
    }

    [Fact]
    public async Task Should_ReadRestoredGridFsChunks_WhenBackupPreservesExistingFileIds()
    {
        var item = new MediaRestoreItem
        {
            Id = ObjectId.GenerateNewId().ToString(), FileName = "restored.pdf", OriginalName = "original.pdf",
            ContentType = "application/pdf", UploadedBy = "actor", UploadDate = DateTime.UtcNow,
            Content = RandomNumberGenerator.GetBytes(300_000)
        };
        await _repository.RestoreManyAsync(new[] { item });
        (await _repository.ReadAllBytesAsync(item.Id)).Should().Equal(item.Content);
        var metadata = await _repository.GetMetaByIdAsync(item.Id);
        metadata!.Id.Should().Be(item.Id);
        metadata.Size.Should().Be(item.Content.Length);
        metadata.ContentType.Should().Be(item.ContentType);
    }
}

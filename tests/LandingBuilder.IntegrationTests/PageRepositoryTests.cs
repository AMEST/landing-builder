using AwesomeAssertions;
using LandingBuilder.Core.Models;
using LandingBuilder.Data.Repositories;
using MongoDB.Driver;
using Xunit;

namespace LandingBuilder.IntegrationTests;

[Collection("Mongo integration")]
[Trait("Category", "Integration")]
public class PageRepositoryTests(MongoFixture mongo) : IAsyncLifetime
{
    private readonly IMongoDatabase _database =
        new MongoClient(mongo.ConnectionString).GetDatabase("lb_page_repository_test_" + Guid.NewGuid().ToString("N"));
    private PageRepository _repository = null!;

    public async Task InitializeAsync()
    {
        _repository = new PageRepository(_database);
        await _repository.InitializeAsync();
    }

    public Task DisposeAsync() => _database.Client.DropDatabaseAsync(_database.DatabaseNamespace.DatabaseName);

    [Fact]
    public async Task ShouldNot_MutateInput_WhenUpdateConflicts()
    {
        var page = await _repository.CreateAsync(new Page { Slug = "page", Title = "Original" });
        var stale = (await _repository.GetByIdAsync(page.Id))!;
        var originalRevision = stale.Revision;
        var originalTimestamp = stale.UpdatedAt;
        stale.Domain = " ";
        page.Title = "Current";
        await _repository.UpdateAsync(page);

        (await _repository.UpdateAsync(stale)).Should().BeNull();

        stale.Revision.Should().Be(originalRevision);
        stale.UpdatedAt.Should().Be(originalTimestamp);
        stale.Domain.Should().Be(" ");
        (await _repository.GetByIdAsync(page.Id))!.Title.Should().Be("Current");
    }
}

using AwesomeAssertions;
using LandingBuilder.Api.Seeding;
using LandingBuilder.Api.Services;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Settings;
using LandingBuilder.Data.Repositories;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using Scrypt;
using Xunit;

namespace LandingBuilder.IntegrationTests;

[Collection("Mongo integration")]
[Trait("Category", "Integration")]
public class UserRepositoryTests(MongoFixture mongo) : IAsyncLifetime
{
    private readonly string _name = "lb_user_repository_test_" + Guid.NewGuid().ToString("N");
    private IMongoDatabase _database = null!;
    private UserRepository _repo = null!;
    private readonly string _password = Guid.NewGuid().ToString("N");

    public Task InitializeAsync()
    {
        _database = new MongoClient(mongo.ConnectionString).GetDatabase(_name);
        _repo = new UserRepository(_database);
        return Task.CompletedTask;
    }
    public Task DisposeAsync() => _database.Client.DropDatabaseAsync(_name);

    private BsonDocument Legacy(string login, string role = "superadmin") => new()
    {
        ["_id"] = ObjectId.GenerateNewId(), ["login"] = login, ["role"] = role,
        ["passwordHash"] = new ScryptEncoder().Encode(_password), ["createdAt"] = DateTime.UtcNow, ["isActive"] = true
    };

    [Fact]
    public async Task Should_MigrateOriginalAdminAndPreserveVersions_WhenInitializationIsRepeated()
    {
        var document = Legacy(" Legacy_Admin ");
        await _database.GetCollection<BsonDocument>("users").InsertOneAsync(document);
        await _repo.InitializeAsync();
        var original = (await _repo.GetProtectedAsync())!;
        original.Id.Should().Be(document["_id"].ToString());
        original.Role.Should().Be(UserRoles.Admin);
        original.NormalizedLogin.Should().Be("legacy_admin");
        original.PasswordHash.Should().Be(document["passwordHash"].AsString);
        await _repo.ChangePasswordAsync(original.Id, new ScryptEncoder().Encode(_password), original.Revision);
        await _repo.InitializeAsync();
        var repeated = (await _repo.GetProtectedAsync())!;
        repeated.Revision.Should().Be(2);
        repeated.SecurityVersion.Should().Be(2);
        repeated.Id.Should().Be(original.Id);
    }

    [Fact]
    public async Task ShouldThrow_AmbiguousAdministrator_WhenLegacySuperadminIsNotUnique()
    {
        var first = Legacy("first");
        var second = Legacy("second");
        await _database.GetCollection<BsonDocument>("users").InsertManyAsync(new[] { first, second });
        await Assert.ThrowsAsync<InvalidOperationException>(() => _repo.InitializeAsync());
        await _repo.InitializeAsync(first["_id"].ToString());
        (await _repo.GetProtectedAsync())!.Id.Should().Be(first["_id"].ToString());
        var other = (await _repo.GetByIdAsync(second["_id"].AsObjectId.ToString()))!;
        other.IsProtected.Should().BeFalse();
        other.Role.Should().Be(UserRoles.Admin);
        (await _repo.DeleteAsync(other.Id, other.Revision)).Should().BeTrue();
    }

    [Fact]
    public async Task ShouldThrow_LoginCollisionBeforeMutation_WhenNormalizedLoginsCollide()
    {
        var first = Legacy("Person");
        var second = Legacy(" person ");
        await _database.GetCollection<BsonDocument>("users").InsertManyAsync(new[] { first, second });
        await Assert.ThrowsAsync<InvalidOperationException>(() => _repo.InitializeAsync());
        (await _database.GetCollection<BsonDocument>("users").Find(new BsonDocument("_id", first["_id"])).SingleAsync())
            .Contains("normalizedLogin").Should().BeFalse();
    }

    [Fact]
    public async Task ShouldThrow_UnknownRole_WhenMigrationWouldRequirePrivilegeInference()
    {
        await _database.GetCollection<BsonDocument>("users").InsertOneAsync(Legacy("person", "owner"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _repo.InitializeAsync());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Should_KeepSingleProtectedAdmin_WhenSeedingRunsConcurrently(bool configured)
    {
        await Task.WhenAll(_repo.InitializeAsync(), _repo.InitializeAsync());
        var options = Options.Create(configured
            ? new AdminSeedOptions { LoginSeed = "fixture_admin", PasswordSeed = _password }
            : new AdminSeedOptions());
        var seeder = new SuperadminSeeder(_repo, NullLogger<SuperadminSeeder>.Instance, options, new EnglishLanguage());
        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => seeder.SeedIfEmptyAsync()));
        (await _database.GetCollection<User>("users").CountDocumentsAsync(FilterDefinition<User>.Empty)).Should().Be(1);
        var original = (await _repo.GetProtectedAsync())!;
        (await _repo.DeleteAsync(original.Id, original.Revision)).Should().BeFalse();
        (await _repo.ChangeRoleAsync(original.Id, UserRoles.Manager, original.Revision)).Should().BeNull();
        (await _repo.CreateAsync(new User
        {
            Login = "other_admin", NormalizedLogin = "other_admin", IsProtected = true,
            Role = UserRoles.Admin, PasswordHash = original.PasswordHash
        })).Should().BeNull();
    }

    [Fact]
    public async Task ShouldNot_OverwriteRoleOrPassword_WhenLoginRacesWithSecurityChanges()
    {
        await _repo.InitializeAsync();
        var user = (await _repo.CreateAsync(new User
        {
            Login = "person", NormalizedLogin = "person", Role = UserRoles.Editor,
            PasswordHash = new ScryptEncoder().Encode(_password)
        }))!;
        await Task.WhenAll(_repo.TouchLastLoginAsync(user.Id, 1, DateTime.UtcNow),
            _repo.ChangeRoleAsync(user.Id, UserRoles.Manager, 1));
        var changed = (await _repo.GetByIdAsync(user.Id))!;
        changed.Role.Should().Be(UserRoles.Manager);
        changed.SecurityVersion.Should().Be(2);
        var replacement = Guid.NewGuid().ToString("N");
        await Task.WhenAll(_repo.TouchLastLoginAsync(user.Id, 2, DateTime.UtcNow),
            _repo.ChangePasswordAsync(user.Id, new ScryptEncoder().Encode(replacement), 2));
        var final = (await _repo.GetByIdAsync(user.Id))!;
        final.Role.Should().Be(UserRoles.Manager);
        final.SecurityVersion.Should().Be(3);
        new ScryptEncoder().Compare(replacement, final.PasswordHash).Should().BeTrue();
        (await _repo.TouchLastLoginAsync(user.Id, 1, DateTime.UtcNow)).Should().BeFalse();
    }

    [Fact]
    public async Task Should_RejectStaleRevision_WhenUserIsChangedConcurrently()
    {
        await _repo.InitializeAsync();
        var user = (await _repo.CreateAsync(new User { Login = "person", NormalizedLogin = "person", Role = UserRoles.Editor }))!;
        await _repo.ChangeRoleAsync(user.Id, UserRoles.Manager, 1);
        (await _repo.ChangePasswordAsync(user.Id, "unused-hash", 1)).Should().BeNull();
        (await _repo.DeleteAsync(user.Id, 1)).Should().BeFalse();
    }

    private sealed class EnglishLanguage : IPreferredLanguageService
    {
        public PreferredLanguage Language => PreferredLanguage.English;
        public string Text(string russian, string english) => english;
    }
}

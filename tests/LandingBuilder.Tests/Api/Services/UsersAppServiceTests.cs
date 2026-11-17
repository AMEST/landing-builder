using AwesomeAssertions;
using FakeItEasy;
using LandingBuilder.Api.Authorization;
using LandingBuilder.Api.Services;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Shared.DTOs;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Bson;
using Scrypt;

namespace LandingBuilder.Tests.Api.Services;

public class UsersAppServiceTests
{
    private readonly IUserRepository _users = A.Fake<IUserRepository>();
    private readonly IUserAccessAppService _access = A.Fake<IUserAccessAppService>();
    private readonly string _actor = ObjectId.GenerateNewId().ToString();
    private readonly string _password = Guid.NewGuid().ToString("N");
    private readonly UsersAppService _sut;

    public UsersAppServiceTests()
    {
        _sut = new(_users, _access, TestLanguage.EnglishPreferred(), NullLogger<UsersAppService>.Instance);
        A.CallTo(() => _users.GetByLoginAsync(A<string>._)).Returns((User?)null);
        A.CallTo(() => _users.GetByIdAsync(A<string>._)).Returns((User?)null);
    }

    private User Target(string role = UserRoles.Editor, bool isProtected = false) => new()
    {
        Id = ObjectId.GenerateNewId().ToString(), Login = "person", NormalizedLogin = "person",
        Role = role, IsProtected = isProtected
    };

    [Theory]
    [InlineData(UserRoles.Admin)]
    [InlineData(UserRoles.Editor)]
    [InlineData(UserRoles.Manager)]
    public async Task Should_CreateNormalizedUserWithHashedPassword_WhenRoleIsValid(string role)
    {
        User? saved = null;
        A.CallTo(() => _users.CreateAsync(A<User>._)).ReturnsLazily((User user) =>
        {
            user.Id = ObjectId.GenerateNewId().ToString();
            saved = user;
            return Task.FromResult<User?>(user);
        });
        var result = await _sut.CreateAsync(_actor, new CreateUserRequest("  PeRsOn  ", _password, role));
        result.Login.Should().Be("person");
        result.Role.Should().Be(role);
        result.IsProtected.Should().BeFalse();
        saved!.NormalizedLogin.Should().Be("person");
        new ScryptEncoder().Compare(_password, saved.PasswordHash).Should().BeTrue();
        A.CallTo(() => _access.EnsureAsync(_actor, UserPermissions.Users)).MustHaveHappenedOnceExactly();
    }

    [Theory]
    [InlineData("")]
    [InlineData("superadmin")]
    [InlineData("unknown")]
    public async Task ShouldThrow_InvalidRole_WhenCreatingUnknownRole(string role)
    {
        var error = await Assert.ThrowsAsync<DomainValidationException>(() =>
            _sut.CreateAsync(_actor, new("person", _password, role)));
        error.Code.Should().Be("invalid_role");
        A.CallTo(() => _users.CreateAsync(A<User>._)).MustNotHaveHappened();
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("person@example.com")]
    public async Task ShouldThrow_InvalidLogin_WhenLoginFormatIsInvalid(string login)
    {
        var error = await Assert.ThrowsAsync<DomainValidationException>(() =>
            _sut.CreateAsync(_actor, new(login, _password, UserRoles.Manager)));
        error.Code.Should().Be("invalid_login");
    }

    [Theory]
    [InlineData(7)]
    [InlineData(129)]
    public async Task ShouldThrow_WeakPassword_WhenPasswordLengthIsInvalid(int length)
    {
        var error = await Assert.ThrowsAsync<DomainValidationException>(() =>
            _sut.CreateAsync(_actor, new("person", new string('x', length), UserRoles.Editor)));
        error.Code.Should().Be("weak_password");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ShouldThrow_LoginExists_WhenDuplicateIsDetectedBeforeOrDuringInsert(bool existsBefore)
    {
        A.CallTo(() => _users.GetByLoginAsync("person")).Returns(existsBefore ? Target() : null);
        A.CallTo(() => _users.CreateAsync(A<User>._)).Returns((User?)null);
        var error = await Assert.ThrowsAsync<DomainValidationException>(() =>
            _sut.CreateAsync(_actor, new("person", _password, UserRoles.Editor)));
        error.StatusCode.Should().Be(409);
        error.Code.Should().Be("login_exists");
    }

    [Theory]
    [InlineData(UserRoles.Editor)]
    [InlineData(UserRoles.Manager)]
    public async Task ShouldThrow_ProtectedUser_WhenDemotingOriginalAdmin(string role)
    {
        var target = Target(UserRoles.Admin, true);
        A.CallTo(() => _users.GetByIdAsync(target.Id)).Returns(target);
        var error = await Assert.ThrowsAsync<DomainValidationException>(() =>
            _sut.ChangeRoleAsync(_actor, target.Id, new(role, target.Revision)));
        error.Code.Should().Be("protected_user");
        A.CallTo(() => _users.ChangeRoleAsync(A<string>._, A<string>._, A<long>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task ShouldThrow_ProtectedUser_WhenDeletingOriginalAdmin()
    {
        var target = Target(UserRoles.Admin, true);
        A.CallTo(() => _users.GetByIdAsync(target.Id)).Returns(target);
        var error = await Assert.ThrowsAsync<DomainValidationException>(() => _sut.DeleteAsync(_actor, target.Id, target.Revision));
        error.Code.Should().Be("protected_user");
        A.CallTo(() => _users.DeleteAsync(A<string>._, A<long>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task ShouldNot_ChangeSessionVersion_WhenAssigningSameRole()
    {
        var target = Target(UserRoles.Admin, true);
        A.CallTo(() => _users.GetByIdAsync(target.Id)).Returns(target);
        var result = await _sut.ChangeRoleAsync(target.Id, target.Id, new(UserRoles.Admin, target.Revision));
        result!.Revision.Should().Be(target.Revision);
        A.CallTo(() => _users.ChangeRoleAsync(A<string>._, A<string>._, A<long>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task ShouldThrow_SelfUserChange_WhenDeletingOrDemotingSelf()
    {
        var target = Target(UserRoles.Admin);
        A.CallTo(() => _users.GetByIdAsync(target.Id)).Returns(target);
        (await Assert.ThrowsAsync<DomainValidationException>(() => _sut.DeleteAsync(target.Id, target.Id, target.Revision)))
            .Code.Should().Be("self_user_change");
        (await Assert.ThrowsAsync<DomainValidationException>(() =>
            _sut.ChangeRoleAsync(target.Id, target.Id, new(UserRoles.Manager, target.Revision))))
            .Code.Should().Be("self_user_change");
    }

    [Fact]
    public async Task Should_ChangeOrdinaryAdminRole_WhenAnotherAdminRequestsIt()
    {
        var target = Target(UserRoles.Admin);
        var updated = Target(UserRoles.Manager);
        updated.Id = target.Id;
        A.CallTo(() => _users.GetByIdAsync(target.Id)).Returns(target);
        A.CallTo(() => _users.ChangeRoleAsync(target.Id, UserRoles.Manager, target.Revision)).Returns(updated);
        (await _sut.ChangeRoleAsync(_actor, target.Id, new(UserRoles.Manager, target.Revision)))!.Role.Should().Be(UserRoles.Manager);
    }

    [Fact]
    public async Task Should_ResetProtectedAdminPassword_WhenAdminRequestsIt()
    {
        var target = Target(UserRoles.Admin, true);
        A.CallTo(() => _users.GetByIdAsync(target.Id)).Returns(target);
        A.CallTo(() => _users.ChangePasswordAsync(target.Id, A<string>._, target.Revision)).Returns(target);
        (await _sut.SetPasswordAsync(_actor, target.Id, new(_password, target.Revision))).Should().BeTrue();
        A.CallTo(() => _users.ChangePasswordAsync(target.Id,
            A<string>.That.Matches(hash => new ScryptEncoder().Compare(_password, hash)), target.Revision))
            .MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task ShouldThrow_VersionConflict_WhenRevisionIsStale()
    {
        var target = Target();
        target.Revision = 2;
        A.CallTo(() => _users.GetByIdAsync(target.Id)).Returns(target);
        var error = await Assert.ThrowsAsync<DomainValidationException>(() => _sut.DeleteAsync(_actor, target.Id, 1));
        error.Code.Should().Be("user_version_conflict");
    }

    [Fact]
    public async Task ShouldThrow_VersionConflict_WhenAtomicRoleWriteLosesRace()
    {
        var target = Target();
        A.CallTo(() => _users.GetByIdAsync(target.Id)).Returns(target);
        A.CallTo(() => _users.ChangeRoleAsync(target.Id, UserRoles.Manager, target.Revision)).Returns((User?)null);
        var error = await Assert.ThrowsAsync<DomainValidationException>(() =>
            _sut.ChangeRoleAsync(_actor, target.Id, new(UserRoles.Manager, target.Revision)));
        error.Code.Should().Be("user_version_conflict");
    }

    [Fact]
    public async Task Should_ReturnMissing_WhenTargetDoesNotExist()
    {
        var id = ObjectId.GenerateNewId().ToString();
        (await _sut.GetAsync(_actor, id)).Should().BeNull();
        (await _sut.DeleteAsync(_actor, id, 1)).Should().BeFalse();
        (await _sut.ChangeRoleAsync(_actor, id, new(UserRoles.Manager, 1))).Should().BeNull();
        (await _sut.SetPasswordAsync(_actor, id, new(_password, 1))).Should().BeFalse();
    }

    [Fact]
    public async Task ShouldThrow_ForbiddenBeforeValidation_WhenActorCannotManageUsers()
    {
        A.CallTo(() => _access.EnsureAsync(_actor, UserPermissions.Users))
            .ThrowsAsync(new DomainValidationException("forbidden", "Forbidden", 403));
        var error = await Assert.ThrowsAsync<DomainValidationException>(() => _sut.GetAsync(_actor, "invalid"));
        error.Code.Should().Be("forbidden");
        A.CallTo(() => _users.GetByIdAsync(A<string>._)).MustNotHaveHappened();
    }
}

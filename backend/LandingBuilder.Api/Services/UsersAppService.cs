using LandingBuilder.Api.Authorization;
using LandingBuilder.Api.Mappers;
using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;
using LandingBuilder.Shared.DTOs;
using MongoDB.Bson;
using Scrypt;

namespace LandingBuilder.Api.Services;

public class UsersAppService(
    IUserRepository users, IUserAccessAppService access, IPreferredLanguageService language,
    ILogger<UsersAppService> logger) : IUsersAppService
{
    private readonly ScryptEncoder _encoder = new();

    public async Task<PagedUsersDto> ListAsync(string userId, string? search, string? role, int page, int pageSize)
    {
        await access.EnsureAsync(userId, UserPermissions.Users);
        if (role is not null) UserValidation.EnsureRole(role, language);
        pageSize = Math.Clamp(pageSize, 1, 100);
        page = Math.Clamp(page, 1, int.MaxValue / pageSize);
        if (search?.Length > 128)
            throw new DomainValidationException("invalid_search", language.Text("Слишком длинный поисковый запрос", "Search query is too long"));
        var (items, total) = await users.ListAsync(search, role, page, pageSize);
        return new PagedUsersDto(items.Select(u => u.ToDto()).ToList(), total, page, pageSize);
    }

    public async Task<UserDto?> GetAsync(string userId, string id)
    {
        await access.EnsureAsync(userId, UserPermissions.Users);
        return (await TargetAsync(id))?.ToDto();
    }

    public async Task<UserDto> CreateAsync(string userId, CreateUserRequest request)
    {
        await access.EnsureAsync(userId, UserPermissions.Users);
        var login = UserValidation.NormalizeLogin(request.Login);
        UserValidation.EnsureLogin(login, language);
        UserValidation.EnsureRole(request.Role, language);
        UserValidation.EnsurePassword(request.Password, language);
        if (await users.GetByLoginAsync(login) is not null) throw LoginExists();
        var created = await users.CreateAsync(new User
        {
            Login = login, NormalizedLogin = login, Role = request.Role,
            PasswordHash = _encoder.Encode(request.Password)
        });
        if (created is null) throw LoginExists();
        logger.LogInformation("User {TargetUserId} created by {ActorUserId} with role {Role}", created.Id, userId, created.Role);
        return created.ToDto();
    }

    public async Task<UserDto?> ChangeRoleAsync(string userId, string id, ChangeUserRoleRequest request)
    {
        await access.EnsureAsync(userId, UserPermissions.Users);
        UserValidation.EnsureRole(request.Role, language);
        var target = await TargetAsync(id);
        if (target is null) return null;
        EnsureRevision(target, request.ExpectedRevision);
        if (target.Role == request.Role) return target.ToDto();
        if (target.IsProtected) throw ProtectedUser();
        if (target.Id == userId) throw SelfUserChange();
        var updated = await users.ChangeRoleAsync(id, request.Role, request.ExpectedRevision);
        if (updated is null) return await ConflictOrMissingAsync(id);
        logger.LogInformation("User {TargetUserId} role changed by {ActorUserId} from {OldRole} to {NewRole}",
            id, userId, target.Role, updated.Role);
        return updated.ToDto();
    }

    public async Task<bool> SetPasswordAsync(string userId, string id, SetUserPasswordRequest request)
    {
        await access.EnsureAsync(userId, UserPermissions.Users);
        UserValidation.EnsurePassword(request.NewPassword, language);
        var target = await TargetAsync(id);
        if (target is null) return false;
        EnsureRevision(target, request.ExpectedRevision);
        var updated = await users.ChangePasswordAsync(id, _encoder.Encode(request.NewPassword), request.ExpectedRevision);
        if (updated is null)
        {
            await ConflictOrMissingAsync(id);
            return false;
        }
        logger.LogInformation("User {TargetUserId} password reset by {ActorUserId}", id, userId);
        return true;
    }

    public async Task<bool> DeleteAsync(string userId, string id, long expectedRevision)
    {
        await access.EnsureAsync(userId, UserPermissions.Users);
        var target = await TargetAsync(id);
        if (target is null) return false;
        EnsureRevision(target, expectedRevision);
        if (target.IsProtected) throw ProtectedUser();
        if (target.Id == userId) throw SelfUserChange();
        if (!await users.DeleteAsync(id, expectedRevision))
        {
            await ConflictOrMissingAsync(id);
            return false;
        }
        logger.LogInformation("User {TargetUserId} deleted by {ActorUserId}", id, userId);
        return true;
    }

    private async Task<User?> TargetAsync(string id)
    {
        if (!ObjectId.TryParse(id, out _))
            throw new DomainValidationException("invalid_user_id", language.Text("Некорректный идентификатор пользователя", "Invalid user identifier"));
        return await users.GetByIdAsync(id);
    }

    private void EnsureRevision(User user, long expectedRevision)
    {
        if (expectedRevision < 1)
            throw new DomainValidationException("invalid_revision", language.Text("Укажите версию пользователя", "A user revision is required"));
        if (user.Revision != expectedRevision) throw VersionConflict();
    }

    private async Task<UserDto?> ConflictOrMissingAsync(string id)
    {
        if (await users.GetByIdAsync(id) is null) return null;
        throw VersionConflict();
    }

    private DomainValidationException VersionConflict() => new("user_version_conflict",
        language.Text("Пользователь изменён другим запросом. Обновите данные", "The user was changed by another request. Refresh the data"), 409);
    private DomainValidationException LoginExists() => new("login_exists",
        language.Text("Такой логин уже занят", "This login is already in use"), 409);
    private DomainValidationException ProtectedUser() => new("protected_user",
        language.Text("Первого администратора нельзя удалить или лишить роли admin", "The original administrator cannot be deleted or demoted"), 409);
    private DomainValidationException SelfUserChange() => new("self_user_change",
        language.Text("Нельзя удалить себя или изменить свою роль", "You cannot delete yourself or change your own role"), 409);
}

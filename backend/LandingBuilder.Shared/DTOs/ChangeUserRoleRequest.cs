namespace LandingBuilder.Shared.DTOs;

public record ChangeUserRoleRequest(string Role, long ExpectedRevision);

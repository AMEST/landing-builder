namespace LandingBuilder.Shared.DTOs;

public record SetUserPasswordRequest(string NewPassword, long ExpectedRevision);

using System.Text.Json.Serialization;

namespace LandingBuilder.Shared.DTOs;

public record SetMcpTokenRequest([property: JsonRequired] long ExpectedRevision, string? Token = null);

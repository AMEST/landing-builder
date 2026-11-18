using System.Text.Json.Serialization;

namespace LandingBuilder.Shared.DTOs;

public record SetMcpEnabledRequest(bool Enabled, [property: JsonRequired] long ExpectedRevision);

using LandingBuilder.Core.Settings;

namespace LandingBuilder.Api.Mcp;

public static class McpTransportLimits
{
    public static long MediaBytes(MediaOptions options) => Math.Min(options.MaxSizeMb, 4) * 1024L * 1024L;
    public static long EncodedLength(long bytes) => 4 * ((bytes + 2) / 3);

    // Each base64 character can be encoded as a six-byte JSON Unicode escape by a client.
    public static long RequestBytes(MediaOptions options) => 6 * EncodedLength(MediaBytes(options)) + 128 * 1024;
}

using System.Security.Cryptography;
using System.Text;
using Scrypt;

namespace LandingBuilder.Api.Mcp;

public sealed class McpTokenVerifier
{
    private readonly SemaphoreSlim _slots = new(4);
    private readonly byte[] _fingerprintKey = RandomNumberGenerator.GetBytes(32);
    private VerifiedToken? _verified;

    public static bool IsValid(string token) =>
        token.Length is >= 32 and <= 256 && token.All(c => c is >= '!' and <= '~');

    public async Task<string> HashAsync(string token)
    {
        await _slots.WaitAsync();
        try
        {
            return new ScryptEncoder().Encode(token);
        }
        finally
        {
            _slots.Release();
        }
    }

    public async Task<bool> VerifyAsync(string token, string hash, CancellationToken cancellationToken)
    {
        if (!IsValid(token) || !await _slots.WaitAsync(0, cancellationToken)) return false;
        try
        {
            if (!new ScryptEncoder().Compare(token, hash)) return false;
            Volatile.Write(ref _verified, new VerifiedToken(hash, Fingerprint(token)));
            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException or InvalidOperationException)
        {
            return false;
        }
        finally
        {
            _slots.Release();
        }
    }

    public bool WasVerified(string token, string hash) =>
        Volatile.Read(ref _verified) is { } verified
        && StringComparer.Ordinal.Equals(verified.Hash, hash)
        && CryptographicOperations.FixedTimeEquals(verified.Fingerprint, Fingerprint(token));

    private byte[] Fingerprint(string token) =>
        HMACSHA256.HashData(_fingerprintKey, Encoding.ASCII.GetBytes(token));

    private sealed record VerifiedToken(string Hash, byte[] Fingerprint);
}
